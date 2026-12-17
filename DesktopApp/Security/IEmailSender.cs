namespace clinic_management_web.Notifications.Email
{
    /// <summary>
    /// Sends a transactional email without exposing a provider SDK to the auth flow.
    /// Implementations must never log message bodies, recipients, or credentials.
    /// </summary>
    public interface IEmailSender
    {
        EmailSendResult Send(string recipientEmail, string subject, string messageBody);
    }

    public sealed class EmailSendResult
    {
        private EmailSendResult(bool succeeded, string errorMessage, string category)
        {
            Succeeded = succeeded;
            ErrorMessage = errorMessage;
            ErrorCategory = category;
        }

        public string ErrorCategory { get; private set; }
        public bool Succeeded { get; private set; }
        public string ErrorMessage { get; private set; }

        public static EmailSendResult Success()
        {
            return new EmailSendResult(true, string.Empty, "ProviderAccepted");
        }

        public static EmailSendResult Failed(string errorMessage, string category = "ProviderUnavailable")
        {
            return new EmailSendResult(false, errorMessage, category);
        }
    }
}
