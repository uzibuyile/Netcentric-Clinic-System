using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Net.Mail;
using clinic_management_web.Data;

namespace clinic_management_web.Accounts
{
    public sealed class AccountRecord
    {
        public long AccountId, PersonId;
        public string Status, Hash, Scheme, Name, Email;
        public Guid Stamp;
        public bool Reset;
        public DateTime? LockedUntil;
    }

    public sealed class AccountProblem : ArgumentException
    {
        public AccountProblem(string message) : base(message)
        {
        }
    }

    public static class AccountStore
    {
        public static SqlConnection Open()
        {
            var c = new SqlConnection(DatabaseHelper.ConnectionString);
            c.Open();
            return c;
        }

        public static SqlCommand Command(SqlConnection c, SqlTransaction tx, string sql, params object[] values)
        {
            var cmd = new SqlCommand(sql, c, tx);
            for (int i = 0; i < values.Length; i += 2)
                cmd.Parameters.AddWithValue((string)values[i], values[i + 1] ?? DBNull.Value);
            return cmd;
        }

        public static string Normalize(string value, out string channel)
        {
            value = (value ?? "").Trim();
            if (value.Contains("@"))
            {
                channel = "Email";
                try
                {
                    var address = new MailAddress(value);
                    if (value.Length > 254 || address.Address != value || !value.Contains(".") || value.Contains(" "))
                        return null;
                    return value.ToLowerInvariant();
                }
                catch (FormatException)
                {
                    return null;
                }
            }

            channel = "Phone";
            return PhoneNumberNormalizer.IsSouthAfricanMobile(value) ? PhoneNumberNormalizer.ToSouthAfricanE164(value) : null;
        }

        public static AccountRecord Read(SqlConnection c, SqlTransaction tx, long id, bool locked = false)
        {
            using (var cmd = Command(c, tx, @"SELECT a.*,p.firstName+' '+p.lastName AS DisplayName,
                (SELECT NormalizedValue FROM dbo.PersonContact WHERE PersonId=a.PersonId AND IdentifierType='Email') AS Email
                FROM dbo.Account a " + (locked ? "WITH(UPDLOCK,HOLDLOCK) " : "") + @"JOIN dbo.Person p ON p.PersonId=a.PersonId
                WHERE a.AccountId=@Id AND p.isDeleted=0", "@Id", id))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read())
                    return null;
                return new AccountRecord
                {
                    AccountId = id,
                    PersonId = (long)r["PersonId"],
                    Status = (string)r["AccountStatus"],
                    Hash = r["PasswordHash"] as string,
                    Scheme = r["PasswordScheme"] as string,
                    Stamp = (Guid)r["SecurityStamp"],
                    Reset = (bool)r["RequiresPasswordReset"],
                    Name = (string)r["DisplayName"],
                    Email = r["Email"] as string,
                    LockedUntil = r["LockedUntilUtc"] == DBNull.Value ? (DateTime? )null : (DateTime)r["LockedUntilUtc"]
                };
            }
        }

        public static AccountRecord Get(long id)
        {
            using (var c = Open())
                return Read(c, null, id);
        }

        public static List<CurrentUser> Workspaces(AccountRecord account)
        {
            var result = new List<CurrentUser>();
            if (account == null)
                return result;
            using (var c = Open())
            using (var cmd = Command(c, null, @"SELECT RoleCode,PatientId,StaffId,SecurityStamp FROM dbo.ClientEligibility
                WHERE AccountId=@Id AND WebsiteEligible=1 ORDER BY CASE WHEN RoleCode='Patient' THEN 1 ELSE 0 END", "@Id", account.AccountId))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    UserRole role;
                    if (!Enum.TryParse((string)r["RoleCode"], out role))
                        continue;
                    result.Add(new CurrentUser { AccountId = account.AccountId, PersonId = account.PersonId, Id = Convert.ToString(r[role == UserRole.Patient ? "PatientId" : "StaffId"], CultureInfo.InvariantCulture), Role = role, Email = account.Email, DisplayName = account.Name, SecurityStamp = ((Guid)r["SecurityStamp"]).ToString("D") });
                }

            return result;
        }

        public static bool IsEligible(CurrentUser user)
        {
            if (user == null || user.AccountId <= 0)
                return false;
            Guid stamp;
            int profile;
            if (!Guid.TryParse(user.SecurityStamp, out stamp) || !int.TryParse(user.Id, out profile))
                return false;
            using (var c = Open())
            using (var cmd = Command(c, null, @"SELECT COUNT(*) FROM dbo.ClientEligibility WHERE AccountId=@Id AND PersonId=@Person
                AND RoleCode=@Role AND COALESCE(PatientId,StaffId)=@Profile AND SecurityStamp=@Stamp AND WebsiteEligible=1", "@Id", user.AccountId, "@Person", user.PersonId, "@Role", user.Role.ToString(), "@Profile", profile, "@Stamp", stamp))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        public static CurrentUser Login(string identifier, string password)
        {
            try
            {
                return LoginChecked(identifier, password);
            }
            catch (AccountProblem)
            {
                return null;
            }
        }

        public static CurrentUser LoginChecked(string identifier, string password)
        {
            return LoginAttempt(identifier, password, false);
        }

        internal static long VerifyPasswordForContact(string identifier, string password)
        {
            return LoginAttempt(identifier, password, true).AccountId;
        }

        private static CurrentUser LoginAttempt(string identifier, string password, bool verificationOnly)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                throw new AccountProblem("Enter your email address.");
            string channel;
            var value = Normalize(identifier, out channel);
            if (value == null || channel != "Email")
                throw new AccountProblem("Enter your registered email address.");
            if (string.IsNullOrEmpty(password))
                throw new AccountProblem("Enter your password.");
            if (password.Length > 128)
                throw new AccountProblem("Password exceeds 128 characters.");
            AccountRecord account = null;
            bool verified = false, enabled = false;
            bool contactFound = false;
            using (var c = Open())
            {
                object id;
                using (var cmd = Command(c, null, @"SELECT a.AccountId,pc.VerifiedAtUtc,pc.CanSignIn FROM dbo.PersonContact pc
                    JOIN dbo.Person p ON p.PersonId=pc.PersonId AND p.isDeleted=0 LEFT JOIN dbo.Account a ON a.PersonId=pc.PersonId
                    WHERE pc.IdentifierType=@Type AND pc.NormalizedValue=@Value", "@Type", channel, "@Value", value))
                using (var r = cmd.ExecuteReader())
                {
                    contactFound = r.Read();
                    id = contactFound ? r["AccountId"] : null;
                    if (contactFound)
                    {
                        verified = r["VerifiedAtUtc"] != DBNull.Value;
                        enabled = (bool)r["CanSignIn"];
                    }
                }

                if (id != null && id != DBNull.Value)
                    account = Read(c, null, (long)id);
            }

            bool passwordValid = account == null ? SharedPassword.Verify(password, "600000.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=", SharedPassword.Scheme) : AccountUserManager.CheckPassword(account, password);
            if (!contactFound)
                throw new AccountProblem("Contact is not registered.");
            if (account == null)
                throw new AccountProblem("Activate your clinic account.");
            using (var c = Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var fresh = Read(c, tx, account.AccountId, true);
                if (fresh == null || fresh.Stamp != account.Stamp)
                    throw new AccountProblem("Account changed; sign in again.");
                if (fresh.Status == "Disabled")
                    throw new AccountProblem("Your account is disabled.");
                if (fresh.Status == "PendingActivation")
                    throw new AccountProblem("Activate your clinic account.");
                if (fresh.Reset)
                    throw new AccountProblem("Reset your password.");
                if (fresh.LockedUntil.HasValue && fresh.LockedUntil.Value > DateTime.UtcNow)
                    throw new AccountProblem(LockedMessage(fresh.LockedUntil.Value));
                if (!verified && !verificationOnly)
                    throw new AccountProblem(channel == "Phone" ? "Verify your cellphone first." : "Verify your email first.");
                if (!enabled && (!verificationOnly || verified))
                    throw new AccountProblem("Contact sign-in is disabled.");
                using (var cmd = Command(c, tx, @"SELECT COUNT(*) FROM dbo.PersonContact WHERE PersonId=@Person AND IdentifierType=@Type
                    AND NormalizedValue=@Value AND ((VerifiedAtUtc IS NOT NULL AND CanSignIn=1) OR (@VerifyOnly=1 AND VerifiedAtUtc IS NULL))", "@Person", fresh.PersonId, "@Type", channel, "@Value", value, "@VerifyOnly", verificationOnly))
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new AccountProblem("Contact changed; sign in again.");
                if (fresh.Hash == null)
                    throw new AccountProblem("Set your password.");
                if (fresh.Scheme != SharedPassword.Scheme)
                    throw new AccountProblem("Password format is unsupported.");
                if (!passwordValid)
                {
                    Failure(c, tx, fresh.AccountId);
                    Event(c, tx, fresh.AccountId, "PasswordLogin", "Rejected");
                    object until;
                    using (var cmd = Command(c, tx, "SELECT LockedUntilUtc FROM dbo.Account WHERE AccountId=@Id", "@Id", fresh.AccountId))
                        until = cmd.ExecuteScalar();
                    tx.Commit();
                    throw new AccountProblem(until != null && until != DBNull.Value ? LockedMessage((DateTime)until) : "Incorrect password.");
                }

                using (var cmd = Command(c, tx, @"UPDATE dbo.Account SET FailedLoginCount=0,LockedUntilUtc=NULL,LastSignInAtUtc=CASE WHEN @VerifyOnly=0 THEN SYSUTCDATETIME() ELSE LastSignInAtUtc END,UpdatedAtUtc=SYSUTCDATETIME() WHERE AccountId=@Id", "@Id", fresh.AccountId, "@VerifyOnly", verificationOnly))
                    cmd.ExecuteNonQuery();
                Event(c, tx, fresh.AccountId, verificationOnly ? "ContactPasswordVerified" : "PasswordLogin", "Succeeded");
                tx.Commit();
            }

            var workspaces = Workspaces(Get(account.AccountId));
            if (workspaces.Count == 0)
                throw new AccountProblem("No active workspace is available.");
            return workspaces[0];
        }

        public static string LockedMessage(DateTime untilUtc)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(untilUtc, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("South Africa Standard Time"));
            return "Locked until " + local.ToString("HH:mm", CultureInfo.InvariantCulture) + ".";
        }

        internal static void ValidateRegistrationContacts(string phone, string email, out string normalizedPhone, out string normalizedEmail)
        {
            string channel;
            normalizedPhone = string.IsNullOrWhiteSpace(phone) ? null : Normalize(phone, out channel);
            normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : Normalize(email, out channel);
            if (!string.IsNullOrWhiteSpace(phone) && (normalizedPhone == null || normalizedPhone[0] != '+'))
                throw new AccountProblem("Enter a valid cellphone number or leave it blank.");
            if (normalizedEmail == null || !normalizedEmail.Contains("@"))
                throw new AccountProblem("Enter a valid email address.");
        }

        public static long Register(string first, string last, string idNumber, string phone, string email, string race, string password, string dateOfBirth = null, string street = null, string suburb = null, string city = null, string province = null, string postalCode = null)
        {
            first = (first ?? "").Trim();
            last = (last ?? "").Trim();
            idNumber = (idNumber ?? "").Trim();
            string normalizedPhone, normalizedEmail;
            ValidateRegistrationContacts(phone, email, out normalizedPhone, out normalizedEmail);
            if (first.Length == 0)
                throw new AccountProblem("Enter your first name.");
            if (first.Length > 100)
                throw new AccountProblem("First name exceeds 100 characters.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(first, @"^[\p{L}\p{M} '’\-]+$") || !System.Text.RegularExpressions.Regex.IsMatch(first, @"\p{L}"))
                throw new AccountProblem("Use letters in your first name.");
            if (last.Length == 0)
                throw new AccountProblem("Enter your surname.");
            if (last.Length > 100)
                throw new AccountProblem("Surname exceeds 100 characters.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(last, @"^[\p{L}\p{M} '’\-]+$") || !System.Text.RegularExpressions.Regex.IsMatch(last, @"\p{L}"))
                throw new AccountProblem("Use letters in your surname.");
            if (!SouthAfricanIdentityValidator.IsValid(idNumber))
                throw new AccountProblem("Enter a valid South African ID.");
            var birthDate = SouthAfricanIdentityValidator.ConfirmDateOfBirth(idNumber, dateOfBirth);
            var gender = SouthAfricanIdentityValidator.GetGender(idNumber);
            AccountProfileStore.ValidateAddress(street, suburb, city, province, postalCode);
            using (var c = Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var address = AccountProfileStore.InsertAddress(c, tx, street, suburb, city, province, postalCode);
                long person;
                using (var cmd = Command(c, tx, @"DECLARE @New TABLE(Id BIGINT); INSERT dbo.Person(firstName,lastName,idNumber,dateOfBirth,gender,addressID)
                    OUTPUT inserted.PersonId INTO @New VALUES(@First,@Last,@Identity,@BirthDate,@Gender,@Address); SELECT Id FROM @New;", "@First", first, "@Last", last, "@Identity", idNumber, "@BirthDate", birthDate, "@Gender", gender, "@Address", address))
                    person = (long)cmd.ExecuteScalar();
                using (var cmd = Command(c, tx, @"INSERT dbo.Patient(PersonId,race,patientStatus,privacyAcknowledgedAtUtc) VALUES(@Person,@Race,'Active',SYSUTCDATETIME());
                    IF @Phone IS NOT NULL INSERT dbo.PersonContact(PersonId,IdentifierType,NormalizedValue) VALUES(@Person,'Phone',@Phone);
                    IF @Email IS NOT NULL INSERT dbo.PersonContact(PersonId,IdentifierType,NormalizedValue) VALUES(@Person,'Email',@Email);
", "@Person", person, "@Race", string.IsNullOrWhiteSpace(race) ? null : race.Trim(), "@Phone", normalizedPhone, "@Email", normalizedEmail))
                {
                    cmd.ExecuteNonQuery();
                }

                using (var manager = new AccountUserManager(new IdentityAccountStore(c, tx)))
                {
                    var securityUser = new SecurityUser
                    {
                        PersonId = person,
                        UserName = "new:" + Guid.NewGuid().ToString("N"),
                        AccountStatus = "Active",
                        RequiresPasswordReset = false
                    };
                    var result = manager.CreateAsync(securityUser, password).GetAwaiter().GetResult();
                    if (!result.Succeeded)
                        throw new ArgumentException(string.Join(" ", result.Errors));
                    tx.Commit();
                    return securityUser.Id;
                }
            }
        }

        public static void Event(SqlConnection c, SqlTransaction tx, long id, string name, string outcome)
        {
            using (var cmd = Command(c, tx, "INSERT dbo.SecurityEvent(AccountId,ClientType,EventType,Outcome) VALUES(@Id,'Website',@Name,@Outcome)", "@Id", id, "@Name", name, "@Outcome", outcome))
                cmd.ExecuteNonQuery();
        }

        private static void Failure(SqlConnection c, SqlTransaction tx, long id)
        {
            using (var cmd = Command(c, tx, @"DECLARE @Count INT;
                SELECT @Count=COUNT(*)+1 FROM dbo.SecurityEvent e JOIN dbo.Account a ON a.AccountId=e.AccountId
                WHERE e.AccountId=@Id AND e.EventType='PasswordLogin' AND e.Outcome='Rejected'
                AND e.OccurredAtUtc>DATEADD(MINUTE,-15,SYSUTCDATETIME())
                AND (a.LastSignInAtUtc IS NULL OR e.OccurredAtUtc>a.LastSignInAtUtc)
                AND (a.LockedUntilUtc IS NULL OR e.OccurredAtUtc>a.LockedUntilUtc);
                UPDATE dbo.Account SET FailedLoginCount=@Count,LockedUntilUtc=CASE WHEN @Count>=5 THEN DATEADD(MINUTE,15,SYSUTCDATETIME()) ELSE NULL END,
                UpdatedAtUtc=SYSUTCDATETIME() WHERE AccountId=@Id", "@Id", id))
                cmd.ExecuteNonQuery();
        }

        public static AccountRecord Reauthenticate(CurrentUser user, string password)
        {
            var a = Get(user.AccountId);
            bool valid = a != null && AccountUserManager.CheckPassword(a, password);
            using (var c = Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var fresh = Read(c, tx, user.AccountId, true);
                if (fresh == null || a == null || fresh.Stamp.ToString("D") != user.SecurityStamp || fresh.Stamp != a.Stamp)
                    throw new AccountProblem("Account changed; sign in again.");
                if (fresh.Status != "Active")
                    throw new AccountProblem("Your account is disabled.");
                if (fresh.LockedUntil.HasValue && fresh.LockedUntil.Value > DateTime.UtcNow)
                    throw new AccountProblem(LockedMessage(fresh.LockedUntil.Value));
                if (!valid)
                {
                    Failure(c, tx, fresh.AccountId);
                    Event(c, tx, fresh.AccountId, "PasswordLogin", "Rejected");
                    tx.Commit();
                    throw new AccountProblem("Current password is incorrect.");
                }

                tx.Commit();
                return fresh;
            }
        }

        public static long? FindForRecovery(string identifier, bool activation)
        {
            try
            {
                return FindForRecoveryChecked(identifier, activation);
            }
            catch (AccountProblem)
            {
                return null;
            }
        }

        public static long FindForRecoveryChecked(string identifier, bool activation)
        {
            string channel;
            var value = Normalize(identifier, out channel);
            if (value == null || channel != "Email")
                throw new AccountProblem("Enter your registered email address.");
            using (var c = Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            using (var cmd = Command(c, tx, @"SELECT pc.PersonId,a.AccountId,a.AccountStatus,a.RequiresPasswordReset,pc.VerifiedAtUtc,pc.CanSignIn,
                CASE WHEN EXISTS(SELECT 1 FROM dbo.Staff s WHERE s.PersonId=p.PersonId AND s.isDeleted=0 AND s.staffStatus='Active') OR
                EXISTS(SELECT 1 FROM dbo.Patient pt WHERE pt.PersonId=p.PersonId AND pt.isDeleted=0 AND (pt.patientStatus='Active' OR
                (pt.patientStatus='Pending' AND pt.createdByStaffID IS NULL AND pt.privacyAcknowledgedAtUtc IS NOT NULL))) THEN 1 ELSE 0 END AS EligibleProfile
                FROM dbo.PersonContact pc JOIN dbo.Person p ON p.PersonId=pc.PersonId LEFT JOIN dbo.Account a WITH(UPDLOCK,HOLDLOCK) ON a.PersonId=p.PersonId
                WHERE pc.IdentifierType=@Type AND pc.NormalizedValue=@Value AND p.isDeleted=0", "@Type", channel, "@Value", value))
            {
                long person;
                long? id;
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                        throw new AccountProblem("Contact is not registered.");
                    person = (long)r["PersonId"];
                    id = r["AccountId"] == DBNull.Value ? (long? )null : (long)r["AccountId"];
                    if ((int)r["EligibleProfile"] == 0)
                        throw new AccountProblem("No active workspace is available.");
                    if (id.HasValue && (string)r["AccountStatus"] == "Disabled")
                        throw new AccountProblem("Your account is disabled.");
                    if (activation && id.HasValue && (string)r["AccountStatus"] == "Active" && !(bool)r["RequiresPasswordReset"])
                        throw new AccountProblem("Account is already activated.");
                    if (!activation)
                    {
                        if (!id.HasValue || (string)r["AccountStatus"] != "Active")
                            throw new AccountProblem("Activate your clinic account.");
                        if (r["VerifiedAtUtc"] == DBNull.Value)
                            throw new AccountProblem(channel == "Phone" ? "Verify your cellphone first." : "Verify your email first.");
                        if (!(bool)r["CanSignIn"])
                            throw new AccountProblem("Contact sign-in is disabled.");
                    }
                }

                if (!id.HasValue)
                    using (var manager = new AccountUserManager(new IdentityAccountStore(c, tx)))
                    {
                        var securityUser = new SecurityUser
                        {
                            PersonId = person,
                            UserName = "new:" + Guid.NewGuid().ToString("N"),
                            AccountStatus = "PendingActivation",
                            RequiresPasswordReset = true
                        };
                        var result = manager.CreateAsync(securityUser).GetAwaiter().GetResult();
                        if (!result.Succeeded)
                            throw new AccountProblem("Account creation was rejected.");
                        id = securityUser.Id;
                    }

                tx.Commit();
                return id.Value;
            }
        }

        public static void SetPassword(SqlConnection c, SqlTransaction tx, AccountRecord a, string hash, bool activation)
        {
            using (var manager = new AccountUserManager(new IdentityAccountStore(c, tx)))
            {
                var securityUser = manager.FindByIdAsync(a.AccountId).GetAwaiter().GetResult();
                if (securityUser == null || securityUser.SecurityStamp != a.Stamp.ToString("D"))
                    throw new AccountProblem("Account changed; start again.");
                securityUser.AccountStatus = "Active";
                securityUser.RequiresPasswordReset = false;
                // Registration already passed Identity's password validator/hasher before the OTP was sent.
                securityUser.PasswordHash = hash;
                securityUser.PasswordScheme = SharedPassword.Scheme;
                securityUser.SecurityStamp = Guid.NewGuid().ToString("D");
                var result = manager.UpdateAsync(securityUser).GetAwaiter().GetResult();
                if (!result.Succeeded)
                    throw new ArgumentException(string.Join(" ", result.Errors));
            }

            if (activation)
                using (var cmd = Command(c, tx, @"UPDATE dbo.Patient SET patientStatus='Active' WHERE PersonId=@Person AND patientStatus='Pending'
                    AND isDeleted=0 AND createdByStaffID IS NULL AND privacyAcknowledgedAtUtc IS NOT NULL", "@Person", a.PersonId))
                    cmd.ExecuteNonQuery();
            Event(c, tx, a.AccountId, activation ? "AccountActivated" : "PasswordChanged", "Succeeded");
        }

        public static void ResetWithIdentity(SqlConnection c, SqlTransaction tx, AccountRecord a, AccountFlow flow, string code, string password, bool activation)
        {
            using (var manager = new AccountUserManager(new IdentityAccountStore(c, tx)))
            {
                manager.UserTokenProvider = new DatabaseOtpTokenProvider(c, tx, flow);
                var result = manager.ResetPasswordAsync(a.AccountId, code, password).GetAwaiter().GetResult();
                if (!result.Succeeded)
                    throw new ArgumentException(string.Join(" ", result.Errors));
            }

            if (activation)
                using (var cmd = Command(c, tx, @"UPDATE dbo.Patient SET patientStatus='Active' WHERE PersonId=@Person AND patientStatus='Pending'
                AND isDeleted=0 AND createdByStaffID IS NULL AND privacyAcknowledgedAtUtc IS NOT NULL", "@Person", a.PersonId))
                    cmd.ExecuteNonQuery();
            Event(c, tx, a.AccountId, activation ? "AccountActivated" : "PasswordChanged", "Succeeded");
        }
    }
}
