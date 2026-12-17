using System;
using clinic_management_web.Notifications.Email;

namespace clinic_management_web.Accounts
{
    public static class OtpEmailDelivery
    {
        public static void SendEmail(string destination, string code, string purpose, BrevoEmailSender sender = null)
        {
            if (code == null || code.Length != 6)
                throw new AccountProblem("A six-digit verification code is required.");
            foreach (var digit in code)
                if (digit < '0' || digit > '9')
                    throw new AccountProblem("A six-digit verification code is required.");

            string subject, body, unsolicited;
            switch (purpose)
            {
                case "ResetPassword":
                    subject = "Reset your password | Reservoir Hills Clinic";
                    body = "We received a request to reset your Reservoir Hills Clinic account password.\n\n"
                        + "Your password reset code: " + code + "\n\n"
                        + "Enter this code on the password reset page to choose a new password. The code alone does not change your password.";
                    unsolicited = "If you did not request a password reset, ignore this email. This request has not changed your password.";
                    break;
                case "VerifyContact":
                    subject = "Verify your email address | Reservoir Hills Clinic";
                    body = "Please confirm that this email address belongs to you.\n\n"
                        + "Your email verification code: " + code + "\n\n"
                        + "Enter this code on the email verification page to verify this address for your Reservoir Hills Clinic account.";
                    unsolicited = "If you did not request email verification, ignore this email. Do not share the code.";
                    break;
                case "ActivateAccount":
                    subject = "Activate your online account | Reservoir Hills Clinic";
                    body = "You requested online access to your existing Reservoir Hills Clinic account.\n\n"
                        + "Your account activation code: " + code + "\n\n"
                        + "Enter this code on the account activation page and follow the steps to set your password and activate online access.";
                    unsolicited = "If you did not request account activation, ignore this email. Online access is not activated by receiving this code.";
                    break;
                case "ChangeContact":
                    subject = "Confirm your new email address | Reservoir Hills Clinic";
                    body = "A request was made to use this as the new email address for your Reservoir Hills Clinic account.\n\n"
                        + "Your email change confirmation code: " + code + "\n\n"
                        + "Enter this code on the email change verification page. Your current email address stays in use until this change is verified.";
                    unsolicited = "If you did not request this email change, ignore this email. Do not share the code; your current email address has not been replaced by this request.";
                    break;
                default:
                    throw new AccountProblem("Verification purpose is invalid.");
            }

            body += "\n\nThis code expires 5 minutes after it was requested. If you request another code, only the newest code will work."
                + "\n\nNever share this code. Clinic staff will not ask you to disclose it."
                + "\n\n" + unsolicited + "\n\nReservoir Hills Clinic";
            var result = (sender ?? new BrevoEmailSender()).SendMessage(destination, subject, body);
            if (!result.Succeeded) throw new AccountProblem(result.ErrorMessage);
        }
    }
}
