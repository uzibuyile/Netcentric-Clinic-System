using System;
using System.Collections.Generic;
using System.Data;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed class DashboardCard
    {
        public string Title, Filter;
        public Module Module;
        public int Count;
    }

    public static partial class ClinicStore
    {
        public static List<DashboardCard> Dashboard(CurrentUser actor)
        {
            var cards = new List<DashboardCard>();
            if (actor.Role == UserRole.SystemAdmin)
            {
                cards.Add(new DashboardCard { Title = "Staff", Module = Module.Staff, Filter = "All" });
                cards.Add(new DashboardCard { Title = "Active staff", Module = Module.Staff, Filter = "Active" });
                cards.Add(new DashboardCard { Title = "Awaiting activation", Module = Module.Staff, Filter = "Pending activation" });
                cards.Add(new DashboardCard { Title = "Disabled sign-in", Module = Module.Staff, Filter = "Disabled sign-in" });
            }
            else
            {
                cards.Add(new DashboardCard { Title = "Today's appointments", Module = Module.Appointments, Filter = "Today" });
                cards.Add(new DashboardCard { Title = "Checked in", Module = Module.Appointments, Filter = "CheckedIn" });
                cards.Add(new DashboardCard { Title = actor.Role == UserRole.HospitalAdmin ? "Pending requests" : "Patients", Module = actor.Role == UserRole.HospitalAdmin ? Module.Requests : Module.Patients, Filter = actor.Role == UserRole.HospitalAdmin ? "Pending" : "All" });
                cards.Add(new DashboardCard { Title = "Open tasks", Module = Module.Tasks, Filter = "Open" });
            }

            foreach (var card in cards)
                card.Count = List(actor, card.Module, "", card.Filter, false).Total;
            return cards;
        }

        public static readonly string[] ReportNames =
        {
            "Appointments",
            "Frequent patients (10+ visits)",
            "Bookings by channel",
            "Receptionist productivity",
            "Doctor productivity",
            "Pending patient actions"
        };
        public static DataTable Report(CurrentUser actor, string name, DateTime start, DateTime end)
        {
            Db.Demand(actor, UserRole.HospitalAdmin);
            if (start.Date > end.Date)
                throw new ClinicProblem("The start date must be before the end date.");
            string sql;
            switch (name)
            {
                case "Appointments":
                    sql = @"SELECT a.appointmentDate AS [Date],a.appointmentTime AS [Time],pt.patientNumber AS [Patient number],p.firstName+' '+p.lastName AS Patient,
dp.firstName+' '+dp.lastName AS Doctor,a.reason AS Reason,a.appointmentStatus AS Status,a.bookingChannel AS Channel,COALESCE(bp.firstName+' '+bp.lastName,'Patient') AS [Booked by]
FROM dbo.Appointment a JOIN dbo.Patient pt ON pt.patientID=a.patientID JOIN dbo.Person p ON p.PersonId=pt.PersonId
JOIN dbo.Staff ds ON ds.staffID=a.doctorStaffID JOIN dbo.Person dp ON dp.PersonId=ds.PersonId
LEFT JOIN dbo.Staff bs ON bs.staffID=a.bookedByStaffID LEFT JOIN dbo.Person bp ON bp.PersonId=bs.PersonId
WHERE a.isDeleted=0 AND a.appointmentDate BETWEEN @Start AND @End ORDER BY a.appointmentDate DESC,a.appointmentTime DESC";
                    break;
                case "Frequent patients (10+ visits)":
                    sql = @"SELECT pt.patientNumber AS [Patient number],p.firstName+' '+p.lastName AS Patient,COUNT(*) AS [Completed visits],
COUNT(DISTINCT LOWER(LTRIM(RTRIM(c.diagnosis)))) AS [Distinct diagnosis entries],COUNT(DISTINCT c.doctorStaffID) AS [Doctors seen],
MIN(c.consultationDate) AS [First visit],MAX(c.consultationDate) AS [Last visit]
FROM dbo.Consultation c JOIN dbo.Patient pt ON pt.patientID=c.patientID JOIN dbo.Person p ON p.PersonId=pt.PersonId
WHERE c.isDeleted=0 AND c.consultationStatus='Completed' AND pt.isDeleted=0 AND p.isDeleted=0
GROUP BY pt.patientID,pt.patientNumber,p.firstName,p.lastName HAVING COUNT(*)>=10 ORDER BY [Completed visits] DESC";
                    break;
                case "Bookings by channel":
                    sql = @"SELECT bookingChannel AS Channel,COUNT(*) AS [Bookings],
SUM(CASE WHEN appointmentStatus IN('Booked','CheckedIn','InProgress') AND appointmentDate>=CONVERT(DATE,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'South Africa Standard Time') THEN 1 ELSE 0 END) AS Upcoming,
SUM(CASE WHEN appointmentStatus='Completed' THEN 1 ELSE 0 END) AS Completed,SUM(CASE WHEN appointmentStatus='Missed' THEN 1 ELSE 0 END) AS Missed,
SUM(CASE WHEN appointmentStatus='Cancelled' THEN 1 ELSE 0 END) AS Cancelled FROM dbo.Appointment WHERE isDeleted=0 AND appointmentDate BETWEEN @Start AND @End GROUP BY bookingChannel";
                    break;
                case "Receptionist productivity":
                    // Patient/task creation dates are absent; these totals are explicitly all-time.
                    sql = @"SELECT s.staffNumber AS [Staff number],p.firstName+' '+p.lastName AS Receptionist,s.staffStatus AS Status,
(SELECT COUNT(*) FROM dbo.Appointment a WHERE a.bookedByStaffID=s.staffID AND a.isDeleted=0) AS [Bookings],
(SELECT COUNT(*) FROM dbo.Patient pt WHERE pt.createdByStaffID=s.staffID AND pt.isDeleted=0) AS [Patients registered],
(SELECT COUNT(*) FROM dbo.StaffTask t WHERE t.assignedToStaffID=s.staffID AND t.isDeleted=0) AS [Assigned tasks]
FROM dbo.Receptionist r JOIN dbo.Staff s ON s.staffID=r.staffID JOIN dbo.Person p ON p.PersonId=s.PersonId ORDER BY Receptionist";
                    break;
                case "Doctor productivity":
                    sql = @"SELECT s.staffNumber AS [Staff number],p.firstName+' '+p.lastName AS Doctor,d.specialization AS Specialisation,s.staffStatus AS Status,d.availabilityStatus AS Availability,
(SELECT COUNT(*) FROM dbo.Appointment a WHERE a.doctorStaffID=s.staffID AND a.isDeleted=0) AS [Appointments],
(SELECT COUNT(*) FROM dbo.Consultation c WHERE c.doctorStaffID=s.staffID AND c.isDeleted=0 AND c.consultationStatus='Completed') AS [Consultations completed],
(SELECT COUNT(*) FROM dbo.Prescription pr WHERE pr.doctorStaffID=s.staffID AND pr.isDeleted=0) AS [Prescriptions created]
FROM dbo.Doctor d JOIN dbo.Staff s ON s.staffID=d.staffID JOIN dbo.Person p ON p.PersonId=s.PersonId ORDER BY Doctor";
                    break;
                case "Pending patient actions":
                    sql = @"SELECT pt.patientNumber AS [Patient number],pn.firstName+' '+pn.lastName AS Patient,r.requestReason AS Reason,p.firstName+' '+p.lastName AS [Requested by]
FROM dbo.PatientActionRequest r JOIN dbo.Patient pt ON pt.patientID=r.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId
JOIN dbo.Staff s ON s.staffID=r.requestedByStaffID JOIN dbo.Person p ON p.PersonId=s.PersonId WHERE r.isDeleted=0 AND r.requestStatus='Pending' ORDER BY r.requestID DESC";
                    break;
                default:
                    throw new ClinicProblem("Choose a report.");
            }

            using (var c = Db.Open())
            using (var tx = c.BeginTransaction())
            {
                Db.Guard(c, tx, actor);
                var result = Db.Table(c, tx, sql, "@Start", start.Date, "@End", end.Date);
                tx.Commit();
                return result;
            }
        }

        public static void MaintainNotifications()
        {
            using (var c = Db.Open())
                Db.Execute(c, null, "EXEC dbo.MarkMissedAppointments");
            NotificationOutbox.Maintenance();
            NotificationOutbox.ProcessBatch(10);
        }
    }
}
