using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed class PersonInput
    {
        public string FirstName, LastName, Identity, BirthDate, Phone, Email, Race;
        public string Street, Suburb, City, Province, Postal;
        public string StaffRole, StaffStatus;
        public long? ExistingPersonId;
        public byte[] ExistingRevision;
    }

    public static partial class ClinicStore
    {
        public static DataRow FindPerson(CurrentUser actor, string identity)
        {
            Db.Demand(actor, UserRole.SystemAdmin, UserRole.Receptionist);
            if (!SouthAfricanIdentityValidator.IsValid(identity))
                throw new ClinicProblem("Enter a valid South African ID.");
            using (var c = Db.Open())
            {
                Db.Guard(c, null, actor);
                var rows = Db.Table(c, null, "SELECT " + Modules.PersonColumns + @",
(SELECT staffID FROM dbo.Staff WHERE PersonId=pn.PersonId) AS ExistingStaffId,
(SELECT patientID FROM dbo.Patient WHERE PersonId=pn.PersonId) AS ExistingPatientId
FROM dbo.Person pn " + Modules.PersonJoins + " WHERE pn.idNumber=@Identity AND pn.isDeleted=0", "@Identity", identity);
                return rows.Rows.Count == 0 ? null : rows.Rows[0];
            }
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        internal static string Name(string value, string field)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0)
                throw new ClinicProblem("Enter the " + field + ".");
            if (value.Length > 100 || !Regex.IsMatch(value, @"\A[\p{L}\p{M} '’\-]+\z") || !Regex.IsMatch(value, @"\p{L}"))
                throw new ClinicProblem("Use letters in the " + field + ".");
            return value;
        }

        internal static void ValidatePerson(PersonInput input, bool staff)
        {
            input.FirstName = Name(input.FirstName, "first name");
            input.LastName = Name(input.LastName, "surname");
            input.Identity = (input.Identity ?? "").Trim();
            if (!SouthAfricanIdentityValidator.IsValid(input.Identity))
                throw new ClinicProblem("Enter a valid South African ID.");
            SouthAfricanIdentityValidator.ConfirmDateOfBirth(input.Identity, input.BirthDate);
            string channel;
            if (Clean(input.Phone) != null)
            {
                input.Phone = AccountStore.Normalize(input.Phone, out channel);
                if (input.Phone == null || channel != "Phone")
                    throw new ClinicProblem("Enter a valid cellphone number.");
            }
            else
                input.Phone = null;
            if (Clean(input.Email) != null)
            {
                input.Email = AccountStore.Normalize(input.Email, out channel);
                if (input.Email == null || channel != "Email")
                    throw new ClinicProblem("Enter a valid email address.");
            }
            else
                input.Email = null;
            if (staff && input.Email == null)
                throw new ClinicProblem("An email address is required for staff account activation.");
            if (!staff && input.Email == null && input.Phone == null)
                throw new ClinicProblem("Enter a cellphone number or email address.");
            if (!new[]
            {
                "",
                "Black",
                "Coloured",
                "Indian or Asian",
                "White",
                "Other"
            }.Contains(input.Race ?? ""))
                throw new ClinicProblem("Choose an available race option.");
            AccountProfileStore.ValidateAddress(input.Street, input.Suburb, input.City, input.Province, input.Postal);
        }

        private static long SavePerson(SqlConnection c, SqlTransaction tx, PersonInput input, DataRow original)
        {
            long? person = original == null ? input.ExistingPersonId : (long? )Convert.ToInt64(original["PersonId"]);
            var found = Db.Scalar(c, tx, "SELECT PersonId FROM dbo.Person WITH(UPDLOCK,HOLDLOCK) WHERE idNumber=@Identity", "@Identity", input.Identity);
            if (found != null && found != DBNull.Value && (!person.HasValue || person.Value != Convert.ToInt64(found)))
                throw new ClinicProblem("This ID already has a record. Select the existing person to add a profile.");
            int? address = null;
            if (person.HasValue)
            {
                var rows = Db.Table(c, tx, "SELECT " + Modules.PersonColumns + " FROM dbo.Person pn " + Modules.PersonJoins + " WHERE pn.PersonId=@Person AND pn.isDeleted=0", "@Person", person.Value);
                if (rows.Rows.Count != 1)
                    throw new ClinicProblem("The selected person is unavailable.");
                var current = rows.Rows[0];
                var expected = original == null ? input.ExistingRevision : original["PersonRevision"] as byte[];
                if (expected == null || !((byte[])current["PersonRevision"]).SequenceEqual(expected))
                    throw new ClinicProblem("This person's details changed. Reopen the record.");
                if (!string.IsNullOrEmpty(Db.Text(current, "idNumber")) && Db.Text(current, "idNumber") != input.Identity)
                    throw new ClinicProblem("The recorded ID number cannot be changed here.");
                bool sameAddress = Clean(input.Street) == Clean(Db.Text(current, "streetAddress")) && Clean(input.Suburb) == Clean(Db.Text(current, "suburb")) && Clean(input.City) == Clean(Db.Text(current, "city")) && Clean(input.Province) == Clean(Db.Text(current, "province")) && Clean(input.Postal) == Clean(Db.Text(current, "postalCode"));
                address = sameAddress ? current["addressID"] as int? : AccountProfileStore.InsertAddress(c, tx, input.Street, input.Suburb, input.City, input.Province, input.Postal);
                Db.Changed(Db.Execute(c, tx, @"UPDATE dbo.Person SET firstName=@First,lastName=@Last,idNumber=@Identity,gender=@Gender,dateOfBirth=@Birth,addressID=@Address
WHERE PersonId=@Person AND RowVersion=@Expected AND isDeleted=0", "@First", input.FirstName, "@Last", input.LastName, "@Identity", input.Identity, "@Gender", SouthAfricanIdentityValidator.GetGender(input.Identity), "@Birth", SouthAfricanIdentityValidator.ConfirmDateOfBirth(input.Identity, input.BirthDate), "@Address", address, "@Person", person.Value, "@Expected", expected));
            }
            else
            {
                address = AccountProfileStore.InsertAddress(c, tx, input.Street, input.Suburb, input.City, input.Province, input.Postal);
                person = Convert.ToInt64(Db.Scalar(c, tx, @"DECLARE @new TABLE(Id BIGINT);
INSERT dbo.Person(firstName,lastName,idNumber,gender,dateOfBirth,addressID) OUTPUT inserted.PersonId INTO @new
VALUES(@First,@Last,@Identity,@Gender,@Birth,@Address); SELECT Id FROM @new", "@First", input.FirstName, "@Last", input.LastName, "@Identity", input.Identity, "@Gender", SouthAfricanIdentityValidator.GetGender(input.Identity), "@Birth", SouthAfricanIdentityValidator.ConfirmDateOfBirth(input.Identity, input.BirthDate), "@Address", address));
            }

            SaveContact(c, tx, person.Value, "Phone", input.Phone);
            SaveContact(c, tx, person.Value, "Email", input.Email);
            if (input.Email != null && Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Account WHERE PersonId=@Person", "@Person", person.Value)) == 0)
            {
                using (var manager = new AccountUserManager(new IdentityAccountStore(c, tx)))
                {
                    var account = new SecurityUser
                    {
                        PersonId = person.Value,
                        UserName = "new:" + Guid.NewGuid().ToString("N"),
                        AccountStatus = "PendingActivation",
                        RequiresPasswordReset = true
                    };
                    var result = manager.CreateAsync(account).GetAwaiter().GetResult();
                    if (!result.Succeeded)
                        throw new ClinicProblem("The account could not be enrolled. Check the recorded email.");
                }
            }

            return person.Value;
        }

        private static void SaveContact(SqlConnection c, SqlTransaction tx, long person, string kind, string value)
        {
            var rows = Db.Table(c, tx, @"SELECT pc.*,a.AccountStatus FROM dbo.PersonContact pc LEFT JOIN dbo.Account a ON a.PersonId=pc.PersonId
WHERE pc.PersonId=@Person AND pc.IdentifierType=@Kind", "@Person", person, "@Kind", kind);
            value = Clean(value);
            if (rows.Rows.Count != 0)
            {
                var existing = rows.Rows[0];
                if (Db.Text(existing, "NormalizedValue") == (value ?? ""))
                    return;
                if (kind == "Email" && Db.Text(existing, "AccountStatus") == "Active")
                    throw new ClinicProblem("Use My account to verify a change to this person's email.");
                if (value == null)
                {
                    // Keep reserved contacts and their history; do not silently delete identity data.
                    throw new ClinicProblem("A recorded contact cannot be cleared here. Replace it with a valid value.");
                }

                Db.Execute(c, tx, "UPDATE dbo.PersonContact SET NormalizedValue=@Value,VerifiedAtUtc=NULL,CanSignIn=0 WHERE ContactId=@Id", "@Value", value, "@Id", existing["ContactId"]);
            }
            else if (value != null)
                Db.Execute(c, tx, "INSERT dbo.PersonContact(PersonId,IdentifierType,NormalizedValue) VALUES(@Person,@Kind,@Value)", "@Person", person, "@Kind", kind, "@Value", value);
        }

        public static int SavePatient(CurrentUser actor, PersonInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.Receptionist);
            ValidatePerson(input, false);
            return Db.Write(actor, (c, tx) =>
            {
                if (original != null)
                {
                    var current = Record(c, tx, actor, Module.Patients, Db.Id(original, "RecordId"));
                    Expect(current, original, "PersonRevision", "race", "patientStatus", "Archived");
                    if ((bool)current["Archived"] || Db.Text(current, "patientStatus") == "PendingDeletion")
                        throw new ClinicProblem("This patient is awaiting a decision or is archived.");
                }

                long person = SavePerson(c, tx, input, original);
                int patient;
                if (original == null)
                {
                    if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Patient WHERE PersonId=@Person", "@Person", person)) > 0)
                        throw new ClinicProblem("This person already has a patient record. Open or restore that record.");
                    patient = Convert.ToInt32(Db.Scalar(c, tx, @"DECLARE @new TABLE(Id INT);
INSERT dbo.Patient(PersonId,race,createdByStaffID,patientStatus) OUTPUT inserted.patientID INTO @new VALUES(@Person,@Race,@Actor,'Active'); SELECT Id FROM @new", "@Person", person, "@Race", Clean(input.Race), "@Actor", int.Parse(actor.Id)));
                    OpenFile(c, tx, actor, patient, null);
                }
                else
                {
                    patient = Db.Id(original, "RecordId");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Patient SET race=@Race WHERE patientID=@Id AND isDeleted=0", "@Race", Clean(input.Race), "@Id", patient));
                }

                AccountStore.Event(c, tx, actor.AccountId, original == null ? "PatientRegistered" : "PatientUpdated", "Succeeded");
                return patient;
            });
        }

        public static int SaveStaff(CurrentUser actor, PersonInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.SystemAdmin);
            ValidatePerson(input, true);
            if (!new[]
            {
                "Doctor",
                "Receptionist",
                "HospitalAdmin",
                "SystemAdmin"
            }.Contains(input.StaffRole))
                throw new ClinicProblem("Choose one of the four staff roles.");
            if (!new[]
            {
                "Active",
                "Inactive",
                "Suspended"
            }.Contains(input.StaffStatus))
                throw new ClinicProblem("Choose an available staff status.");
            return Db.ScheduledWrite(actor, (c, tx) =>
            {
                if (original != null)
                {
                    var current = Record(c, tx, actor, Module.Staff, Db.Id(original, "RecordId"));
                    Expect(current, original, "PersonRevision", "staffRole", "staffStatus", "Archived");
                    if ((bool)current["Archived"])
                        throw new ClinicProblem("Restore this staff profile before editing it.");
                    ValidateStaffChange(c, tx, actor, current, input.StaffRole, input.StaffStatus);
                }

                long person = SavePerson(c, tx, input, original);
                int staff;
                if (original == null)
                {
                    if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Staff WHERE PersonId=@Person", "@Person", person)) > 0)
                        throw new ClinicProblem("This person already has a staff profile. Open or restore that profile.");
                    staff = Convert.ToInt32(Db.Scalar(c, tx, @"DECLARE @new TABLE(Id INT); INSERT dbo.Staff(PersonId,staffRole,staffStatus)
OUTPUT inserted.staffID INTO @new VALUES(@Person,@Role,@Status); SELECT Id FROM @new", "@Person", person, "@Role", input.StaffRole, "@Status", input.StaffStatus));
                    Db.Execute(c, tx, "UPDATE dbo.Staff SET staffNumber=@Number WHERE staffID=@Id", "@Number", Prefix(input.StaffRole) + staff.ToString("D5"), "@Id", staff);
                }
                else
                {
                    staff = Db.Id(original, "RecordId");
                    Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Staff SET staffRole=@Role,staffStatus=@Status WHERE staffID=@Id AND isDeleted=0", "@Role", input.StaffRole, "@Status", input.StaffStatus, "@Id", staff));
                }

                SynchronizeSubtype(c, tx, staff, input.StaffRole);
                AccountStore.Event(c, tx, actor.AccountId, original == null ? "StaffCreated" : "StaffUpdated", "Succeeded");
                return staff;
            });
        }

        private static string Prefix(string role)
        {
            return role == "Doctor" ? "DOC" : role == "Receptionist" ? "REC" : role == "SystemAdmin" ? "SYS" : "ADM";
        }

        private static void SynchronizeSubtype(SqlConnection c, SqlTransaction tx, int staff, string role)
        {
            Db.Execute(c, tx, "UPDATE dbo.Doctor SET isDeleted=1 WHERE staffID=@Id; UPDATE dbo.Receptionist SET isDeleted=1 WHERE staffID=@Id; UPDATE dbo.Administrator SET isDeleted=1 WHERE staffID=@Id;", "@Id", staff);
            if (role == "Doctor")
                Db.Execute(c, tx, @"UPDATE dbo.Doctor SET isDeleted=0 WHERE staffID=@Id;
IF @@ROWCOUNT=0 INSERT dbo.Doctor(staffID) VALUES(@Id);", "@Id", staff);
            else if (role == "Receptionist")
                Db.Execute(c, tx, @"UPDATE dbo.Receptionist SET isDeleted=0 WHERE staffID=@Id;
IF @@ROWCOUNT=0 INSERT dbo.Receptionist(staffID,shiftName) VALUES(@Id,'FullDay');", "@Id", staff);
            else
                Db.Execute(c, tx, @"UPDATE dbo.Administrator SET isDeleted=0,adminType=@Role WHERE staffID=@Id;
IF @@ROWCOUNT=0 INSERT dbo.Administrator(staffID,adminType) VALUES(@Id,@Role);", "@Id", staff, "@Role", role);
        }

        private static void ValidateStaffChange(SqlConnection c, SqlTransaction tx, CurrentUser actor, DataRow current, string role, string status)
        {
            int staff = Db.Id(current, "RecordId");
            bool changingRole = Db.Text(current, "staffRole") != role;
            bool removing = status != "Active" || changingRole;
            if (staff == int.Parse(actor.Id) && (changingRole || status != "Active"))
                throw new ClinicProblem("You cannot change your own role or deactivate your own staff profile.");
            if (removing && Db.Text(current, "staffRole") == "SystemAdmin")
            {
                var count = Db.Scalar(c, tx, @"SELECT COUNT(*) FROM dbo.Staff s JOIN dbo.Person p ON p.PersonId=s.PersonId JOIN dbo.Account a ON a.PersonId=s.PersonId
WHERE s.staffID<>@Id AND s.staffRole='SystemAdmin' AND s.staffStatus='Active' AND s.isDeleted=0 AND p.isDeleted=0
AND a.AccountStatus='Active' AND a.RequiresPasswordReset=0 AND a.PasswordHash IS NOT NULL
AND EXISTS(SELECT 1 FROM dbo.PersonContact pc WHERE pc.PersonId=p.PersonId AND pc.IdentifierType='Email' AND pc.VerifiedAtUtc IS NOT NULL AND pc.CanSignIn=1)", "@Id", staff);
                if (Convert.ToInt32(count) == 0)
                    throw new ClinicProblem("Keep another active System Administrator with sign-in access.");
            }

            if (removing && Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.StaffTask WHERE assignedToStaffID=@Id AND isDeleted=0 AND taskStatus IN('Pending','InProgress')", "@Id", staff)) > 0)
                throw new ClinicProblem("Reassign or complete this staff member's open tasks first.");
            if (Db.Text(current, "staffRole") == "Doctor" && removing)
            {
                if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Appointment WHERE doctorStaffID=@Id AND isDeleted=0 AND appointmentStatus IN('Booked','CheckedIn','InProgress')", "@Id", staff)) > 0)
                    throw new ClinicProblem("Resolve this doctor's open appointments first.");
                if (changingRole && Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Appointment WHERE doctorStaffID=@Id", "@Id", staff)) > 0)
                    throw new ClinicProblem("A doctor with appointment history cannot change to another staff role.");
            }
        }

        private static int OpenFile(SqlConnection c, SqlTransaction tx, CurrentUser actor, int patient, string notes)
        {
            if (Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.PatientFile WITH(UPDLOCK,HOLDLOCK) WHERE patientID=@Patient", "@Patient", patient)) > 0)
                throw new ClinicProblem("This patient already has a file. Open or restore the existing file.");
            return Convert.ToInt32(Db.Scalar(c, tx, @"INSERT dbo.PatientFile(patientID,fileNumber,fileNotes,createdByStaffID)
VALUES(@Patient,@Number,@Notes,@Actor); SELECT CONVERT(INT,SCOPE_IDENTITY())", "@Patient", patient, "@Number", "PF-" + patient.ToString("D6"), "@Notes", Clean(notes), "@Actor", int.Parse(actor.Id)));
        }

        public static int OpenPatientFile(CurrentUser actor, DataRow patient, string notes)
        {
            Db.Demand(actor, UserRole.Receptionist);
            return Db.Write(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.Patients, Db.Id(patient, "RecordId"));
                if ((bool)current["Archived"] || Db.Text(current, "patientStatus") != "Active")
                    throw new ClinicProblem("Choose an active patient before opening a file.");
                int file = OpenFile(c, tx, actor, Db.Id(patient, "RecordId"), notes);
                AccountStore.Event(c, tx, actor.AccountId, "PatientFileOpened", "Succeeded");
                return file;
            });
        }

        public static void SaveFileNotes(CurrentUser actor, DataRow file, string notes)
        {
            Db.Demand(actor, UserRole.Receptionist);
            Db.Write(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.PatientFiles, Db.Id(file, "RecordId"));
                Expect(current, file, "fileNotes", "Archived");
                if ((bool)current["Archived"])
                    throw new ClinicProblem("This patient file is archived.");
                Db.Changed(Db.Execute(c, tx, "UPDATE dbo.PatientFile SET fileNotes=@Notes WHERE patientFileID=@Id AND isDeleted=0", "@Notes", Clean(notes), "@Id", Db.Id(file, "RecordId")));
                return true;
            });
        }
    }
}
