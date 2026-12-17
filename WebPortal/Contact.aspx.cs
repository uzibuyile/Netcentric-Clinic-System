using System;
using System.Globalization;
using System.Web.UI;
using clinic_management_web.Core.Models;
using clinic_management_web.Core.Services;

namespace clinic_management_web
{
    public partial class Contact : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ContactFormOpenedAt.Value = DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);
            }
        }

        protected void SendEnquiryButton_Click(object sender, EventArgs e)
        {
            Page.Validate("Contact");
            if (!Page.IsValid)
            {
                foreach (IValidator validator in Page.GetValidators("Contact"))
                    if (!validator.IsValid)
                    {
                        ShowStatus(validator.ErrorMessage, false);
                        break;
                    }

                return;
            }

            var request = new ContactRequest
            {
                FullName = FullName.Text,
                EmailAddress = EmailAddress.Text,
                Subject = Subject.Text,
                Message = Message.Text,
                HoneypotValue = Website.Text
            };
            var result = new ContactRequestService().Submit(request, ReadOpenedAtUtc());
            if (!result.IsAccepted)
            {
                ShowStatus(result.Errors.Count > 0 ? result.Errors[0] : "Enter your enquiry details.", false);
                return;
            }

            Session["Contact.AcceptedAtUtc"] = DateTime.UtcNow;
            Response.Redirect(ResolveUrl("~/contact/received"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private DateTime ReadOpenedAtUtc()
        {
            long ticks;
            if (long.TryParse(ContactFormOpenedAt.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks) && ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks)
            {
                return new DateTime(ticks, DateTimeKind.Utc);
            }

            return DateTime.MinValue;
        }

        private void ShowStatus(string message, bool isSuccess)
        {
            ContactStatusPanel.Visible = true;
            ContactStatusPanel.CssClass = isSuccess ? "form-status form-status-success" : "form-status form-status-error";
            ContactStatusPanel.Attributes["role"] = isSuccess ? "status" : "alert";
            ContactStatusPanel.Attributes["aria-live"] = isSuccess ? "polite" : "assertive";
            ContactStatusLiteral.Text = Server.HtmlEncode(message);
        }
    }
}
