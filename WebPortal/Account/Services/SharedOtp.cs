using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using clinic_management_web.Notifications.Email;

namespace clinic_management_web.Accounts
{
    [Serializable]
    public sealed class AccountFlow
    {
        public long AccountId, ChallengeId;
        public string Channel, Destination, Purpose, PasswordHash, DevelopmentCode;
        public Guid Stamp;
        public DateTime ResendAvailableAtUtc, ExpiresAtUtc;
    }

    public static class SharedOtp
    {
        public static AccountFlow Send(long id, string destination, string channel, string purpose, string passwordHash = null, Guid? expectedStamp = null)
        {
            if (purpose != "ActivateAccount" && purpose != "ResetPassword" && purpose != "VerifyContact" && purpose != "ChangeContact")
                throw new AccountProblem("Verification purpose is invalid.");
            if (channel != "Email") throw new AccountProblem("Verification codes are sent by email. Use your registered email address.");
            string actualChannel;
            var normalized = AccountStore.Normalize(destination, out actualChannel);
            if (normalized == null || actualChannel != channel)
                throw new AccountProblem("Enter a valid contact.");
            var key = Key();
            var code = Code();
            var flow = new AccountFlow
            {
                AccountId = id,
                Destination = normalized,
                Channel = channel,
                Purpose = purpose,
                PasswordHash = passwordHash
            };
            using (var c = AccountStore.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var account = AccountStore.Read(c, tx, id, true);
                if (account == null)
                    throw new AccountProblem("Account no longer exists.");
                if (account.Status == "Disabled")
                    throw new AccountProblem("Your account is disabled.");
                if (expectedStamp.HasValue && account.Stamp != expectedStamp.Value)
                    throw new AccountProblem("Account changed; request a code.");
                flow.Stamp = account.Stamp;
                // Shared across both clients, profiles, channels and web sessions for this purpose.
                using (var cmd = AccountStore.Command(c, tx, @"SELECT COUNT(*),MAX(CreatedAtUtc) FROM dbo.otp_store
                    WHERE AccountId=@Id AND Purpose=@Purpose AND CreatedAtUtc>DATEADD(HOUR,-1,SYSUTCDATETIME())", "@Id", id, "@Purpose", purpose))
                using (var r = cmd.ExecuteReader())
                {
                    r.Read();
                    if ((int)r[0] >= 10)
                        throw new AccountProblem("Hourly code limit reached.");
                    if (r[1] != DBNull.Value && (DateTime)r[1] > DateTime.UtcNow.AddSeconds(-60))
                        throw new AccountProblem("Wait 60 seconds between codes.");
                }

                if (purpose != "ChangeContact")
                    using (var cmd = AccountStore.Command(c, tx, @"SELECT COUNT(*) FROM dbo.PersonContact WHERE PersonId=@Person AND IdentifierType=@Channel AND NormalizedValue=@Destination
                        AND (@Purpose<>'ResetPassword' OR (VerifiedAtUtc IS NOT NULL AND CanSignIn=1))", "@Person", account.PersonId, "@Channel", channel, "@Destination", normalized, "@Purpose", purpose))
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                            throw new AccountProblem("Contact changed; request a code.");
                if (purpose == "ChangeContact")
                    using (var cmd = AccountStore.Command(c, tx, "SELECT COUNT(*) FROM dbo.PersonContact WHERE IdentifierType=@Channel AND NormalizedValue=@Destination", "@Channel", channel, "@Destination", normalized))
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != 0)
                            throw new AccountProblem("Contact is already registered.");
                using (var cmd = AccountStore.Command(c, tx, @"UPDATE dbo.otp_store SET UsedAtUtc=SYSUTCDATETIME() WHERE AccountId=@Id AND Purpose=@Purpose AND UsedAtUtc IS NULL;
                    INSERT dbo.otp_store(AccountId,Channel,DestinationNormalized,Purpose,CodeHash,IssuedSecurityStamp,ExpiresAtUtc)
                    VALUES(@Id,@Channel,@Destination,@Purpose,0x01,@Stamp,DATEADD(MINUTE,5,SYSUTCDATETIME())); SELECT CONVERT(BIGINT,SCOPE_IDENTITY());", "@Id", id, "@Channel", channel, "@Destination", normalized, "@Purpose", purpose, "@Stamp", account.Stamp))
                    flow.ChallengeId = (long)cmd.ExecuteScalar();
                using (var cmd = AccountStore.Command(c, tx, "UPDATE dbo.otp_store SET CodeHash=@Hash WHERE ChallengeId=@Challenge", "@Hash", Digest(key, flow, code), "@Challenge", flow.ChallengeId))
                    cmd.ExecuteNonQuery();
                AccountStore.Event(c, tx, id, "OtpRequested", "Succeeded");
                tx.Commit();
            }

            // The challenge is durable before network delivery. No database lock is held during SMTP.
            bool delivered = false;
            try
            {
                bool development = ConfigurationManager.AppSettings["ClinicEnvironment"] == "Development" && ConfigurationManager.AppSettings["OtpDevelopmentMode"] == "true";
                if (development)
                {
                    delivered = true;
                    flow.DevelopmentCode = code;
                }
                else if (channel == "Email")
                {
                    if (ConfigurationManager.AppSettings["EmailEnabled"] != "true")
                        throw new AccountProblem("Email delivery is not configured.");
                    OtpEmailDelivery.SendEmail(normalized, code, purpose);
                    delivered = true;
                }

            }
            finally
            {
                if (!delivered)
                    using (var c = AccountStore.Open())
                    using (var cmd = AccountStore.Command(c, null, "UPDATE dbo.otp_store SET UsedAtUtc=COALESCE(UsedAtUtc,SYSUTCDATETIME()) WHERE ChallengeId=@Id", "@Id", flow.ChallengeId))
                        cmd.ExecuteNonQuery();
            }

            if (!delivered)
                throw new AccountProblem("Verification delivery failed.");
            using (var c = AccountStore.Open())
            using (var cmd = AccountStore.Command(c, null, "SELECT DATEADD(SECOND,60,CreatedAtUtc) FROM dbo.otp_store WHERE ChallengeId=@Id", "@Id", flow.ChallengeId))
                flow.ResendAvailableAtUtc = DateTime.SpecifyKind((DateTime)cmd.ExecuteScalar(), DateTimeKind.Utc);
            flow.ExpiresAtUtc = flow.ResendAvailableAtUtc.AddMinutes(4);
            return flow;
        }

        public static bool Consume(AccountFlow flow, string code, Action<SqlConnection, SqlTransaction, AccountRecord> apply)
        {
            try
            {
                return ConsumeChecked(flow, code, apply);
            }
            catch (AccountProblem)
            {
                return false;
            }
        }

        public static bool ConsumeChecked(AccountFlow flow, string code, Action<SqlConnection, SqlTransaction, AccountRecord> apply)
        {
            if (flow == null)
                throw new AccountProblem("Start a verification request.");
            if (flow.Channel != "Email") throw new AccountProblem("Restart verification with your email address.");
            bool validFormat = code != null && code.Length == 6;
            if (validFormat)
                foreach (var ch in code)
                    if (ch < '0' || ch > '9')
                        validFormat = false;
            using (var c = AccountStore.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var a = AccountStore.Read(c, tx, flow.AccountId, true);
                if (a == null)
                    throw new AccountProblem("Account no longer exists.");
                if (a.Status == "Disabled")
                    throw new AccountProblem("Your account is disabled.");
                if (a.Stamp != flow.Stamp)
                    throw new AccountProblem("Account changed; request a code.");
                using (var cmd = AccountStore.Command(c, tx, @"SELECT COUNT(*) FROM dbo.Person p WHERE p.PersonId=@Person AND p.isDeleted=0 AND
                    (EXISTS(SELECT 1 FROM dbo.Staff s WHERE s.PersonId=p.PersonId AND s.isDeleted=0 AND s.staffStatus='Active') OR
                     EXISTS(SELECT 1 FROM dbo.Patient pt WHERE pt.PersonId=p.PersonId AND pt.isDeleted=0 AND (pt.patientStatus='Active' OR
                       (@Purpose='ActivateAccount' AND pt.patientStatus='Pending' AND pt.createdByStaffID IS NULL AND pt.privacyAcknowledgedAtUtc IS NOT NULL))))", "@Person", a.PersonId, "@Purpose", flow.Purpose))
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new AccountProblem("No active workspace is available.");
                byte[] hash;
                int attempts;
                using (var cmd = AccountStore.Command(c, tx, @"SELECT CodeHash,UsedAtUtc,FailedAttempts,ExpiresAtUtc FROM dbo.otp_store WITH(UPDLOCK,HOLDLOCK)
                    WHERE ChallengeId=@Challenge AND AccountId=@Id AND Purpose=@Purpose AND Channel=@Channel
                    AND DestinationNormalized=@Destination AND IssuedSecurityStamp=@Stamp", "@Challenge", flow.ChallengeId, "@Id", flow.AccountId, "@Purpose", flow.Purpose, "@Channel", flow.Channel, "@Destination", flow.Destination, "@Stamp", flow.Stamp))
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                        throw new AccountProblem("Verification request not found.");
                    if (r["UsedAtUtc"] != DBNull.Value)
                        throw new AccountProblem("This code has already been used.");
                    if ((DateTime)r["ExpiresAtUtc"] <= DateTime.UtcNow)
                        throw new AccountProblem("This code has expired.");
                    attempts = (int)r["FailedAttempts"];
                    if (attempts >= 5)
                        throw new AccountProblem("Code attempt limit reached.");
                    hash = (byte[])r["CodeHash"];
                }

                if (!validFormat || !SharedPassword.Equal(hash, Digest(Key(), flow, code)))
                {
                    using (var cmd = AccountStore.Command(c, tx, "UPDATE dbo.otp_store SET FailedAttempts=FailedAttempts+1 WHERE ChallengeId=@Id", "@Id", flow.ChallengeId))
                        cmd.ExecuteNonQuery();
                    AccountStore.Event(c, tx, a.AccountId, "OtpVerification", "Rejected");
                    tx.Commit();
                    throw new AccountProblem(attempts + 1 >= 5 ? "Code attempt limit reached." : "Incorrect verification code.");
                }

                apply(c, tx, a);
                using (var cmd = AccountStore.Command(c, tx, "UPDATE dbo.otp_store SET UsedAtUtc=SYSUTCDATETIME() WHERE ChallengeId=@Id", "@Id", flow.ChallengeId))
                    cmd.ExecuteNonQuery();
                AccountStore.Event(c, tx, a.AccountId, "OtpVerification", "Succeeded");
                tx.Commit();
                return true;
            }
        }

        public static void VerifyContact(SqlConnection c, SqlTransaction tx, AccountRecord a, AccountFlow flow)
        {
            if (flow == null || flow.Channel != "Email") throw new AccountProblem("Email verification is required.");
            if (flow.Purpose == "ChangeContact")
            {
                // Invalidate the previous ownership proof first; the schema trigger forbids carrying it to a new address.
                using (var cmd = AccountStore.Command(c, tx, @"UPDATE dbo.PersonContact SET NormalizedValue=@Value,VerifiedAtUtc=NULL,CanSignIn=0 WHERE PersonId=@Person AND IdentifierType=@Type;
                    IF @@ROWCOUNT=0 INSERT dbo.PersonContact(PersonId,IdentifierType,NormalizedValue) VALUES(@Person,@Type,@Value);", "@Person", a.PersonId, "@Type", flow.Channel, "@Value", flow.Destination))
                    cmd.ExecuteNonQuery();
            }

            using (var cmd = AccountStore.Command(c, tx, @"UPDATE dbo.PersonContact SET VerifiedAtUtc=SYSUTCDATETIME(),CanSignIn=1
                WHERE PersonId=@Person AND IdentifierType=@Type AND NormalizedValue=@Value;
                IF @@ROWCOUNT<>1 THROW 51431,'Contact changed. Start again.',1;", "@Person", a.PersonId, "@Type", flow.Channel, "@Value", flow.Destination))
                cmd.ExecuteNonQuery();
            WelcomeEmailService.QueueAfterVerification(c, tx, a, flow);
        }

        internal static bool ValidateToken(SqlConnection c, SqlTransaction tx, AccountFlow flow, string code)
        {
            if (code == null || code.Length != 6)
                return false;
            using (var cmd = AccountStore.Command(c, tx, @"SELECT CodeHash FROM dbo.otp_store WHERE ChallengeId=@Challenge AND AccountId=@Id AND Purpose=@Purpose
                AND Channel=@Channel AND DestinationNormalized=@Destination AND IssuedSecurityStamp=@Stamp AND UsedAtUtc IS NULL
                AND FailedAttempts<5 AND ExpiresAtUtc>SYSUTCDATETIME()", "@Challenge", flow.ChallengeId, "@Id", flow.AccountId, "@Purpose", flow.Purpose, "@Channel", flow.Channel, "@Destination", flow.Destination, "@Stamp", flow.Stamp))
                return SharedPassword.Equal(cmd.ExecuteScalar() as byte[], Digest(Key(), flow, code));
        }

        // Shared with the desktop application; keep this source private.
        private const string SharedOtpHashKey = "rIJrt1u69S/c9B7mF12Kc5nRg7MhxDqL5s3LBEWEIhg=";

        private static byte[] Key()
        {
            return Encoding.UTF8.GetBytes(SharedOtpHashKey);
        }

        private static byte[] Digest(byte[] key, AccountFlow f, string code)
        {
            using (var hmac = new HMACSHA256(key))
                return hmac.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", f.ChallengeId.ToString(System.Globalization.CultureInfo.InvariantCulture), f.AccountId.ToString(System.Globalization.CultureInfo.InvariantCulture), f.Purpose, f.Channel, f.Destination, f.Stamp.ToString("D"), code)));
        }

        private static string Code()
        {
            var bytes = new byte[4];
            uint number;
            using (var rng = RandomNumberGenerator.Create())
                do
                {
                    rng.GetBytes(bytes);
                    number = BitConverter.ToUInt32(bytes, 0);
                }
                while (number >= 4294000000u);
            return (number % 1000000u).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
