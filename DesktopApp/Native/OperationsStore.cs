using System;
using System.Data;
using System.Linq;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed class TaskInput
    {
        public int Assignee;
        public string Title, Description, Status;
        public DateTime? Due;
    }

    public sealed class AddressInput
    {
        public string Street, Suburb, City, Province, Postal;
        public bool ConfirmLinkedChange;
    }

    public static partial class ClinicStore
    {
        internal static void ValidateDoctor(string specialization, string availability)
        {
            if (!new[]
            {
                "Available",
                "Unavailable",
                "OnLeave"
            }.Contains(availability))
                throw new ClinicProblem("Choose an available doctor status.");
            if ((specialization ?? "").Length > 120)
                throw new ClinicProblem("Use up to 120 characters for specialisation.");
            if ((specialization ?? "").Trim().Length == 1)
                throw new ClinicProblem("Use at least 2 characters for specialisation.");
        }

        public static void SaveDoctor(CurrentUser actor, DataRow original, string specialization, string availability)
        {
            Db.Demand(actor, UserRole.Doctor, UserRole.HospitalAdmin);
            ValidateDoctor(specialization, availability);
            Db.ScheduledWrite(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.Doctors, Db.Id(original, "RecordId"));
                Expect(current, original, "specialization", "availabilityStatus", "Archived", "staffStatus");
                if ((bool)current["Archived"])
                    throw new ClinicProblem("This doctor is archived.");
                if (actor.Role == UserRole.Doctor)
                {
                    if (Db.Id(current, "RecordId") != int.Parse(actor.Id) || (Clean(specialization) ?? "") != Db.Text(current, "specialization"))
                        throw new UnauthorizedAccessException();
                }

                Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Doctor SET specialization=@Specialization,availabilityStatus=@Availability WHERE staffID=@Id AND isDeleted=0", "@Specialization", Clean(specialization), "@Availability", availability, "@Id", Db.Id(original, "RecordId")));
                AccountStore.Event(c, tx, actor.AccountId, "DoctorAvailabilityUpdated", "Succeeded");
                return true;
            });
        }

        internal static void ValidateReceptionist(string shift)
        {
            shift = (shift ?? "").Trim();
            if (shift.Length == 0 || shift.Length > 40)
                throw new ClinicProblem("Enter a shift name of up to 40 characters.");
        }

        public static void SaveReceptionist(CurrentUser actor, DataRow original, string shift)
        {
            Db.Demand(actor, UserRole.HospitalAdmin);
            shift = (shift ?? "").Trim();
            ValidateReceptionist(shift);
            Db.Write(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.Receptionists, Db.Id(original, "RecordId"));
                Expect(current, original, "shiftName", "Archived");
                if ((bool)current["Archived"])
                    throw new ClinicProblem("This receptionist is archived.");
                Db.Changed(Db.Execute(c, tx, "UPDATE dbo.Receptionist SET shiftName=@Shift WHERE staffID=@Id AND isDeleted=0", "@Shift", shift, "@Id", Db.Id(original, "RecordId")));
                return true;
            });
        }

        internal static void ValidateAdministrator(string type)
        {
            if (type != "SystemAdmin" && type != "HospitalAdmin")
                throw new ClinicProblem("Choose an administrator type.");
        }

        public static void SaveAdministrator(CurrentUser actor, DataRow original, string type)
        {
            Db.Demand(actor, UserRole.SystemAdmin);
            ValidateAdministrator(type);
            Db.ScheduledWrite(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.Administrators, Db.Id(original, "RecordId"));
                Expect(current, original, "adminType", "staffRole", "staffStatus", "Archived");
                if ((bool)current["Archived"])
                    throw new ClinicProblem("Restore this administrator before editing.");
                ValidateStaffChange(c, tx, actor, current, type, Db.Text(current, "staffStatus"));
                Db.Execute(c, tx, "UPDATE dbo.Staff SET staffRole=@Type WHERE staffID=@Id; UPDATE dbo.Administrator SET adminType=@Type WHERE staffID=@Id AND isDeleted=0", "@Type", type, "@Id", Db.Id(current, "RecordId"));
                return true;
            });
        }

        internal static void ValidateAddress(AddressInput input)
        {
            AccountProfileStore.ValidateAddress(input.Street, input.Suburb, input.City, input.Province, input.Postal);
            if (Clean(input.Street) == null)
                throw new ClinicProblem("Enter the street address.");
            if (input.Street.Trim().Length < 3)
                throw new ClinicProblem("Use at least 3 characters for the street address.");
            if (input.City.Trim().Length < 2 || input.Province.Trim().Length < 2)
                throw new ClinicProblem("Use at least 2 characters for the city and province.");
        }

        public static int SaveAddress(CurrentUser actor, AddressInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.HospitalAdmin, UserRole.Receptionist);
            ValidateAddress(input);
            return Db.Write(actor, (c, tx) =>
            {
                if (original == null)
                    return AccountProfileStore.InsertAddress(c, tx, input.Street, input.Suburb, input.City, input.Province, input.Postal).Value;
                int id = Db.Id(original, "RecordId");
                var current = Record(c, tx, actor, Module.Addresses, id);
                Expect(current, original, "streetAddress", "suburb", "city", "province", "postalCode", "Archived");
                if ((bool)current["Archived"])
                    throw new ClinicProblem("Restore this address before editing.");
                int linked = Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Person WHERE addressID=@Id", "@Id", id));
                if (linked > 0 && !input.ConfirmLinkedChange)
                    throw new ClinicProblem("Confirm that this change applies to everyone using this address.");
                Db.Changed(Db.Execute(c, tx, @"UPDATE dbo.Address SET streetAddress=@Street,suburb=@Suburb,city=@City,province=@Province,postalCode=@Postal WHERE addressID=@Id AND isDeleted=0", "@Street", input.Street.Trim(), "@Suburb", Clean(input.Suburb), "@City", input.City.Trim(), "@Province", input.Province.Trim(), "@Postal", Clean(input.Postal), "@Id", id));
                return id;
            });
        }

        internal static void ValidateTask(TaskInput input)
        {
            if (!new[]
            {
                "Pending",
                "InProgress",
                "Completed",
                "Cancelled"
            }.Contains(input.Status))
                throw new ClinicProblem("Choose an available task status.");
            input.Title = (input.Title ?? "").Trim();
            if (input.Title.Length < 3 || input.Title.Length > 200)
                throw new ClinicProblem("Use 3 to 200 characters for the task title.");
        }

        public static int SaveTask(CurrentUser actor, TaskInput input, DataRow original)
        {
            Db.Demand(actor, UserRole.HospitalAdmin, UserRole.Doctor, UserRole.Receptionist);
            ValidateTask(input);
            return Db.Write(actor, (c, tx) =>
            {
                bool manager = actor.Role == UserRole.HospitalAdmin;
                if (original == null)
                {
                    if (!manager)
                        throw new UnauthorizedAccessException();
                    if (input.Status != "Pending")
                        throw new ClinicProblem("A new task must start as Pending.");
                    if (input.Due.HasValue && input.Due.Value.Date < SchedulingPolicy.ClinicNow.Date)
                        throw new ClinicProblem("Choose today or a future task due date.");
                }
                else
                {
                    var current = Record(c, tx, actor, Module.Tasks, Db.Id(original, "RecordId"));
                    Expect(current, original, "assignedToStaffID", "taskTitle", "taskDescription", "taskStatus", "dueDate", "Archived");
                    if ((bool)current["Archived"])
                        throw new ClinicProblem("This task is archived.");
                    string before = Db.Text(current, "taskStatus");
                    bool transition = input.Status == before || before == "Pending" && input.Status == "InProgress" || before == "InProgress" && input.Status == "Completed" || manager && (before == "Pending" || before == "InProgress") && input.Status == "Cancelled";
                    if (!transition)
                        throw new ClinicProblem("Tasks move from Pending to In progress to Completed.");
                    bool detailChange = input.Assignee != Db.Id(current, "assignedToStaffID") || input.Title != Db.Text(current, "taskTitle") || (Clean(input.Description) ?? "") != Db.Text(current, "taskDescription") || !Equals(input.Due.HasValue ? (object)input.Due.Value.Date : DBNull.Value, current["dueDate"]);
                    if (detailChange && (!manager || before == "Completed" || before == "Cancelled"))
                        throw new ClinicProblem("Only a manager may change details of an open task.");
                    bool changedDue = !Equals(input.Due.HasValue ? (object)input.Due.Value.Date : DBNull.Value, current["dueDate"]);
                    if (changedDue && input.Due.HasValue && input.Due.Value.Date < SchedulingPolicy.ClinicNow.Date && (input.Status == "Pending" || input.Status == "InProgress"))
                        throw new ClinicProblem("Choose today or a future task due date.");
                }

                bool closingExisting = original != null && input.Assignee == Db.Id(original, "assignedToStaffID") && (input.Status == "Cancelled" || input.Status == "Completed");
                if (!closingExisting && Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM dbo.Staff s JOIN dbo.Person p ON p.PersonId=s.PersonId WHERE s.staffID=@Id AND s.isDeleted=0 AND p.isDeleted=0 AND s.staffStatus='Active' AND s.staffRole<>'SystemAdmin'", "@Id", input.Assignee)) != 1)
                    throw new ClinicProblem("Choose an active staff member for this task.");
                if (original == null)
                    return Convert.ToInt32(Db.Scalar(c, tx, @"INSERT dbo.StaffTask(assignedToStaffID,assignedByStaffID,taskTitle,taskDescription,taskStatus,dueDate)
VALUES(@To,@By,@Title,@Description,'Pending',@Due); SELECT CONVERT(INT,SCOPE_IDENTITY())", "@To", input.Assignee, "@By", int.Parse(actor.Id), "@Title", input.Title, "@Description", Clean(input.Description), "@Due", input.Due.HasValue ? (object)input.Due.Value.Date : null));
                Db.Changed(Db.Execute(c, tx, @"UPDATE dbo.StaffTask SET assignedToStaffID=@To,taskTitle=@Title,taskDescription=@Description,taskStatus=@Status,dueDate=@Due
WHERE taskID=@Id AND isDeleted=0", "@To", input.Assignee, "@Title", input.Title, "@Description", Clean(input.Description), "@Status", input.Status, "@Due", input.Due.HasValue ? (object)input.Due.Value.Date : null, "@Id", Db.Id(original, "RecordId")));
                return Db.Id(original, "RecordId");
            });
        }

        public static void SetAccountAccess(CurrentUser actor, DataRow staff, bool enabled)
        {
            Db.Demand(actor, UserRole.SystemAdmin);
            Db.Write(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.Staff, Db.Id(staff, "RecordId"));
                Expect(current, staff, "AccountStatus", "Archived");
                if (Db.Id(current, "RecordId") == int.Parse(actor.Id))
                    throw new ClinicProblem("Use My account to manage your own sign-in.");
                if (current["AccountId"] == DBNull.Value)
                    throw new ClinicProblem("Record an email address to enrol this account first.");
                var account = AccountStore.Read(c, tx, Convert.ToInt64(current["AccountId"]), true);
                string status = !enabled ? "Disabled" : account.Hash == null || account.Reset ? "PendingActivation" : "Active";
                Db.Execute(c, tx, "UPDATE dbo.Account SET AccountStatus=@Status,UpdatedAtUtc=SYSUTCDATETIME() WHERE AccountId=@Id", "@Status", status, "@Id", account.AccountId);
                AccountStore.Event(c, tx, actor.AccountId, enabled ? "AccountAccessEnabled" : "AccountAccessDisabled", "Succeeded");
                return true;
            });
        }

        public static void UnlockAccount(CurrentUser actor, DataRow staff)
        {
            Db.Demand(actor, UserRole.SystemAdmin);
            Db.Write(actor, (c, tx) =>
            {
                var current = Record(c, tx, actor, Module.Staff, Db.Id(staff, "RecordId"));
                if (current["AccountId"] == DBNull.Value)
                    throw new ClinicProblem("This person has not enrolled a sign-in account.");
                // A past/current cutoff also resets the common failure-event window.
                Db.Execute(c, tx, "UPDATE dbo.Account SET FailedLoginCount=0,LockedUntilUtc=SYSUTCDATETIME(),UpdatedAtUtc=SYSUTCDATETIME() WHERE AccountId=@Id", "@Id", current["AccountId"]);
                AccountStore.Event(c, tx, actor.AccountId, "AccountUnlocked", "Succeeded");
                return true;
            });
        }
    }
}
