using System;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public static class PortalRepository
    {
        public static DataTable Patients(CurrentUser user, string search)
        {
            WebsitePermissions.Demand(user, WebsitePermission.PatientLookup);
            return Query("SELECT patientNumber AS [Patient number],firstName AS [First name],lastName AS [Surname],patientStatus AS [Status] FROM dbo.vw_PatientDirectory WHERE isDeleted=0 AND (firstName LIKE @Search OR lastName LIKE @Search OR patientNumber LIKE @Search) ORDER BY lastName,firstName", new SqlParameter("@Search", SqlDbType.NVarChar, 102) { Value = "%" + (search ?? string.Empty).Trim() + "%" });
        }

        public static DataTable Tasks(CurrentUser user, string status)
        {
            var management = WebsitePermissions.Allows(user, WebsitePermission.ManagedTasks);
            if (!management)
                WebsitePermissions.Demand(user, WebsitePermission.AssignedTasks);
            return Query(@"SELECT t.taskTitle AS Task,t.taskDescription AS Description,s.firstName+' '+s.lastName AS [Assigned to],a.firstName+' '+a.lastName AS [Assigned by],t.taskStatus AS Status,t.dueDate AS [Due date],CASE WHEN t.dueDate<CONVERT(DATE,GETDATE()) AND t.taskStatus<>'Completed' THEN 'Overdue' ELSE '' END AS Attention
FROM dbo.StaffTask t JOIN dbo.vw_StaffDirectory s ON s.staffID=t.assignedToStaffID JOIN dbo.vw_StaffDirectory a ON a.staffID=t.assignedByStaffID
WHERE t.isDeleted=0 AND (@Management=1 OR t.assignedToStaffID=@Actor) AND (@Status='' OR t.taskStatus=@Status) ORDER BY t.dueDate,t.taskID DESC", new SqlParameter("@Management", SqlDbType.Bit) { Value = management }, new SqlParameter("@Actor", SqlDbType.Int) { Value = int.Parse(user.Id) }, new SqlParameter("@Status", SqlDbType.NVarChar, 40) { Value = status ?? "" });
        }

        public static DataTable StaffDirectory(CurrentUser user)
        {
            WebsitePermissions.Demand(user, WebsitePermission.StaffDirectory);
            return Query(@"SELECT s.staffNumber AS [Staff number],s.firstName+' '+s.lastName AS Name,s.staffRole AS Role,s.staffStatus AS Status,d.specialization AS Specialisation,d.availabilityStatus AS Availability,d.shiftName AS Shift FROM dbo.vw_StaffDirectory s LEFT JOIN dbo.Doctor d ON d.staffID=s.staffID AND d.isDeleted=0 WHERE s.isDeleted=0 ORDER BY s.staffRole,s.lastName");
        }

        public static DataTable Accounts(CurrentUser user, string search)
        {
            WebsitePermissions.Demand(user, WebsitePermission.AccountOverview);
            return Query(@"SELECT s.staffNumber AS [Staff number],s.firstName+' '+s.lastName AS Name,s.staffRole AS Role,s.staffStatus AS Status,
COALESCE(l.AccountStatus,'Not activated') AS [Account status],
CASE WHEN l.LockedUntilUtc>SYSUTCDATETIME() THEN 'Temporarily locked' ELSE 'Available' END AS [Sign-in status]
FROM dbo.vw_StaffDirectory s LEFT JOIN dbo.Account l ON l.PersonId=s.PersonId
WHERE s.isDeleted=0 AND (s.firstName LIKE @Search OR s.lastName LIKE @Search OR s.staffNumber LIKE @Search) ORDER BY s.staffRole,s.lastName", new SqlParameter("@Search", SqlDbType.NVarChar, 102) { Value = "%" + (search ?? "").Trim() + "%" });
        }

        public static DataTable PatientRequests(CurrentUser user)
        {
            WebsitePermissions.Demand(user, WebsitePermission.PatientRequestSummaries);
            return Query(@"SELECT r.requestID AS [Request number],p.patientNumber AS [Patient number],
p.firstName+' '+p.lastName AS Patient,CASE WHEN r.actionType='DeletePatient' THEN 'Delete patient' ELSE r.actionType END AS [Requested action],
s.firstName+' '+s.lastName AS [Requested by],r.requestStatus AS Status,
a.firstName+' '+a.lastName AS [Reviewed by]
FROM dbo.PatientActionRequest r
JOIN dbo.vw_PatientDirectory p ON p.patientID=r.patientID
JOIN dbo.vw_StaffDirectory s ON s.staffID=r.requestedByStaffID
LEFT JOIN dbo.vw_StaffDirectory a ON a.staffID=r.reviewedByAdminStaffID
WHERE r.isDeleted=0 ORDER BY CASE WHEN r.requestStatus='Pending' THEN 0 ELSE 1 END,r.requestID DESC");
        }

        public static DataTable SecurityEvents(CurrentUser user)
        {
            WebsitePermissions.Demand(user, WebsitePermission.SecurityOverview);
            return Query("SELECT TOP(100) OccurredAtUtc AS [Time (UTC)],EventType AS Event,ClientType AS [Client],AccountId AS [Account reference],Outcome FROM dbo.SecurityEvent ORDER BY SecurityEventId DESC");
        }

        public static DataTable NotificationHealth(CurrentUser user)
        {
            WebsitePermissions.Demand(user, WebsitePermission.SystemStatus);
            return Query("SELECT Status,COUNT(*) AS Messages,SUM(AttemptCount) AS Attempts,MAX(CreatedAtUtc) AS [Latest queued (UTC)] FROM dbo.Notification GROUP BY Status");
        }

        public static DataTable DailyReport(CurrentUser user, DateTime from, DateTime until)
        {
            WebsitePermissions.Demand(user, WebsitePermission.OperationalReports);
            ValidateRange(from, until);
            return Query(@"SELECT appointmentDate AS [Date],COUNT(*) AS Total,SUM(CASE WHEN appointmentStatus='Booked' THEN 1 ELSE 0 END) AS Booked,SUM(CASE WHEN appointmentStatus='CheckedIn' THEN 1 ELSE 0 END) AS [Checked in],SUM(CASE WHEN appointmentStatus='InProgress' THEN 1 ELSE 0 END) AS [In progress],SUM(CASE WHEN appointmentStatus='Completed' THEN 1 ELSE 0 END) AS Completed,SUM(CASE WHEN appointmentStatus='Cancelled' THEN 1 ELSE 0 END) AS Cancelled,SUM(CASE WHEN appointmentStatus='Missed' THEN 1 ELSE 0 END) AS Missed FROM dbo.Appointment WHERE isDeleted=0 AND appointmentDate BETWEEN @From AND @Until GROUP BY appointmentDate ORDER BY appointmentDate", new SqlParameter("@From", SqlDbType.Date) { Value = from.Date }, new SqlParameter("@Until", SqlDbType.Date) { Value = until.Date });
        }

        public static DataTable WorkloadReport(CurrentUser user, DateTime from, DateTime until)
        {
            WebsitePermissions.Demand(user, WebsitePermission.OperationalReports);
            ValidateRange(from, until);
            return Query(@"SELECT s.firstName+' '+s.lastName AS Doctor,COUNT(*) AS Appointments,SUM(CASE WHEN a.appointmentStatus='Completed' THEN 1 ELSE 0 END) AS Completed FROM dbo.Appointment a JOIN dbo.vw_StaffDirectory s ON s.staffID=a.doctorStaffID WHERE a.isDeleted=0 AND a.appointmentDate BETWEEN @From AND @Until GROUP BY s.staffID,s.firstName,s.lastName ORDER BY Appointments DESC", new SqlParameter("@From", SqlDbType.Date) { Value = from.Date }, new SqlParameter("@Until", SqlDbType.Date) { Value = until.Date });
        }

        public static DataTable Consultations(CurrentUser user, int appointmentId)
        {
            WebsitePermissions.Demand(user, WebsitePermission.AssignedClinicalHistory);
            return Query(@"SELECT c.consultationDate AS [Date],c.consultationStatus AS Status,c.symptoms AS Symptoms,c.diagnosis AS Diagnosis,c.consultationNotes AS Notes FROM dbo.Consultation c JOIN dbo.Appointment a ON a.appointmentID=c.appointmentID AND a.patientID=c.patientID AND a.doctorStaffID=c.doctorStaffID WHERE c.isDeleted=0 AND a.isDeleted=0 AND a.appointmentID=@Appointment AND c.doctorStaffID=@Actor ORDER BY c.consultationDate DESC", new SqlParameter("@Appointment", SqlDbType.Int) { Value = appointmentId }, new SqlParameter("@Actor", SqlDbType.Int) { Value = int.Parse(user.Id) });
        }

        public static DataTable Prescriptions(CurrentUser user, int appointmentId)
        {
            WebsitePermissions.Demand(user, WebsitePermission.AssignedClinicalHistory);
            return Query(@"SELECT p.medicationName AS Medication,p.dosage AS Dosage,p.instructions AS Instructions,p.startDate AS [Start date],p.endDate AS [End date] FROM dbo.Prescription p JOIN dbo.Consultation c ON c.consultationID=p.consultationID AND c.patientID=p.patientID AND c.doctorStaffID=p.doctorStaffID JOIN dbo.Appointment a ON a.appointmentID=c.appointmentID AND a.patientID=c.patientID AND a.doctorStaffID=c.doctorStaffID WHERE p.isDeleted=0 AND c.isDeleted=0 AND a.isDeleted=0 AND a.appointmentID=@Appointment AND p.doctorStaffID=@Actor ORDER BY p.startDate DESC", new SqlParameter("@Appointment", SqlDbType.Int) { Value = appointmentId }, new SqlParameter("@Actor", SqlDbType.Int) { Value = int.Parse(user.Id) });
        }

        private static void ValidateRange(DateTime from, DateTime until)
        {
            if (until < from || (until - from).TotalDays > 366)
                throw new ArgumentException("Choose an ordered date range of up to one year.");
        }

        internal static DataTable Query(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                    adapter.Fill(table);
                return table;
            }
        }
    }
}
