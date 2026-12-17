using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public static class AppointmentStore
    {
        public static IEnumerable<string> GetAppointmentStatuses()
        {
            return new[]
            {
                "Booked",
                "Completed",
                "Cancelled",
                "Missed",
                "CheckedIn",
                "InProgress"
            };
        }

        public static bool TryParseDate(string value, out DateTime date)
        {
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }

        public static bool TryParseTime(string value, out TimeSpan time)
        {
            return TimeSpan.TryParseExact(value, "hh\\:mm", CultureInfo.InvariantCulture, out time);
        }

        public static string FormatTimeBlockLabel(string value)
        {
            TimeSpan time;
            return TryParseTime(value, out time) ? time.ToString("hh\\:mm") + " – " + time.Add(TimeSpan.FromHours(1)).ToString("hh\\:mm") : value;
        }

        public static IList<string> GetAvailableTimesForDoctor(int doctorId, DateTime date)
        {
            return GetAvailableTimesForDoctor(doctorId, date, 0, 0);
        }

        public static IList<string> GetAvailableTimesForDoctor(int doctorId, DateTime date, int patientId, int excludedAppointmentId = 0)
        {
            var doctor = DoctorRepository.GetById(doctorId);
            if (doctor == null)
                return new List<string>();
            var occupied = new List<TimeSpan>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(@"SELECT a.appointmentTime FROM dbo.Appointment a
                JOIN dbo.Patient p ON p.patientID=a.patientID JOIN dbo.Staff s ON s.staffID=a.doctorStaffID
                WHERE a.appointmentDate=@Date AND a.isDeleted=0 AND a.appointmentStatus NOT IN('Cancelled','Missed')
                AND a.appointmentID<>@Excluded AND
                (p.PersonId=(SELECT PersonId FROM dbo.Staff WHERE staffID=@Doctor)
                 OR s.PersonId=(SELECT PersonId FROM dbo.Staff WHERE staffID=@Doctor)
                 OR p.PersonId=(SELECT PersonId FROM dbo.Patient WHERE patientID=@Patient)
                 OR s.PersonId=(SELECT PersonId FROM dbo.Patient WHERE patientID=@Patient))", connection))
            {
                command.Parameters.Add("@Doctor", SqlDbType.Int).Value = doctorId;
                command.Parameters.Add("@Date", SqlDbType.Date).Value = date.Date;
                command.Parameters.Add("@Patient", SqlDbType.Int).Value = patientId;
                command.Parameters.Add("@Excluded", SqlDbType.Int).Value = excludedAppointmentId;
                connection.Open();
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        occupied.Add(reader.GetTimeSpan(0));
            }

            return SchedulingPolicy.Candidates(date, doctor.ShiftName).Where(t => !occupied.Any(b => SchedulingPolicy.Overlaps(t, b))).Select(t => t.ToString("hh\\:mm")).ToList();
        }

        public static IList<DateTime> GetUnavailableDatesForMonth(int doctorId, int year, int month)
        {
            if (year < DateTime.Today.Year || year > DateTime.Today.Year + 1 || month < 1 || month > 12)
                return new List<DateTime>();
            var result = new List<DateTime>();
            for (var day = 1; day <= DateTime.DaysInMonth(year, month); day++)
            {
                var date = new DateTime(year, month, day);
                if (date < DateTime.Today || date > DateTime.Today.AddYears(1) || date.DayOfWeek == DayOfWeek.Sunday || (doctorId > 0 && GetAvailableTimesForDoctor(doctorId, date).Count == 0))
                    result.Add(date);
            }

            return result;
        }

        public static AppointmentOperationResult Book(CurrentUser user, int doctorId, DateTime date, TimeSpan time, string reason)
        {
            return Book(user, doctorId, date, time, reason, Guid.NewGuid());
        }

        public static AppointmentOperationResult Book(CurrentUser user, int doctorId, DateTime date, TimeSpan time, string reason, Guid requestId)
        {
            if (!WebsitePermissions.Allows(user, WebsitePermission.OwnAppointments))
                return AppointmentOperationResult.Failed("Only patients can book their own appointments online.");
            var patientRecord = PatientRepository.GetById(int.Parse(user.Id));
            if (patientRecord == null || patientRecord.PatientStatus != "Active")
                return AppointmentOperationResult.Failed("Your account is not available for online appointments.");
            var error = SchedulingPolicy.Validate(date, time, SchedulingPolicy.ClinicNow);
            if (error != null)
                return AppointmentOperationResult.Failed(error);
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
                return AppointmentOperationResult.Failed("Enter a reason for your visit, up to 500 characters.");
            var doctor = DoctorRepository.GetById(doctorId);
            if (doctor == null || !SchedulingPolicy.Candidates(date, doctor.ShiftName).Contains(time))
                return AppointmentOperationResult.Failed("Choose an available doctor and time.");
            try
            {
                using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    connection.Open();
                    using (var tx = connection.BeginTransaction(IsolationLevel.Serializable))
                    {
                        LockSchedule(connection, tx);
                        using (var prior = new SqlCommand("SELECT appointmentID,doctorStaffID,appointmentDate,appointmentTime,reason,bookingChannel FROM dbo.Appointment WHERE websiteRequestId=@Request AND patientID=@Patient", connection, tx))
                        {
                            prior.Parameters.Add("@Request", SqlDbType.UniqueIdentifier).Value = requestId;
                            prior.Parameters.Add("@Patient", SqlDbType.Int).Value = int.Parse(user.Id);
                            string existingId = null;
                            using (var reader = prior.ExecuteReader())
                                if (reader.Read())
                                {
                                    if ((int)reader["doctorStaffID"] != doctorId || (DateTime)reader["appointmentDate"] != date.Date || (TimeSpan)reader["appointmentTime"] != time || Convert.ToString(reader["reason"]) != reason.Trim() || Convert.ToString(reader["bookingChannel"]) != "Website")
                                        return AppointmentOperationResult.Failed("This booking request was already used for different details.");
                                    existingId = reader["appointmentID"].ToString();
                                }

                            if (existingId != null)
                            {
                                tx.Commit();
                                return AppointmentOperationResult.Success("This appointment request has already been saved.", GetAppointment(user, existingId));
                            }
                        }

                        if (HasOverlap(connection, tx, int.Parse(user.Id), doctorId, date, time, 0))
                            return AppointmentOperationResult.Failed("The patient or doctor already has an overlapping appointment. Refresh availability.");
                        const string sql = @"DECLARE @New TABLE(Id INT); INSERT dbo.Appointment(patientID,doctorStaffID,appointmentDate,appointmentTime,reason,appointmentStatus,isDeleted,bookingChannel,websiteRequestId)
OUTPUT inserted.appointmentID INTO @New VALUES(@Patient,@Doctor,@Date,@Time,@Reason,'Booked',0,'Website',@Request); SELECT Id FROM @New;";
                        int id;
                        using (var command = new SqlCommand(sql, connection, tx))
                        {
                            AddSlot(command, int.Parse(user.Id), doctorId, date, time, reason.Trim());
                            command.Parameters.Add("@Request", SqlDbType.UniqueIdentifier).Value = requestId;
                            id = (int)command.ExecuteScalar();
                        }

                        AddEvent(connection, tx, id, int.Parse(user.Id), "Created", null, date, time);
                        NotificationOutbox.Queue(connection, tx, id, int.Parse(user.Id), "Created", requestId.ToString("N"), date, time);
                        tx.Commit();
                        return AppointmentOperationResult.Success("Your appointment has been booked. Confirmation is queued.", GetAppointment(user, id.ToString()));
                    }
                }
            }
            catch (SqlException ex)when (IsScheduleConflict(ex))
            {
                return AppointmentOperationResult.Failed(Accounts.AccountFailureText.Describe(ex, "Appointment"));
            }
        }

        public static AppointmentOperationResult BookForPatient(CurrentUser user, int patient, int doctor, DateTime date, TimeSpan time, string reason)
        {
            return AppointmentOperationResult.Failed("Staff appointment booking is available in the desktop application.");
        }

        public static IList<ClinicAppointment> GetAppointments(CurrentUser user)
        {
            var result = new List<ClinicAppointment>();
            var scope = Scope(user);
            if (scope == null)
                return result;
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(SelectSql + scope + " ORDER BY a.appointmentDate DESC,a.appointmentTime DESC", connection))
            {
                command.Parameters.Add("@Actor", SqlDbType.Int).Value = int.Parse(user.Id);
                connection.Open();
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        result.Add(Read(reader, user));
            }

            return result;
        }

        public static ClinicAppointment GetAppointment(CurrentUser user, string value)
        {
            int id;
            var scope = Scope(user);
            if (scope == null || !int.TryParse(value, out id))
                return null;
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(SelectSql + scope + " AND a.appointmentID=@Id", connection))
            {
                command.Parameters.Add("@Actor", SqlDbType.Int).Value = int.Parse(user.Id);
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                connection.Open();
                using (var reader = command.ExecuteReader())
                    return reader.Read() ? Read(reader, user) : null;
            }
        }

        public static AppointmentOperationResult Update(CurrentUser user, string id, int doctor, DateTime date, TimeSpan time, string reason, string status)
        {
            return Reschedule(user, id, doctor, date, time, reason, status, null);
        }

        public static AppointmentOperationResult Reschedule(CurrentUser user, string id, int doctor, DateTime date, TimeSpan time, string reason, string status, byte[] expected)
        {
            if (status != "Booked")
                return AppointmentOperationResult.Failed("Appointment completion and check-in are managed at the clinic.");
            var error = SchedulingPolicy.Validate(date, time, SchedulingPolicy.ClinicNow);
            if (error != null)
                return AppointmentOperationResult.Failed(error);
            var doctorRecord = DoctorRepository.GetById(doctor);
            if (doctorRecord == null || !SchedulingPolicy.Candidates(date, doctorRecord.ShiftName).Contains(time))
                return AppointmentOperationResult.Failed("Choose an available doctor and time.");
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
                return AppointmentOperationResult.Failed("Enter a reason up to 500 characters.");
            return Change(user, id, doctor, date, time, reason, false, expected);
        }

        public static AppointmentOperationResult Cancel(CurrentUser user, string id)
        {
            return Cancel(user, id, null);
        }

        public static AppointmentOperationResult Cancel(CurrentUser user, string id, byte[] expected)
        {
            return Change(user, id, 0, DateTime.MinValue, TimeSpan.Zero, null, true, expected);
        }

        private static AppointmentOperationResult Change(CurrentUser user, string value, int doctor, DateTime date, TimeSpan time, string reason, bool cancel, byte[] expected)
        {
            int id;
            if (!WebsitePermissions.Allows(user, WebsitePermission.OwnAppointments) || !int.TryParse(value, out id))
                return AppointmentOperationResult.Failed("You cannot change this appointment online.");
            try
            {
                using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    connection.Open();
                    using (var tx = connection.BeginTransaction(IsolationLevel.Serializable))
                    {
                        LockSchedule(connection, tx);
                        ClinicAppointment prior;
                        using (var read = new SqlCommand(SelectSql + " AND a.patientID=@Actor AND a.appointmentID=@Id AND p.patientStatus='Active' AND p.isDeleted=0", connection, tx))
                        {
                            read.Parameters.Add("@Actor", SqlDbType.Int).Value = int.Parse(user.Id);
                            read.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                            using (var reader = read.ExecuteReader())
                                prior = reader.Read() ? Read(reader, user) : null;
                        }

                        if (prior == null || !SchedulingPolicy.CanPatientChange(prior.Status, prior.ScheduledStart))
                            return AppointmentOperationResult.Failed("Only your future booked appointments can be changed online.");
                        if (expected != null && !expected.SequenceEqual(prior.Revision))
                            return AppointmentOperationResult.Failed("This appointment changed. Reload it before trying again.");
                        if (!cancel && HasOverlap(connection, tx, int.Parse(user.Id), doctor, date, time, id))
                            return AppointmentOperationResult.Failed("The patient or doctor already has an overlapping appointment.");
                        using (var command = new SqlCommand(cancel ? "UPDATE dbo.Appointment SET appointmentStatus='Cancelled' WHERE appointmentID=@Id AND patientID=@Patient AND websiteRevision=@Revision" : "UPDATE dbo.Appointment SET doctorStaffID=@Doctor,appointmentDate=@Date,appointmentTime=@Time,reason=@Reason WHERE appointmentID=@Id AND patientID=@Patient AND websiteRevision=@Revision", connection, tx))
                        {
                            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                            command.Parameters.Add("@Revision", SqlDbType.Timestamp).Value = prior.Revision;
                            AddSlot(command, int.Parse(user.Id), doctor, date == DateTime.MinValue ? prior.AppointmentDate : date, time, reason);
                            if (command.ExecuteNonQuery() != 1)
                                return AppointmentOperationResult.Failed("This appointment changed. Refresh and try again.");
                        }

                        var newDate = cancel ? prior.AppointmentDate : date;
                        var newTime = cancel ? prior.AppointmentTime : time;
                        AddEvent(connection, tx, id, int.Parse(user.Id), cancel ? "Cancelled" : "Rescheduled", prior, newDate, newTime);
                        NotificationOutbox.Queue(connection, tx, id, int.Parse(user.Id), cancel ? "Cancelled" : "Rescheduled", Convert.ToBase64String(prior.Revision), newDate, newTime, prior.AppointmentDate, prior.AppointmentTime);
                        tx.Commit();
                        return AppointmentOperationResult.Success(cancel ? "Your appointment has been cancelled." : "Your appointment has been rescheduled.", GetAppointment(user, value));
                    }
                }
            }
            catch (SqlException ex)when (IsScheduleConflict(ex))
            {
                return AppointmentOperationResult.Failed(Accounts.AccountFailureText.Describe(ex, "Appointment"));
            }
        }

        public static int GetUpcomingCount(CurrentUser user)
        {
            return GetAppointments(user).Count(a => a.Status == "Booked" && a.ScheduledStart > SchedulingPolicy.ClinicNow);
        }

        private static bool IsScheduleConflict(SqlException ex)
        {
            return ex.Number == 51401 || ex.Number == 51403 || ex.Number == 51404 || ex.Number == 51405 || ex.Number == 51408 || ex.Number == 1205 || ex.Number == 50030 || ex.Number == 50031 || ex.Number == 50032 || ex.Number == 2601 || ex.Number == 2627;
        }

        private static string Scope(CurrentUser user)
        {
            if (WebsitePermissions.Allows(user, WebsitePermission.OwnAppointments))
                return " AND a.patientID=@Actor";
            if (WebsitePermissions.Allows(user, WebsitePermission.AssignedAppointments))
                return " AND a.doctorStaffID=@Actor";
            if (WebsitePermissions.Allows(user, WebsitePermission.AppointmentSchedule))
                return "";
            return null;
        }

        private static void LockSchedule(SqlConnection connection, SqlTransaction tx)
        {
            using (var command = new SqlCommand("DECLARE @r INT; EXEC @r=sys.sp_getapplock @Resource=N'Clinic.SharedAppointmentSchedule',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 50030,'The schedule is busy.',1;", connection, tx))
                command.ExecuteNonQuery();
        }

        private static bool HasOverlap(SqlConnection connection, SqlTransaction tx, int patient, int doctor, DateTime date, TimeSpan time, int excluded)
        {
            using (var command = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Appointment a WITH(UPDLOCK,HOLDLOCK)
                JOIN dbo.Patient p ON p.patientID=a.patientID JOIN dbo.Staff s ON s.staffID=a.doctorStaffID
                WHERE a.isDeleted=0 AND a.appointmentStatus NOT IN('Cancelled','Missed') AND a.appointmentDate=@Date AND a.appointmentID<>@Excluded
                AND ABS(DATEDIFF(SECOND,a.appointmentTime,@Time))<3600 AND
                (p.PersonId=(SELECT PersonId FROM dbo.Patient WHERE patientID=@Patient)
                 OR s.PersonId=(SELECT PersonId FROM dbo.Patient WHERE patientID=@Patient)
                 OR p.PersonId=(SELECT PersonId FROM dbo.Staff WHERE staffID=@Doctor)
                 OR s.PersonId=(SELECT PersonId FROM dbo.Staff WHERE staffID=@Doctor))", connection, tx))
            {
                AddSlot(command, patient, doctor, date, time, null);
                command.Parameters.Add("@Excluded", SqlDbType.Int).Value = excluded;
                return (int)command.ExecuteScalar() > 0;
            }
        }

        private static void AddSlot(SqlCommand command, int patient, int doctor, DateTime date, TimeSpan time, string reason)
        {
            command.Parameters.Add("@Patient", SqlDbType.Int).Value = patient;
            command.Parameters.Add("@Doctor", SqlDbType.Int).Value = doctor;
            command.Parameters.Add("@Date", SqlDbType.Date).Value = date.Date;
            command.Parameters.Add("@Time", SqlDbType.Time).Value = time;
            command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = (object)reason ?? DBNull.Value;
        }

        private static void AddEvent(SqlConnection connection, SqlTransaction tx, int id, int actor, string type, ClinicAppointment prior, DateTime date, TimeSpan time)
        {
            using (var command = new SqlCommand("INSERT dbo.AppointmentEvent(AppointmentId,EventType,ActorPatientId,ActorAccountId,ClientType,PreviousDate,PreviousTime,NewDate,NewTime) VALUES(@Id,@Type,@Actor,(SELECT a.AccountId FROM dbo.Account a JOIN dbo.Patient p ON p.PersonId=a.PersonId WHERE p.patientID=@Actor),'Website',@PreviousDate,@PreviousTime,@Date,@Time)", connection, tx))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                command.Parameters.Add("@Type", SqlDbType.NVarChar, 32).Value = type;
                command.Parameters.Add("@Actor", SqlDbType.Int).Value = actor;
                command.Parameters.Add("@PreviousDate", SqlDbType.Date).Value = prior == null ? DBNull.Value : (object)prior.AppointmentDate;
                command.Parameters.Add("@PreviousTime", SqlDbType.Time).Value = prior == null ? DBNull.Value : (object)prior.AppointmentTime;
                command.Parameters.Add("@Date", SqlDbType.Date).Value = date.Date;
                command.Parameters.Add("@Time", SqlDbType.Time).Value = time;
                command.ExecuteNonQuery();
            }
        }

        private const string SelectSql = @"SELECT a.*,p.firstName+' '+p.lastName AS PatientName,s.firstName+' '+s.lastName AS DoctorName FROM dbo.Appointment a JOIN dbo.vw_PatientDirectory p ON p.patientID=a.patientID JOIN dbo.vw_StaffDirectory s ON s.staffID=a.doctorStaffID WHERE a.isDeleted=0";
        private static ClinicAppointment Read(IDataRecord row, CurrentUser user)
        {
            return new ClinicAppointment
            {
                Id = row["appointmentID"].ToString(),
                PatientUserId = row["patientID"].ToString(),
                PatientName = row["PatientName"].ToString(),
                DoctorStaffId = (int)row["doctorStaffID"],
                DoctorName = row["DoctorName"].ToString(),
                AppointmentDate = (DateTime)row["appointmentDate"],
                AppointmentTime = (TimeSpan)row["appointmentTime"],
                Reason = user.Role == UserRole.HospitalAdmin ? null : row["reason"] as string,
                Status = row["appointmentStatus"].ToString(),
                Revision = (byte[])row["websiteRevision"]
            };
        }
    }

    public sealed class ClinicAppointment
    {
        public string Id { get; set; }
        public string PatientUserId { get; set; }
        public string PatientName { get; set; }
        public string PatientEmail { get; set; }
        public int DoctorStaffId { get; set; }
        public string DoctorName { get; set; }
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public byte[] Revision { get; set; }

        public string DisplayStatus
        {
            get
            {
                return Status == "CheckedIn" ? "Checked In" : Status == "InProgress" ? "In Progress" : Status;
            }
        }

        public DateTime ScheduledStart
        {
            get
            {
                return AppointmentDate.Date + AppointmentTime;
            }
        }
    }

    public sealed class AppointmentOperationResult
    {
        private AppointmentOperationResult(bool succeeded, string message, ClinicAppointment appointment)
        {
            Succeeded = succeeded;
            Message = message;
            Appointment = appointment;
        }

        public bool Succeeded { get; private set; }
        public string Message { get; private set; }
        public ClinicAppointment Appointment { get; private set; }

        public static AppointmentOperationResult Success(string message, ClinicAppointment appointment)
        {
            return new AppointmentOperationResult(true, message, appointment);
        }

        public static AppointmentOperationResult Failed(string message)
        {
            return new AppointmentOperationResult(false, message, null);
        }
    }
}
