using System;
using System.Data;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed class ConsultationInput
    {
        public int AppointmentId;
        public string Description, Symptoms, Diagnosis, Notes;
    }

    public sealed class PrescriptionInput
    {
        public int ConsultationId;
        public string Medication, Dosage, Instructions;
        public DateTime Start;
        public DateTime? End;
    }

    public sealed class HistoryResult
    {
        public DataRow Patient;
        public DataTable Appointments, Consultations, Prescriptions;
        public string Summary;
    }

    public static partial class ClinicStore
    {
        internal static void ValidateConsultation(ConsultationInput input)
        {
            input.Description = (input.Description ?? "").Trim();
            input.Symptoms = (input.Symptoms ?? "").Trim();
            input.Diagnosis = (input.Diagnosis ?? "").Trim();
            if (input.Description.Length < 5 || input.Description.Length > 1000)
                throw new ClinicProblem("Describe the consultation using 5 to 1000 characters.");
            if (input.Symptoms.Length < 3)
                throw new ClinicProblem("Enter symptoms using at least 3 characters.");
            if (input.Diagnosis.Length < 3)
                throw new ClinicProblem("Enter a diagnosis using at least 3 characters.");
        }

        public static int SaveConsultation(CurrentUser actor, ConsultationInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.Doctor);
            ValidateConsultation(input);
            return Db.ScheduledWrite(actor, (c, tx) =>
            {
                int id;
                if (original != null)
                {
                    var current = Record(c, tx, actor, Module.Consultations, Db.Id(original, "RecordId"));
                    Expect(current, original, "consultationDescription", "symptoms", "diagnosis", "consultationNotes", "Archived");
                    if ((bool)current["Archived"])
                        throw new ClinicProblem("This consultation is archived.");
                    if (Db.Id(current, "appointmentID") != input.AppointmentId)
                        throw new ClinicProblem("The consultation appointment cannot be replaced.");
                    id = Db.Id(current, "RecordId");
                    Db.Changed(Db.Execute(c, tx, @"UPDATE dbo.Consultation SET consultationDescription=@Description,symptoms=@Symptoms,diagnosis=@Diagnosis,consultationNotes=@Notes
WHERE consultationID=@Id AND doctorStaffID=@Actor AND isDeleted=0", "@Description", input.Description, "@Symptoms", input.Symptoms, "@Diagnosis", input.Diagnosis, "@Notes", Clean(input.Notes), "@Id", id, "@Actor", int.Parse(actor.Id)));
                }
                else
                {
                    var appointment = Record(c, tx, actor, Module.Appointments, input.AppointmentId);
                    if ((bool)appointment["Archived"] || Db.Text(appointment, "appointmentStatus") != "InProgress")
                        throw new ClinicProblem("Start the assigned visit before recording its consultation.");
                    if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Consultation WHERE appointmentID=@Id AND isDeleted=0", "@Id", input.AppointmentId)) > 0)
                        throw new ClinicProblem("This appointment already has a consultation.");
                    id = Convert.ToInt32(Db.Scalar(c, tx, @"INSERT dbo.Consultation(appointmentID,patientID,doctorStaffID,consultationDate,consultationDescription,symptoms,diagnosis,consultationNotes,consultationStatus)
VALUES(@Appointment,@Patient,@Actor,@Date,@Description,@Symptoms,@Diagnosis,@Notes,'Completed'); SELECT CONVERT(INT,SCOPE_IDENTITY())", "@Appointment", input.AppointmentId, "@Patient", appointment["patientID"], "@Actor", int.Parse(actor.Id), "@Date", SchedulingPolicy.ClinicNow, "@Description", input.Description, "@Symptoms", input.Symptoms, "@Diagnosis", input.Diagnosis, "@Notes", Clean(input.Notes)));
                    Db.Scalar(c, tx, "EXEC dbo.ChangeAppointmentStatus @AppointmentId=@Id,@ExpectedRevision=@Revision,@NewStatus=N'Completed'", "@Id", input.AppointmentId, "@Revision", appointment["websiteRevision"]);
                    AddAppointmentEvent(c, tx, actor, input.AppointmentId, "Completed", appointment, (DateTime)appointment["appointmentDate"], (TimeSpan)appointment["appointmentTime"]);
                }

                AccountStore.Event(c, tx, actor.AccountId, original == null ? "ConsultationCreated" : "ConsultationUpdated", "Succeeded");
                return id;
            });
        }

        internal static void ValidatePrescription(PrescriptionInput input)
        {
            input.Medication = (input.Medication ?? "").Trim();
            if (input.Medication.Length < 2 || input.Medication.Length > 200)
                throw new ClinicProblem("Use 2 to 200 characters for the medication name.");
            input.Dosage = (input.Dosage ?? "").Trim();
            if (input.Dosage.Length == 1)
                throw new ClinicProblem("Use at least 2 characters for the dosage.");
            if ((input.Dosage ?? "").Length > 120)
                throw new ClinicProblem("Use up to 120 characters for the dosage.");
            if (input.End.HasValue && input.End.Value.Date < input.Start.Date)
                throw new ClinicProblem("The end date cannot be before the start date.");
        }

        public static int SavePrescription(CurrentUser actor, PrescriptionInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.Doctor);
            ValidatePrescription(input);
            return Db.Write(actor, (c, tx) =>
            {
                var consultation = Record(c, tx, actor, Module.Consultations, input.ConsultationId);
                if ((bool)consultation["Archived"] || Db.Text(consultation, "consultationStatus") != "Completed")
                    throw new ClinicProblem("Choose your completed consultation.");
                int id;
                if (original == null)
                {
                    id = Convert.ToInt32(Db.Scalar(c, tx, @"INSERT dbo.Prescription(consultationID,patientID,doctorStaffID,medicationName,dosage,instructions,startDate,endDate)
VALUES(@Consultation,@Patient,@Actor,@Medication,@Dosage,@Instructions,@Start,@End); SELECT CONVERT(INT,SCOPE_IDENTITY())", "@Consultation", input.ConsultationId, "@Patient", consultation["patientID"], "@Actor", int.Parse(actor.Id), "@Medication", input.Medication, "@Dosage", Clean(input.Dosage), "@Instructions", Clean(input.Instructions), "@Start", input.Start.Date, "@End", input.End.HasValue ? (object)input.End.Value.Date : null));
                }
                else
                {
                    var current = Record(c, tx, actor, Module.Prescriptions, Db.Id(original, "RecordId"));
                    Expect(current, original, "medicationName", "dosage", "instructions", "startDate", "endDate", "Archived");
                    if ((bool)current["Archived"] || Db.Id(current, "consultationID") != input.ConsultationId)
                        throw new ClinicProblem("The prescription's consultation cannot be replaced.");
                    id = Db.Id(current, "RecordId");
                    Db.Changed(Db.Execute(c, tx, @"UPDATE dbo.Prescription SET medicationName=@Medication,dosage=@Dosage,instructions=@Instructions,startDate=@Start,endDate=@End
WHERE prescriptionID=@Id AND doctorStaffID=@Actor AND isDeleted=0", "@Medication", input.Medication, "@Dosage", Clean(input.Dosage), "@Instructions", Clean(input.Instructions), "@Start", input.Start.Date, "@End", input.End.HasValue ? (object)input.End.Value.Date : null, "@Id", id, "@Actor", int.Parse(actor.Id)));
                }

                AccountStore.Event(c, tx, actor.AccountId, original == null ? "PrescriptionCreated" : "PrescriptionUpdated", "Succeeded");
                return id;
            });
        }

        public static HistoryResult History(CurrentUser actor, int patient)
        {
            Db.Demand(actor, UserRole.Doctor, UserRole.Receptionist);
            using (var c = Db.Open())
            using (var tx = c.BeginTransaction())
            {
                Db.Guard(c, tx, actor);
                var person = Record(c, tx, actor, Module.History, patient);
                if ((bool)person["Archived"])
                    throw new ClinicProblem("This patient record is archived.");
                var appointments = Db.Table(c, tx, @"SELECT a.appointmentDate AS [Date],a.appointmentTime AS [Time],p.firstName+' '+p.lastName AS Doctor,
a.appointmentStatus AS Status,a.reason AS Reason FROM dbo.Appointment a JOIN dbo.Staff s ON s.staffID=a.doctorStaffID JOIN dbo.Person p ON p.PersonId=s.PersonId
WHERE a.patientID=@Patient AND a.isDeleted=0 ORDER BY a.appointmentDate DESC,a.appointmentTime DESC", "@Patient", patient);
                DataTable consultations = new DataTable(), prescriptions = new DataTable();
                var summary = Db.Table(c, tx, @"SELECT COUNT(*) AS Bookings,
COALESCE(SUM(CASE WHEN appointmentStatus='Completed' THEN 1 ELSE 0 END),0) AS Completed,
COALESCE(SUM(CASE WHEN appointmentStatus IN('Booked','CheckedIn','InProgress') AND appointmentDate>=CONVERT(DATE,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'South Africa Standard Time') THEN 1 ELSE 0 END),0) AS Upcoming,
COALESCE(SUM(CASE WHEN appointmentStatus='Missed' THEN 1 ELSE 0 END),0) AS Missed,
COALESCE(SUM(CASE WHEN appointmentStatus='Cancelled' THEN 1 ELSE 0 END),0) AS Cancelled,
COUNT(DISTINCT CASE WHEN appointmentStatus='Completed' THEN doctorStaffID END) AS Doctors
FROM dbo.Appointment WHERE patientID=@Patient AND isDeleted=0", "@Patient", patient).Rows[0];
                if (actor.Role == UserRole.Doctor)
                {
                    consultations = Db.Table(c, tx, @"SELECT c.consultationDate AS [Date],p.firstName+' '+p.lastName AS Doctor,
c.consultationDescription AS Description,c.symptoms AS Symptoms,c.diagnosis AS Diagnosis,c.consultationNotes AS Notes
FROM dbo.Consultation c JOIN dbo.Staff s ON s.staffID=c.doctorStaffID JOIN dbo.Person p ON p.PersonId=s.PersonId
WHERE c.patientID=@Patient AND c.isDeleted=0 ORDER BY c.consultationDate DESC", "@Patient", patient);
                    prescriptions = Db.Table(c, tx, @"SELECT pr.startDate AS [Start date],pr.endDate AS [End date],p.firstName+' '+p.lastName AS Doctor,
pr.medicationName AS Medication,pr.dosage AS Dosage,pr.instructions AS Instructions FROM dbo.Prescription pr
JOIN dbo.Consultation c ON c.consultationID=pr.consultationID AND c.patientID=pr.patientID AND c.doctorStaffID=pr.doctorStaffID
JOIN dbo.Staff s ON s.staffID=pr.doctorStaffID JOIN dbo.Person p ON p.PersonId=s.PersonId
WHERE pr.patientID=@Patient AND pr.isDeleted=0 AND c.isDeleted=0 ORDER BY pr.startDate DESC", "@Patient", patient);
                }

                tx.Commit();
                return new HistoryResult
                {
                    Patient = person,
                    Appointments = appointments,
                    Consultations = consultations,
                    Prescriptions = prescriptions,
                    Summary = "Bookings: " + summary["Bookings"] + " · Completed: " + summary["Completed"] + " · Upcoming: " + summary["Upcoming"] + " · Missed: " + summary["Missed"] + " · Cancelled: " + summary["Cancelled"] + " · Doctors seen: " + summary["Doctors"] + (Convert.ToInt32(summary["Completed"]) >= 10 ? " · Frequent visitor (10+ completed visits)" : "")
                };
            }
        }
    }
}
