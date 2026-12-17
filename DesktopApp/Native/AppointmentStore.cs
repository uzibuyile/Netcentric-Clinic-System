using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed class AppointmentInput
    {
        public int PatientId, DoctorId;
        public DateTime Date;
        public TimeSpan Time;
        public string Reason;
        public Guid RequestId = Guid.NewGuid();
    }

    public static partial class ClinicStore
    {
        public static IList<TimeSpan> AvailableTimes(CurrentUser actor, int patient, int doctor, DateTime date, int excluded = 0)
        {
            Db.Demand(actor, UserRole.Receptionist);
            using (var c = Db.Open())
            {
                Db.Guard(c, null, actor);
                var people = Db.Table(c, null, @"SELECT pt.PersonId AS PatientPerson,s.PersonId AS DoctorPerson,d.shiftName
FROM dbo.Patient pt JOIN dbo.Person pp ON pp.PersonId=pt.PersonId
CROSS JOIN dbo.Doctor d JOIN dbo.Staff s ON s.staffID=d.staffID JOIN dbo.Person dp ON dp.PersonId=s.PersonId
WHERE pt.patientID=@Patient AND pt.isDeleted=0 AND pp.isDeleted=0 AND pt.patientStatus='Active'
AND d.staffID=@Doctor AND d.isDeleted=0 AND d.availabilityStatus='Available' AND s.isDeleted=0 AND dp.isDeleted=0
AND s.staffStatus='Active' AND s.staffRole='Doctor'", "@Patient", patient, "@Doctor", doctor);
                if (people.Rows.Count != 1)
                    return new List<TimeSpan>();
                var row = people.Rows[0];
                var occupied = Db.Table(c, null, @"SELECT a.appointmentTime FROM dbo.Appointment a
JOIN dbo.Patient pt ON pt.patientID=a.patientID JOIN dbo.Staff ds ON ds.staffID=a.doctorStaffID
WHERE a.appointmentDate=@Date AND a.isDeleted=0 AND a.appointmentStatus NOT IN('Cancelled','Missed')
AND a.appointmentID<>@Excluded AND (pt.PersonId IN(@PatientPerson,@DoctorPerson) OR ds.PersonId IN(@PatientPerson,@DoctorPerson))", "@Date", date.Date, "@Excluded", excluded, "@PatientPerson", row["PatientPerson"], "@DoctorPerson", row["DoctorPerson"]);
                return SchedulingPolicy.Candidates(date.Date, Db.Text(row, "shiftName")).Where(slot => !occupied.Rows.Cast<DataRow>().Any(busy => SchedulingPolicy.Overlaps(slot, (TimeSpan)busy["appointmentTime"]))).ToList();
            }
        }

        public static DataTable Choices(CurrentUser actor, string kind)
        {
            using (var c = Db.Open())
            {
                Db.Guard(c, null, actor);
                if (kind == "Patients")
                {
                    Db.Demand(actor, UserRole.Receptionist, UserRole.Doctor);
                    return Db.Table(c, null, @"SELECT pt.patientID AS Id,pt.patientNumber+' · '+pn.firstName+' '+pn.lastName AS Label
FROM dbo.Patient pt JOIN dbo.Person pn ON pn.PersonId=pt.PersonId WHERE pt.isDeleted=0 AND pn.isDeleted=0 AND pt.patientStatus='Active'" + (actor.Role == UserRole.Doctor ? " AND " + Modules.AssignedPatient : "") + " ORDER BY pn.lastName,pn.firstName", "@Actor", int.Parse(actor.Id));
                }

                if (kind == "Doctors")
                {
                    Db.Demand(actor, UserRole.Receptionist);
                    return Db.Table(c, null, @"SELECT d.staffID AS Id,p.firstName+' '+p.lastName+COALESCE(' · '+d.specialization,'') AS Label
FROM dbo.Doctor d JOIN dbo.Staff s ON s.staffID=d.staffID JOIN dbo.Person p ON p.PersonId=s.PersonId
WHERE d.isDeleted=0 AND s.isDeleted=0 AND p.isDeleted=0 AND s.staffStatus='Active' AND s.staffRole='Doctor'
AND d.availabilityStatus='Available' AND d.shiftName='FullDay' ORDER BY p.lastName,p.firstName");
                }

                if (kind == "Staff")
                {
                    Db.Demand(actor, UserRole.HospitalAdmin);
                    return Db.Table(c, null, @"SELECT s.staffID AS Id,p.firstName+' '+p.lastName+' · '+
(CASE s.staffRole WHEN 'SystemAdmin' THEN 'System Administrator' WHEN 'HospitalAdmin' THEN 'Hospital Administrator' ELSE s.staffRole END) COLLATE DATABASE_DEFAULT AS Label
FROM dbo.Staff s JOIN dbo.Person p ON p.PersonId=s.PersonId WHERE s.isDeleted=0 AND p.isDeleted=0 AND s.staffStatus='Active' AND s.staffRole<>'SystemAdmin' ORDER BY p.lastName,p.firstName");
                }

                if (kind == "ConsultationAppointments")
                {
                    Db.Demand(actor, UserRole.Doctor);
                    return Db.Table(c, null, @"SELECT ap.appointmentID AS Id,pn.firstName+' '+pn.lastName+' · '+CONVERT(VARCHAR(10),ap.appointmentDate,120)+' '+CONVERT(VARCHAR(5),ap.appointmentTime) AS Label
FROM dbo.Appointment ap JOIN dbo.Patient pt ON pt.patientID=ap.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId
WHERE ap.doctorStaffID=@Actor AND ap.isDeleted=0 AND pt.isDeleted=0 AND ap.appointmentStatus='InProgress'
AND NOT EXISTS(SELECT 1 FROM dbo.Consultation c WHERE c.appointmentID=ap.appointmentID AND c.isDeleted=0) ORDER BY ap.appointmentDate,ap.appointmentTime", "@Actor", int.Parse(actor.Id));
                }

                if (kind == "Consultations")
                {
                    Db.Demand(actor, UserRole.Doctor);
                    return Db.Table(c, null, @"SELECT c.consultationID AS Id,pn.firstName+' '+pn.lastName+' · '+CONVERT(VARCHAR(10),c.consultationDate,120) AS Label
FROM dbo.Consultation c JOIN dbo.Patient pt ON pt.patientID=c.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId
WHERE c.doctorStaffID=@Actor AND c.isDeleted=0 AND pt.isDeleted=0 AND c.consultationStatus='Completed' ORDER BY c.consultationDate DESC", "@Actor", int.Parse(actor.Id));
                }

                throw new ClinicProblem("Choose an available lookup.");
            }
        }

        internal static void ValidateAppointment(AppointmentInput input)
        {
            input.Reason = (input.Reason ?? "").Trim();
            if (input.Reason.Length < 3)
                throw new ClinicProblem("Enter a visit reason of at least 3 characters.");
            if (input.Reason.Length > 500)
                throw new ClinicProblem("Use up to 500 characters for the visit reason.");
        }

        public static int SaveAppointment(CurrentUser actor, AppointmentInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.Receptionist);
            ValidateAppointment(input);
            return Db.ScheduledWrite(actor, (c, tx) =>
            {
                if (original == null)
                {
                    var prior = Db.Scalar(c, tx, "SELECT appointmentID FROM dbo.Appointment WHERE websiteRequestId=@Request", "@Request", input.RequestId);
                    int id = Convert.ToInt32(Db.Scalar(c, tx, @"EXEC dbo.CreateAppointment @PatientId=@Patient,@DoctorStaffId=@Doctor,@AppointmentDate=@Date,
@AppointmentTime=@Time,@Reason=@Reason,@BookingChannel=N'Reception',@BookedByStaffId=@Actor,@WebsiteRequestId=@Request", "@Patient", input.PatientId, "@Doctor", input.DoctorId, "@Date", input.Date.Date, "@Time", input.Time, "@Reason", input.Reason, "@Actor", int.Parse(actor.Id), "@Request", input.RequestId));
                    if (prior == null)
                    {
                        AddAppointmentEvent(c, tx, actor, id, "Created", null, input.Date, input.Time);
                        NotificationOutbox.Queue(c, tx, id, input.PatientId, "Created", input.RequestId.ToString("N"), input.Date.Date, input.Time);
                    }

                    return id;
                }

                int appointment = Db.Id(original, "RecordId");
                var current = Record(c, tx, actor, Module.Appointments, appointment);
                Expect(current, original, "websiteRevision");
                if ((bool)current["Archived"])
                    throw new ClinicProblem("This appointment is archived.");
                if (Db.Id(current, "patientID") != input.PatientId)
                    throw new ClinicProblem("An appointment's patient cannot be replaced.");
                string status = Db.Text(current, "appointmentStatus");
                bool changed = Db.Id(current, "doctorStaffID") != input.DoctorId || ((DateTime)current["appointmentDate"]).Date != input.Date.Date || (TimeSpan)current["appointmentTime"] != input.Time;
                if (changed)
                {
                    if (status != "Booked")
                        throw new ClinicProblem("Only Booked appointments can be rescheduled.");
                    Db.Scalar(c, tx, @"EXEC dbo.RescheduleAppointment @AppointmentId=@Id,@ExpectedRevision=@Version,@DoctorStaffId=@Doctor,
@AppointmentDate=@Date,@AppointmentTime=@Time,@Reason=@Reason", "@Id", appointment, "@Version", original["websiteRevision"], "@Doctor", input.DoctorId, "@Date", input.Date.Date, "@Time", input.Time, "@Reason", input.Reason);
                    AddAppointmentEvent(c, tx, actor, appointment, "Rescheduled", current, input.Date, input.Time);
                    var fresh = Db.Scalar(c, tx, "SELECT websiteRevision FROM dbo.Appointment WHERE appointmentID=@Id", "@Id", appointment) as byte[];
                    NotificationOutbox.Queue(c, tx, appointment, input.PatientId, "Rescheduled", Convert.ToBase64String(fresh), input.Date, input.Time, (DateTime)current["appointmentDate"], (TimeSpan)current["appointmentTime"]);
                }
                else
                {
                    if (status != "Booked" && status != "CheckedIn")
                        throw new ClinicProblem("This appointment's details can no longer be edited.");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Appointment SET reason=@Reason WHERE appointmentID=@Id AND websiteRevision=@Version AND isDeleted=0", "@Reason", input.Reason, "@Id", appointment, "@Version", original["websiteRevision"]));
                    AddAppointmentEvent(c, tx, actor, appointment, "Updated", current, input.Date, input.Time);
                }

                return appointment;
            });
        }

        internal static void AddAppointmentEvent(SqlConnection c, SqlTransaction tx, CurrentUser actor, int appointment, string kind, DataRow previous, DateTime date, TimeSpan time)
        {
            Db.Execute(c, tx, @"INSERT dbo.AppointmentEvent(AppointmentId,EventType,ActorStaffId,ActorAccountId,ClientType,PreviousDate,PreviousTime,NewDate,NewTime)
VALUES(@Id,@Kind,@Staff,@Account,'Desktop',@PreviousDate,@PreviousTime,@Date,@Time)", "@Id", appointment, "@Kind", kind, "@Staff", int.Parse(actor.Id), "@Account", actor.AccountId, "@PreviousDate", previous == null ? null : previous["appointmentDate"], "@PreviousTime", previous == null ? null : previous["appointmentTime"], "@Date", date.Date, "@Time", time);
        }

        public static void ChangeAppointmentState(CurrentUser actor, DataRow original, string status)
        {
            if (status == "CheckedIn")
                Db.Demand(actor, UserRole.Receptionist, UserRole.Doctor);
            else if (status == "Cancelled")
                Db.Demand(actor, UserRole.Receptionist);
            else if (status == "InProgress")
                Db.Demand(actor, UserRole.Doctor);
            else
                throw new ClinicProblem("Use the visit workflow to change this appointment state.");
            Db.ScheduledWrite(actor, (c, tx) =>
            {
                int id = Db.Id(original, "RecordId");
                var current = Record(c, tx, actor, Module.Appointments, id);
                Expect(current, original, "websiteRevision");
                // Doctor appointment reads are always scoped by the server query.
                if (actor.Role == UserRole.Doctor && Db.Id(current, "doctorStaffID") != int.Parse(actor.Id))
                    throw new UnauthorizedAccessException();
                Db.Scalar(c, tx, "EXEC dbo.ChangeAppointmentStatus @AppointmentId=@Id,@ExpectedRevision=@Version,@NewStatus=@Status", "@Id", id, "@Version", original["websiteRevision"], "@Status", status);
                AddAppointmentEvent(c, tx, actor, id, status, current, (DateTime)current["appointmentDate"], (TimeSpan)current["appointmentTime"]);
                if (status == "Cancelled")
                {
                    var revision = Db.Scalar(c, tx, "SELECT websiteRevision FROM dbo.Appointment WHERE appointmentID=@Id", "@Id", id) as byte[];
                    NotificationOutbox.Queue(c, tx, id, Db.Id(current, "patientID"), "Cancelled", Convert.ToBase64String(revision), (DateTime)current["appointmentDate"], (TimeSpan)current["appointmentTime"]);
                }

                return true;
            });
        }
    }
}
