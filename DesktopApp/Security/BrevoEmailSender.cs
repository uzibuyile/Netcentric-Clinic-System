using System;
using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace clinic_management_web.Notifications.Email
{
    public sealed class BrevoEmailSender : IEmailSender
    {
        private static readonly Uri Endpoint = new Uri("https://api.brevo.com/v3/smtp/email");
        private static readonly HttpClient SharedClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
        private readonly HttpClient client;
        public BrevoEmailSender() : this(SharedClient)
        {
        }

        public BrevoEmailSender(HttpClient client)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
        }

        private static string ApiKey()
        {
            var value = Environment.GetEnvironmentVariable("CLINIC_BREVO_API_KEY");
            return string.IsNullOrWhiteSpace(value) ? ConfigurationManager.AppSettings["BrevoApiKey"] : value;
        }

        public static string ConfigurationFailure()
        {
            if (ConfigurationManager.AppSettings["EmailEnabled"] != "true")
                return "Email sending is disabled.";
            if (string.IsNullOrWhiteSpace(ApiKey()))
                return "Brevo API key is not configured.";
            try
            {
                new MailAddress(ConfigurationManager.AppSettings["EmailFrom"] ?? "");
            }
            catch (ArgumentException)
            {
                return "Email sender address is not configured correctly.";
            }
            catch (FormatException)
            {
                return "Email sender address is not configured correctly.";
            }

            return null;
        }

        public EmailSendResult Send(string recipientEmail, string messageBody)
        {
            return SendMessage(recipientEmail, "Reservoir Hills Clinic appointment update", messageBody);
        }

        public EmailSendResult Send(string recipientEmail, string subject, string messageBody)
        {
            return SendMessage(recipientEmail, subject, messageBody);
        }

        public EmailSendResult SendMessage(string recipientEmail, string subject, string messageBody)
        {
            var failure = ConfigurationFailure();
            if (failure != null)
                return EmailSendResult.Failed(failure, "ConfigurationMissing");
            try
            {
                var sender = new MailAddress(ConfigurationManager.AppSettings["EmailFrom"]);
                var recipient = new MailAddress(recipientEmail ?? "");
                if (recipient.Address != recipientEmail)
                    return EmailSendResult.Failed("Enter a valid recipient email address.", "RecipientInvalid");
                var json = JsonConvert.SerializeObject(new { sender = new { name = sender.DisplayName, email = sender.Address }, to = new[] { new { email = recipient.Address } }, subject = subject, textContent = messageBody, htmlContent = "<p>" + WebUtility.HtmlEncode(messageBody ?? "").Replace("\n", "<br/>") + "</p>" });
                using (var request = new HttpRequestMessage(HttpMethod.Post, Endpoint))
                {
                    request.Headers.Add("api-key", ApiKey());
                    request.Headers.Accept.ParseAdd("application/json");
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    using (var response = client.SendAsync(request).GetAwaiter().GetResult())
                    {
                        // Brevo 201 means the provider accepted the email, not inbox delivery.
                        if (response.StatusCode == HttpStatusCode.Created)
                            return EmailSendResult.Success();
                        return FailureForStatus((int)response.StatusCode);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return EmailSendResult.Failed("Email delivery timed out before confirmation. Check Brevo's transactional logs before requesting another code.", "ProviderTimeout");
            }
            catch (HttpRequestException)
            {
                return EmailSendResult.Failed("Cannot connect securely to the email service. Check the internet connection and try again.", "ProviderConnection");
            }
            catch (FormatException)
            {
                return EmailSendResult.Failed("The email sender or recipient address is invalid.", "RecipientInvalid");
            }
            catch (ArgumentException)
            {
                return EmailSendResult.Failed("The email sender, recipient or API key setting is invalid.", "ConfigurationInvalid");
            }
        }

        internal static EmailSendResult FailureForStatus(int status)
        {
            if (status == 401)
                return EmailSendResult.Failed("Brevo rejected the API key. Check that you supplied an active API key, not an SMTP key.", "ApiAuthentication");
            if (status == 403)
                return EmailSendResult.Failed("Brevo denied this request. Check Transactional email permissions, authorized IP addresses and account activation.", "ApiPermission");
            if (status == 429)
                return EmailSendResult.Failed("Brevo's sending limit was reached. Wait before requesting another email.", "ProviderRateLimit");
            if (status == 400 || status == 422)
                return EmailSendResult.Failed("Brevo rejected the email details. Check the verified sender, recipient and available sending credits in Brevo.", "ProviderRejected");
            if (status >= 500)
                return EmailSendResult.Failed("Brevo is temporarily unavailable. Try again later.", "ProviderUnavailable");
            return EmailSendResult.Failed("Email service returned HTTP " + status + ". Check Brevo's transactional logs.", "ProviderHttp" + status);
        }
    }

    public static class EmailSenderFactory
    {
        public static bool IsReady(out string reason)
        {
            reason = BrevoEmailSender.ConfigurationFailure();
            return reason == null;
        }

        public static IEmailSender CreateConfiguredSender()
        {
            return new BrevoEmailSender();
        }
    }
}
