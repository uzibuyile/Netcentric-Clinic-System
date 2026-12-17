using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public static class DesktopAuthentication
    {
        public static void RequireStaffIdentity(string email)
        {
            string channel;
            string value = AccountStore.Normalize(email, out channel);
            if (value == null || channel != "Email")
                throw new ClinicProblem("Enter your registered email address.");
            using (var c = Db.Open())
            {
                var row = Db.Table(c, null, @"SELECT s.staffStatus,s.isDeleted,p.isDeleted AS PersonDeleted
FROM dbo.PersonContact pc JOIN dbo.Person p ON p.PersonId=pc.PersonId
LEFT JOIN dbo.Staff s ON s.PersonId=p.PersonId WHERE pc.IdentifierType='Email' AND pc.NormalizedValue=@Email;", "@Email", value);
                if (row.Rows.Count == 0)
                    throw new ClinicProblem("Email address is not registered.");
                if (row.Rows[0]["staffStatus"] == DBNull.Value)
                    throw new ClinicProblem("Desktop access is for clinic staff.");
                if ((bool)row.Rows[0]["isDeleted"] || (bool)row.Rows[0]["PersonDeleted"] || Db.Text(row.Rows[0], "staffStatus") != "Active")
                    throw new ClinicProblem("Your staff profile is not active.");
            }
        }

        public static CurrentUser SignIn(string email, string password)
        {
            RequireStaffIdentity(email);
            var user = AccountStore.LoginChecked(email, password);
            if (user == null || user.Role == UserRole.Patient)
                throw new ClinicProblem("Desktop access is for clinic staff.");
            user.SignedInAtUtc = DateTime.UtcNow;
            return user;
        }

        public static AccountFlow ResumeVerification(string email, string password)
        {
            RequireStaffIdentity(email);
            long id = AccountStore.VerifyPasswordForContact(email, password);
            string channel;
            string value = AccountStore.Normalize(email, out channel);
            return SharedOtp.Send(id, value, "Email", "VerifyContact");
        }

        public static AccountFlow BeginRecovery(string email, bool activation)
        {
            RequireStaffIdentity(email);
            long id = AccountStore.FindForRecoveryChecked(email, activation);
            string channel;
            string value = AccountStore.Normalize(email, out channel);
            return SharedOtp.Send(id, value, "Email", activation ? "ActivateAccount" : "ResetPassword");
        }

        public static AccountFlow Resend(AccountFlow flow)
        {
            if (flow == null)
                throw new ClinicProblem("Start a verification request.");
            return SharedOtp.Send(flow.AccountId, flow.Destination, flow.Channel, flow.Purpose, flow.PasswordHash, flow.Stamp);
        }

        public static void Complete(AccountFlow flow, string code, string newPassword)
        {
            if (flow == null)
                throw new ClinicProblem("Start a verification request.");
            if (flow.Purpose == "ActivateAccount" || flow.Purpose == "ResetPassword")
                ValidatePassword(newPassword);
            SharedOtp.ConsumeChecked(flow, code, (c, tx, account) =>
            {
                if (flow.Purpose == "ActivateAccount")
                {
                    if (account.Status != "PendingActivation" && !account.Reset)
                        throw new ClinicProblem("This account is already activated.");
                    AccountStore.ResetWithIdentity(c, tx, account, flow, code, newPassword, true);
                    SharedOtp.VerifyContact(c, tx, account, flow);
                }
                else if (flow.Purpose == "ResetPassword")
                {
                    if (account.Status != "Active")
                        throw new ClinicProblem("Activate your clinic account first.");
                    AccountStore.ResetWithIdentity(c, tx, account, flow, code, newPassword, false);
                }
                else
                    SharedOtp.VerifyContact(c, tx, account, flow);
            });
        }

        public static void ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ClinicProblem("Use at least 8 password characters.");
            if (password.Length > 128)
                throw new ClinicProblem("Password exceeds 128 characters.");
            bool upper = false, lower = false, digit = false;
            foreach (char ch in password)
            {
                upper |= char.IsUpper(ch);
                lower |= char.IsLower(ch);
                digit |= char.IsDigit(ch);
            }

            if (!upper)
                throw new ClinicProblem("Add an uppercase letter.");
            if (!lower)
                throw new ClinicProblem("Add a lowercase letter.");
            if (!digit)
                throw new ClinicProblem("Add a number to your password.");
        }

        public static void ChangePassword(CurrentUser actor, string oldPassword, string newPassword)
        {
            ValidatePassword(newPassword);
            var proof = AccountStore.Reauthenticate(actor, oldPassword);
            if (AccountUserManager.CheckPassword(proof, newPassword))
                throw new ClinicProblem("Choose a password different from your current password.");
            using (var c = Db.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                Db.Guard(c, tx, actor);
                var fresh = AccountStore.Read(c, tx, actor.AccountId, true);
                if (fresh.Stamp != proof.Stamp)
                    throw new ClinicProblem("Your account changed. Sign in again.");
                AccountStore.SetPassword(c, tx, fresh, SharedPassword.Hash(newPassword), false);
                tx.Commit();
            }
        }

        public static AccountFlow BeginEmailChange(CurrentUser actor, string password, string email)
        {
            var proof = AccountStore.Reauthenticate(actor, password);
            string channel;
            string value = AccountStore.Normalize(email, out channel);
            if (value == null || channel != "Email")
                throw new ClinicProblem("Enter a valid email address.");
            if (!AccountStore.IsEligible(actor))
                throw new UnauthorizedAccessException();
            return SharedOtp.Send(actor.AccountId, value, "Email", "ChangeContact", null, proof.Stamp);
        }
    }
}
