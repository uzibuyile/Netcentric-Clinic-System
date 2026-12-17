using System;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public static partial class ClinicStore
    {
        internal static void ValidateArchiveReason(string reason)
        {
            reason = (reason ?? "").Trim();
            if (reason.Length < 10 || reason.Length > 1000)
                throw new ClinicProblem("Give an archive reason of 10 to 1000 characters.");
        }

        public static int RequestPatientArchive(CurrentUser actor, DataRow patient, string reason)
        {
            Db.Demand(actor, UserRole.Receptionist);
            reason = (reason ?? "").Trim();
            ValidateArchiveReason(reason);
            return Db.Write(actor, (c, tx) =>
            {
                int id = Db.Id(patient, "RecordId");
                var current = Record(c, tx, actor, Module.Patients, id);
                Expect(current, patient, "patientStatus", "Archived");
                string status = Db.Text(current, "patientStatus");
                if ((bool)current["Archived"] || status != "Active" && status != "Inactive")
                    throw new ClinicProblem("This patient is already archived or awaiting a decision.");
                if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.PatientActionRequest WHERE patientID=@Id AND requestStatus='Pending' AND isDeleted=0", "@Id", id)) > 0)
                    throw new ClinicProblem("An archive request is already pending for this patient.");
                Db.Execute(c, tx, "UPDATE dbo.Patient SET patientStatus='PendingDeletion' WHERE patientID=@Id AND isDeleted=0", "@Id", id);
                int request = Convert.ToInt32(Db.Scalar(c, tx, @"INSERT dbo.PatientActionRequest(patientID,requestedByStaffID,actionType,requestReason,requestStatus,adminDecisionNote)
VALUES(@Patient,@Actor,'DeletePatient',@Reason,'Pending',@Marker); SELECT CONVERT(INT,SCOPE_IDENTITY())", "@Patient", id, "@Actor", int.Parse(actor.Id), "@Reason", reason, "@Marker", "PreviousStatus:" + status));
                AccountStore.Event(c, tx, actor.AccountId, "PatientArchiveRequested", "Succeeded");
                return request;
            });
        }

        internal static void ValidateDecisionNote(bool approve, string note)
        {
            note = (note ?? "").Trim();
            if (!approve && note.Length < 5)
                throw new ClinicProblem("Give a rejection reason of at least 5 characters.");
            if (note.Length > 900)
                throw new ClinicProblem("Use up to 900 characters for the decision note.");
        }

        public static void ReviewPatientRequest(CurrentUser actor, DataRow request, bool approve, string note)
        {
            Db.Demand(actor, UserRole.HospitalAdmin);
            note = (note ?? "").Trim();
            ValidateDecisionNote(approve, note);
            Db.ScheduledWrite(actor, (c, tx) =>
            {
                int id = Db.Id(request, "RecordId");
                var current = Record(c, tx, actor, Module.Requests, id);
                Expect(current, request, "requestStatus", "Archived", "adminDecisionNote");
                if ((bool)current["Archived"] || Db.Text(current, "requestStatus") != "Pending")
                    throw new ClinicProblem("This request has already been reviewed.");
                int patient = Db.Id(current, "patientID");
                string previous = Db.Text(current, "adminDecisionNote").StartsWith("PreviousStatus:Inactive", StringComparison.Ordinal) ? "Inactive" : "Active";
                if (approve)
                {
                    if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Appointment WHERE patientID=@Id AND appointmentStatus='InProgress' AND isDeleted=0", "@Id", patient)) > 0)
                        throw new ClinicProblem("Complete this patient's in-progress visit before archiving.");
                    var appointments = Db.Table(c, tx, "SELECT * FROM dbo.Appointment WHERE patientID=@Id AND isDeleted=0 AND appointmentStatus IN('Booked','CheckedIn')", "@Id", patient);
                    foreach (DataRow appointment in appointments.Rows)
                    {
                        int appointmentId = Db.Id(appointment, "appointmentID");
                        Db.Scalar(c, tx, "EXEC dbo.ChangeAppointmentStatus @AppointmentId=@Id,@ExpectedRevision=@Version,@NewStatus=N'Cancelled'", "@Id", appointmentId, "@Version", appointment["websiteRevision"]);
                        AddAppointmentEvent(c, tx, actor, appointmentId, "Cancelled", appointment, (DateTime)appointment["appointmentDate"], (TimeSpan)appointment["appointmentTime"]);
                        var version = Db.Scalar(c, tx, "SELECT websiteRevision FROM dbo.Appointment WHERE appointmentID=@Id", "@Id", appointmentId) as byte[];
                        NotificationOutbox.Queue(c, tx, appointmentId, patient, "Cancelled", Convert.ToBase64String(version), (DateTime)appointment["appointmentDate"], (TimeSpan)appointment["appointmentTime"]);
                    }

                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Patient SET patientStatus='Deleted',isDeleted=1 WHERE patientID=@Id AND isDeleted=0 AND patientStatus='PendingDeletion'", "@Id", patient));
                    Db.Execute(c, tx, "UPDATE dbo.PatientFile SET isDeleted=1 WHERE patientID=@Id", "@Id", patient);
                }
                else
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Patient SET patientStatus=@Previous WHERE patientID=@Id AND patientStatus='PendingDeletion' AND isDeleted=0", "@Previous", previous, "@Id", patient));
                Db.Changed(Db.Execute(c, tx, @"UPDATE dbo.PatientActionRequest SET requestStatus=@Status,reviewedByAdminStaffID=@Actor,adminDecisionNote=@Note
WHERE requestID=@Id AND requestStatus='Pending' AND isDeleted=0", "@Status", approve ? "Approved" : "Rejected", "@Actor", int.Parse(actor.Id), "@Note", "PreviousStatus:" + previous + (note.Length == 0 ? "" : " | " + note), "@Id", id));
                AccountStore.Event(c, tx, actor.AccountId, approve ? "PatientArchiveApproved" : "PatientArchiveRejected", "Succeeded");
                return true;
            });
        }

        public static void Archive(CurrentUser actor, Module module, DataRow original, bool restore)
        {
            if (module == Module.Staff)
                Db.Demand(actor, UserRole.SystemAdmin);
            else
                Db.Demand(actor, UserRole.HospitalAdmin);
            if (module != Module.Staff && module != Module.Patients && module != Module.Addresses && module != Module.Tasks && module != Module.Requests)
                throw new UnauthorizedAccessException();
            if (module == Module.Patients && !restore)
                throw new ClinicProblem("Review the receptionist's patient archive request.");
            Db.ScheduledWrite(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, module, Db.Id(original, "RecordId"));
                Expect(current, original, "Archived");
                if ((bool)current["Archived"] == !restore)
                    throw new ClinicProblem(restore ? "This record is not archived." : "This record is already archived.");
                int id = Db.Id(current, "RecordId");
                if (module == Module.Staff)
                {
                    if (!restore)
                        ValidateStaffChange(c, tx, actor, current, Db.Text(current, "staffRole"), "Inactive");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Staff SET isDeleted=@Archived,staffStatus=@Status WHERE staffID=@Id", "@Archived", !restore, "@Status", restore ? "Active" : "Inactive", "@Id", id));
                    if (restore)
                        SynchronizeSubtype(c, tx, id, Db.Text(current, "staffRole"));
                    else
                        Db.Execute(c, tx, "UPDATE dbo.Doctor SET isDeleted=1 WHERE staffID=@Id; UPDATE dbo.Receptionist SET isDeleted=1 WHERE staffID=@Id; UPDATE dbo.Administrator SET isDeleted=1 WHERE staffID=@Id", "@Id", id);
                }
                else if (module == Module.Patients)
                {
                    string marker = Convert.ToString(Db.Scalar(c, tx, "SELECT TOP(1) adminDecisionNote FROM dbo.PatientActionRequest WHERE patientID=@Id AND requestStatus='Approved' ORDER BY requestID DESC", "@Id", id));
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Patient SET isDeleted=0,patientStatus=@Status WHERE patientID=@Id AND isDeleted=1", "@Status", marker.StartsWith("PreviousStatus:Inactive", StringComparison.Ordinal) ? "Inactive" : "Active", "@Id", id));
                    Db.Execute(c, tx, "UPDATE dbo.PatientFile SET isDeleted=0 WHERE patientID=@Id", "@Id", id);
                }
                else if (module == Module.Addresses)
                {
                    if (!restore && Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Person WHERE addressID=@Id", "@Id", id)) > 0)
                        throw new ClinicProblem("This address is linked to a person and cannot be archived.");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Address SET isDeleted=@Archived WHERE addressID=@Id", "@Archived", !restore, "@Id", id));
                }
                else if (module == Module.Tasks)
                {
                    Expect(current, original, "taskStatus");
                    string status = Db.Text(current, "taskStatus");
                    if (!restore && (status == "Pending" || status == "InProgress"))
                        throw new ClinicProblem("Complete or cancel this task before archiving it.");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.StaffTask SET isDeleted=@Archived,taskStatus=@Status WHERE taskID=@Id", "@Archived", !restore, "@Status", restore && status == "Cancelled" ? "Pending" : status, "@Id", id));
                }
                else
                {
                    if (!restore && Db.Text(current, "requestStatus") == "Pending")
                        throw new ClinicProblem("Review this pending request before archiving it.");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.PatientActionRequest SET isDeleted=@Archived WHERE requestID=@Id", "@Archived", !restore, "@Id", id));
                }

                AccountStore.Event(c, tx, actor.AccountId, restore ? "RecordRestored" : "RecordArchived", "Succeeded");
                return true;
            });
        }
    }
}
