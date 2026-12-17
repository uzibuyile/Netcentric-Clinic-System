using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Data;
using clinic_management_web.Notifications.Email;

namespace clinic_management_web
{
    public static class NotificationOutbox
    {
        public static bool Queue(SqlConnection connection, SqlTransaction tx, int appointmentId, int patientId, string kind, string revision, DateTime date, TimeSpan time, DateTime? previousDate = null, TimeSpan? previousTime = null)
        {
            var email = AppointmentEmailTemplates.Create(kind, appointmentId, date, time, previousDate, previousTime);
            const string sql = @"INSERT dbo.Notification(DeduplicationKey,PatientId,AppointmentId,Recipient,Message,Status,EmailSubject,NoticeKind,AppointmentStartAtLocal)
SELECT @Key,p.patientID,@Appointment,pc.NormalizedValue,@Message,
 CASE WHEN COALESCE(pref.AppointmentEmailEnabled,1)=1 THEN 'Pending' ELSE 'Suppressed' END,@Subject,@Kind,@Start
FROM dbo.Patient p
JOIN dbo.PersonContact pc ON pc.PersonId=p.PersonId AND pc.IdentifierType='Email' AND pc.VerifiedAtUtc IS NOT NULL
LEFT JOIN dbo.NotificationPreference pref ON pref.PatientId=p.patientID
WHERE p.patientID=@Patient AND p.isDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.Notification WITH(UPDLOCK,HOLDLOCK) WHERE DeduplicationKey=@Key); SELECT CONVERT(INT,@@ROWCOUNT);";
            using (var command = new SqlCommand(sql, connection, tx))
            {
                command.Parameters.Add("@Key", SqlDbType.NVarChar, 160).Value = appointmentId + ":" + kind + ":" + revision;
                command.Parameters.Add("@Appointment", SqlDbType.Int).Value = appointmentId;
                command.Parameters.Add("@Patient", SqlDbType.Int).Value = patientId;
                command.Parameters.Add("@Message", SqlDbType.NVarChar, 1000).Value = email.Body;
                command.Parameters.Add("@Subject", SqlDbType.NVarChar, 200).Value = email.Subject;
                command.Parameters.Add("@Kind", SqlDbType.NVarChar, 24).Value = kind;
                command.Parameters.Add("@Start", SqlDbType.DateTime2).Value = date.Date + time;
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        public static int ProcessBatch(int maximum, IEmailSender testTransport = null)
        {
            maximum = Math.Max(1, Math.Min(maximum, 100));
            var completed = 0;
            for (var index = 0; index < maximum; index++)
            {
                long id;
                int attempt;
                string recipient;
                string message, subject, kind;
                DateTime? snapshotStart;
                int? appointmentId;
                using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    connection.Open();
                    using (var command = new SqlCommand(@"SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
UPDATE n SET Status='Suppressed',LastErrorCategory='ContactOrPreferenceChanged'
FROM dbo.Notification n
WHERE (n.Status='Pending' OR (n.Status='Processing' AND n.NextAttemptAtUtc<SYSUTCDATETIME())) AND
 ((ISNULL(n.NoticeKind,'')<>'Welcome' AND EXISTS(SELECT 1 FROM dbo.NotificationPreference pref WHERE pref.PatientId=n.PatientId AND pref.AppointmentEmailEnabled=0))
  OR (n.NoticeKind='Welcome' AND NOT EXISTS(SELECT 1 FROM dbo.Patient wp JOIN dbo.Account wa ON wa.PersonId=wp.PersonId WHERE wp.patientID=n.PatientId AND wp.isDeleted=0 AND wp.patientStatus='Active' AND wa.AccountStatus='Active' AND wa.RequiresPasswordReset=0))
  OR NOT EXISTS(SELECT 1 FROM dbo.Patient p JOIN dbo.PersonContact pc ON pc.PersonId=p.PersonId
    WHERE p.patientID=n.PatientId AND pc.IdentifierType='Email' AND pc.NormalizedValue=n.Recipient COLLATE Latin1_General_100_BIN2 AND pc.VerifiedAtUtc IS NOT NULL));
WITH nextMessage AS
 (SELECT TOP(1) * FROM dbo.Notification WITH(UPDLOCK,READPAST,ROWLOCK)
 WHERE (Status='Pending' OR (Status='Processing' AND NextAttemptAtUtc<SYSUTCDATETIME()))
  AND NextAttemptAtUtc<=SYSUTCDATETIME() AND AttemptCount<5 ORDER BY NotificationId)
UPDATE nextMessage SET Status='Processing',AttemptCount=AttemptCount+1,NextAttemptAtUtc=DATEADD(MINUTE,5,SYSUTCDATETIME())
 OUTPUT inserted.NotificationId,inserted.Recipient,inserted.Message,inserted.AttemptCount,inserted.EmailSubject,inserted.NoticeKind,inserted.AppointmentStartAtLocal,inserted.AppointmentId;", connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                            break;
                        id = reader.GetInt64(0);
                        recipient = reader.GetString(1);
                        message = reader.GetString(2);
                        attempt = reader.GetInt32(3);
                        subject = reader.IsDBNull(4) ? "Appointment update | Reservoir Hills Clinic" : reader.GetString(4);
                        kind = reader.IsDBNull(5) ? null : reader.GetString(5);
                        snapshotStart = reader.IsDBNull(6) ? (DateTime? )null : reader.GetDateTime(6);
                        appointmentId = reader.IsDBNull(7) ? (int? )null : reader.GetInt32(7);
                    }
                }

                if (!CurrentNotice(kind, snapshotStart, appointmentId))
                {
                    using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
                    using (var command = new SqlCommand("UPDATE dbo.Notification SET Status='Suppressed',LastErrorCategory='AppointmentChanged' WHERE NotificationId=@Id AND Status='Processing' AND AttemptCount=@Attempt", connection))
                    {
                        command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                        command.Parameters.Add("@Attempt", SqlDbType.Int).Value = attempt;
                        connection.Open();
                        command.ExecuteNonQuery();
                    }

                    completed++;
                    continue;
                }

                var delivered = false;
                var category = "ProviderUnavailable";
                try
                {
                    if (testTransport != null)
                    {
                        var result = testTransport.Send(recipient, subject, message);
                        delivered = result.Succeeded;
                        category = result.ErrorCategory;
                        if (delivered)
                            category = "ProviderAccepted";
                    }
                    else
                    {
                        var sender = EmailSenderFactory.CreateConfiguredSender();
                        if (sender != null)
                        {
                            var result = sender.Send(recipient, subject, message);
                            delivered = result.Succeeded;
                            category = result.ErrorCategory;
                            if (delivered)
                                category = "ProviderAccepted";
                        }
                    }
                }
                catch (Exception ex)
                {
                    ErrorLogger.Log(ex, "NotificationOutbox.ProcessBatch");
                }

                using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
                using (var command = new SqlCommand(@"UPDATE dbo.Notification
SET Status=CASE WHEN @Delivered=1 THEN 'Submitted' WHEN AttemptCount>=5 THEN 'Failed' ELSE 'Pending' END,
 LastErrorCategory=@Category,NextAttemptAtUtc=DATEADD(MINUTE,POWER(2,AttemptCount),SYSUTCDATETIME())
WHERE NotificationId=@Id AND Status='Processing' AND AttemptCount=@Attempt", connection))
                {
                    command.Parameters.Add("@Delivered", SqlDbType.Bit).Value = delivered;
                    command.Parameters.Add("@Category", SqlDbType.NVarChar, 40).Value = category;
                    command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                    command.Parameters.Add("@Attempt", SqlDbType.Int).Value = attempt;
                    connection.Open();
                    command.ExecuteNonQuery();
                }

                completed++;
            }

            return completed;
        }

        internal static bool IsNoticeCurrent(string kind, DateTime? snapshot, string status, bool deleted, DateTime? current, DateTime clinicNow)
        {
            if (kind != "Reminder" && kind != "Missed")
                return true;
            if (deleted || !snapshot.HasValue || !current.HasValue || snapshot.Value != current.Value)
                return false;
            return kind == "Reminder" ? status == "Booked" && current.Value > clinicNow : status == "Missed";
        }

        private static bool CurrentNotice(string kind, DateTime? snapshot, int? appointmentId)
        {
            if (kind != "Reminder" && kind != "Missed")
                return true;
            using (var c = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var cmd = new SqlCommand("SELECT appointmentStatus,isDeleted,appointmentDate,appointmentTime FROM dbo.Appointment WHERE appointmentID=@Id", c))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = (object)appointmentId ?? DBNull.Value;
                c.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return false;
                    DateTime? start = reader.IsDBNull(2) || reader.IsDBNull(3) ? (DateTime? )null : reader.GetDateTime(2).Date + reader.GetTimeSpan(3);
                    return IsNoticeCurrent(kind, snapshot, reader[0] as string, reader.GetBoolean(1), start, SchedulingPolicy.ClinicNow);
                }
            }
        }

        private static void QueueMissedEvents(SqlConnection c, SqlTransaction tx)
        {
            const string sql = @"SELECT TOP(100) e.EventId,e.AppointmentId,e.PatientId,e.AppointmentDate,e.AppointmentTime,
 CASE WHEN a.isDeleted=0 AND a.appointmentStatus='Missed' AND a.appointmentDate=e.AppointmentDate AND a.appointmentTime=e.AppointmentTime
 AND NOT EXISTS(SELECT 1 FROM dbo.WebsiteMissedAppointmentEvent newer WHERE newer.AppointmentId=e.AppointmentId AND newer.EventId>e.EventId)
 THEN 1 ELSE 0 END AS StillCurrent
 FROM dbo.WebsiteMissedAppointmentEvent e WITH(UPDLOCK,READPAST,ROWLOCK)
 LEFT JOIN dbo.Appointment a ON a.appointmentID=e.AppointmentId
 WHERE e.HandledAtUtc IS NULL ORDER BY e.EventId";
            var table = new DataTable();
            using (var cmd = new SqlCommand(sql, c, tx))
            using (var adapter = new SqlDataAdapter(cmd))
                adapter.Fill(table);
            foreach (DataRow row in table.Rows)
            {
                string outcome = "AppointmentChanged";
                if ((int)row["StillCurrent"] == 1)
                    outcome = Queue(c, tx, (int)row["AppointmentId"], (int)row["PatientId"], "Missed", ((long)row["EventId"]).ToString(System.Globalization.CultureInfo.InvariantCulture), (DateTime)row["AppointmentDate"], (TimeSpan)row["AppointmentTime"]) ? "Queued" : "NoVerifiedEmail";
                using (var cmd = new SqlCommand("UPDATE dbo.WebsiteMissedAppointmentEvent SET HandledAtUtc=SYSUTCDATETIME(),Outcome=@Outcome WHERE EventId=@Id AND HandledAtUtc IS NULL", c, tx))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = (long)row["EventId"];
                    cmd.Parameters.Add("@Outcome", SqlDbType.NVarChar, 32).Value = outcome;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void Maintenance()
        {
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            {
                connection.Open();
                using (var tx = connection.BeginTransaction())
                {
                    using (var gate = new SqlCommand("DECLARE @r INT; EXEC @r=sys.sp_getapplock @Resource=N'Clinic.EmailNotificationMaintenance',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=1000; SELECT @r;", connection, tx))
                        if (Convert.ToInt32(gate.ExecuteScalar()) < 0)
                            return;
                    using (var command = new SqlCommand(@"EXEC dbo.MarkMissedAppointments;
UPDATE dbo.Notification SET Status='Failed',LastErrorCategory='RetryLimit'
WHERE Status='Processing' AND AttemptCount>=5 AND NextAttemptAtUtc<SYSUTCDATETIME();", connection, tx))
                        command.ExecuteNonQuery();
                    using (var command = new SqlCommand(@"SELECT appointmentID,patientID,appointmentDate,appointmentTime
FROM dbo.Appointment WHERE isDeleted=0 AND appointmentStatus='Booked'
AND appointmentDate=DATEADD(DAY,1,CONVERT(DATE,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'South Africa Standard Time'))", connection, tx))
                    {
                        var table = new DataTable();
                        using (var adapter = new SqlDataAdapter(command))
                            adapter.Fill(table);
                        foreach (DataRow row in table.Rows)
                            Queue(connection, tx, (int)row[0], (int)row[1], "Reminder", ((DateTime)row[2]).ToString("yyyyMMdd") + row[3].ToString(), (DateTime)row[2], (TimeSpan)row[3]);
                    }

                    QueueMissedEvents(connection, tx);
                    tx.Commit();
                }
            }
        }
    }
}
