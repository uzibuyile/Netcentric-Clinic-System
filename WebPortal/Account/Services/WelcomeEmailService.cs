using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using clinic_management_web.Notifications.Email;

namespace clinic_management_web.Accounts
{
    public sealed class WelcomeEmailMessage
    {
        public string Subject { get; private set; }
        public string Body { get; private set; }
        internal WelcomeEmailMessage(string body) { Subject = "Welcome to Reservoir Hills Clinic"; Body = body; }
    }

    public static class WelcomeEmailService
    {
        public static WelcomeEmailMessage Create(string firstName, string publicSiteUrl)
        {
            Uri site;
            if (!Uri.TryCreate(publicSiteUrl, UriKind.Absolute, out site)
                || (site.Scheme != Uri.UriSchemeHttps && !(site.Scheme == Uri.UriSchemeHttp && site.IsLoopback))
                || !string.IsNullOrEmpty(site.UserInfo) || !string.IsNullOrEmpty(site.Query) || !string.IsNullOrEmpty(site.Fragment))
                throw new ConfigurationErrorsException("Configure PublicSiteUrl with the website's trusted HTTPS base address before sending welcome emails.");
            var signIn = new Uri(new Uri(site.AbsoluteUri.TrimEnd('/') + "/"), "sign-in").AbsoluteUri;
            var name = (firstName ?? string.Empty).Trim();
            var greeting = name.Length == 0 ? "Hello," : "Hello " + name + ",";
            var body = greeting + "\n\nYour email address is verified, and your online patient account is ready. Welcome to Reservoir Hills Clinic."
                + "\n\nSign in to your account:\n" + signIn
                + "\n\nFrom your account you can:\n- Book and view appointments."
                + "\n- Check available rescheduling and cancellation options."
                + "\n- Manage your personal details and email address."
                + "\n\nIf you did not create this account, contact clinic reception for assistance. Never share your password or verification codes."
                + "\n\nReservoir Hills Clinic";
            if (body.Length > 1000) throw new ConfigurationErrorsException("The welcome message exceeds notification storage. Check the configured site URL.");
            return new WelcomeEmailMessage(body);
        }

        // Called inside the same transaction as email verification. A retry cannot
        // create another queue row because the key is tied to the shared Account.
        public static bool QueueAfterVerification(SqlConnection c, SqlTransaction tx, AccountRecord account, AccountFlow flow)
        {
            if (flow == null || flow.Channel != "Email" || flow.Purpose != "VerifyContact") return false;
            if (account == null || flow.AccountId != account.AccountId) return false;
            int patientId; string firstName;
            using (var cmd = AccountStore.Command(c, tx, @"SELECT pt.patientID,p.firstName
FROM dbo.Patient pt JOIN dbo.Person p ON p.PersonId=pt.PersonId
JOIN dbo.Account a ON a.PersonId=p.PersonId
JOIN dbo.PersonContact pc ON pc.PersonId=p.PersonId AND pc.IdentifierType='Email'
WHERE a.AccountId=@Account AND p.PersonId=@Person AND p.isDeleted=0 AND pt.isDeleted=0
AND pt.patientStatus='Active' AND pt.createdByStaffID IS NULL AND pt.privacyAcknowledgedAtUtc IS NOT NULL
AND a.AccountStatus='Active' AND a.RequiresPasswordReset=0 AND a.PasswordHash IS NOT NULL
AND pc.NormalizedValue=@Email AND pc.VerifiedAtUtc IS NOT NULL AND pc.CanSignIn=1;",
                "@Account", account.AccountId, "@Person", account.PersonId, "@Email", flow.Destination))
            using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
            {
                if (!reader.Read()) return false;
                patientId = reader.GetInt32(0); firstName = reader[1] as string;
            }
            var email = Create(firstName, ConfigurationManager.AppSettings["PublicSiteUrl"]);
            using (var cmd = AccountStore.Command(c, tx, @"INSERT dbo.Notification
 (DeduplicationKey,PatientId,AppointmentId,Recipient,Message,Status,EmailSubject,NoticeKind,AppointmentStartAtLocal)
SELECT @Key,@Patient,NULL,@Email,@Message,'Pending',@Subject,'Welcome',NULL
WHERE NOT EXISTS(SELECT 1 FROM dbo.Notification WITH(UPDLOCK,HOLDLOCK) WHERE DeduplicationKey=@Key);
SELECT CONVERT(INT,@@ROWCOUNT);",
                "@Key", "Welcome:" + account.AccountId.ToString(CultureInfo.InvariantCulture), "@Patient", patientId,
                "@Email", flow.Destination, "@Message", email.Body, "@Subject", email.Subject))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
    }
}
