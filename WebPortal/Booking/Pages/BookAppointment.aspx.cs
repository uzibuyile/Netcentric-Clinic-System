using System;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public partial class BookAppointment : Page
    {
        protected Panel BookingFeedback, BookingFields;
        protected DropDownList BookingDoctor, BookingTime;
        protected TextBox BookingDate, BookingReason;
        protected CheckBox BookingConfirmation;
        protected Button SubmitBooking;
        protected void Page_Load(object sender, EventArgs e)
        {
            var user = AuthenticationService.RequireAuthenticated(this);
            if (user == null)
                return;
            if (!WebsitePermissions.Allows(user, WebsitePermission.OwnAppointments))
            {
                BookingFields.Visible = false;
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                Show("Staff booking is handled in the desktop application.", false);
                return;
            }

            if (!IsPostBack)
                try
                {
                    ViewState["RequestId"] = Guid.NewGuid().ToString();
                    BookingDoctor.Items.Add(new ListItem("Choose a doctor", ""));
                    foreach (var doctor in DoctorRepository.GetAvailableDoctors(null))
                        BookingDoctor.Items.Add(new ListItem(doctor.FirstName + " " + doctor.LastName + " · " + doctor.Specialization, doctor.StaffId.ToString()));
                    BookingDate.Attributes["min"] = DateTime.Today.ToString("yyyy-MM-dd");
                    BookingDate.Attributes["max"] = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");
                    RefreshAvailability(this, EventArgs.Empty);
                }
                catch (Exception ex)
                {
                    ErrorLogger.Log(ex, "BookAppointment.Load");
                    Show(ErrorLogger.GetUserMessage(ex), false);
                }
        }

        protected void RefreshAvailability(object sender, EventArgs e)
        {
            if (!WebsitePermissions.Allows(AuthenticationService.CurrentUser, WebsitePermission.OwnAppointments))
                return;
            try
            {
                BookingTime.Items.Clear();
                BookingTime.Items.Add(new ListItem("Choose a date and doctor", ""));
                int doctor;
                DateTime date;
                if (int.TryParse(BookingDoctor.SelectedValue, out doctor) && AppointmentStore.TryParseDate(BookingDate.Text, out date))
                {
                    var slots = AppointmentStore.GetAvailableTimesForDoctor(doctor, date, int.Parse(AuthenticationService.CurrentUser.Id));
                    foreach (var time in slots)
                        BookingTime.Items.Add(new ListItem(AppointmentStore.FormatTimeBlockLabel(time), time));
                    if (slots.Count == 0)
                        Show("No times are available for this doctor on that date. Choose another date.", false);
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "BookAppointment.Availability");
                Show(ErrorLogger.GetUserMessage(ex), false);
            }
        }

        protected void SubmitBooking_Click(object sender, EventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) == null)
                return;
            try
            {
                int doctor;
                DateTime date;
                TimeSpan time;
                Guid request;
                if (!Page.IsValid || !BookingConfirmation.Checked)
                {
                    Show("Confirm your appointment details before submitting.", false);
                    return;
                }

                if (!int.TryParse(BookingDoctor.SelectedValue, out doctor) || !AppointmentStore.TryParseDate(BookingDate.Text, out date) || !AppointmentStore.TryParseTime(BookingTime.SelectedValue, out time) || !Guid.TryParse(ViewState["RequestId"] as string, out request))
                {
                    Show("Choose a valid doctor, date and available time.", false);
                    return;
                }

                var result = AppointmentStore.Book(AuthenticationService.CurrentUser, doctor, date, time, BookingReason.Text, request);
                Show(result.Message, result.Succeeded);
                if (result.Succeeded)
                {
                    BookingFields.Visible = false;
                    AuthenticationService.SetFlashMessage(result.Message, true);
                    Response.Redirect(ResolveUrl("~/appointments"), false);
                    Context.ApplicationInstance.CompleteRequest();
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "BookAppointment.Submit");
                Show(ErrorLogger.GetUserMessage(ex), false);
            }
        }

        private void Show(string message, bool success)
        {
            BookingFeedback.Visible = true;
            BookingFeedback.CssClass = success ? "form-feedback feedback-success" : "form-feedback feedback-error";
            BookingFeedback.Attributes["role"] = success ? "status" : "alert";
            BookingFeedback.Controls.Clear();
            BookingFeedback.Controls.Add(new LiteralControl(Server.HtmlEncode(message)));
        }
    }
}
