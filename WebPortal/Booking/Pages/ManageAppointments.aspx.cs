using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public partial class ManageAppointments : Page
    {
        protected Panel AppointmentFeedback, RescheduleForm;
        protected DropDownList AppointmentFilter, RescheduleDoctor, RescheduleTime;
        protected TextBox RescheduleDate, RescheduleReason;
        protected Button ConfirmReschedule;
        protected GridView AppointmentList;
        protected HyperLink NewAppointmentLink;
        private CurrentUser Actor
        {
            get
            {
                return AuthenticationService.CurrentUser;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) == null)
                return;
            if (!WebsitePermissions.Allows(Actor, WebsitePermission.OwnAppointments) && !WebsitePermissions.Allows(Actor, WebsitePermission.AssignedAppointments) && !WebsitePermissions.Allows(Actor, WebsitePermission.AppointmentSchedule))
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                AppointmentList.Visible = false;
                NewAppointmentLink.Visible = false;
                Show("Appointment records are not available for your website role.", false);
                return;
            }

            NewAppointmentLink.Visible = WebsitePermissions.Allows(Actor, WebsitePermission.OwnAppointments);
            if (!IsPostBack)
            {
                var requested = Request.QueryString["filter"];
                if (!string.IsNullOrEmpty(requested) && AppointmentFilter.Items.FindByValue(requested) != null)
                    AppointmentFilter.SelectedValue = requested;
                BindAppointments();
            }
        }

        protected void FilterAppointments(object sender, EventArgs e)
        {
            BindAppointments();
        }

        private void BindAppointments()
        {
            try
            {
                var records = AppointmentStore.GetAppointments(Actor).AsEnumerable();
                if (AppointmentFilter.SelectedValue == "Today")
                    records = records.Where(a => a.AppointmentDate.Date == SchedulingPolicy.ClinicNow.Date);
                else if (AppointmentFilter.SelectedValue == "Upcoming")
                    records = records.Where(a => a.ScheduledStart > SchedulingPolicy.ClinicNow && a.Status != "Cancelled" && a.Status != "Completed" && a.Status != "Missed");
                else if (AppointmentFilter.SelectedValue != "All")
                    records = records.Where(a => a.Status == AppointmentFilter.SelectedValue);
                AppointmentList.DataSource = records.ToList();
                AppointmentList.DataBind();
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Appointments.List");
                Show(ErrorLogger.GetUserMessage(ex), false);
            }
        }

        protected void AppointmentRow(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;
            var item = (ClinicAppointment)e.Row.DataItem;
            ViewState["Appointment.Revision." + item.Id] = item.Revision;
            var editable = WebsitePermissions.Allows(Actor, WebsitePermission.OwnAppointments) && SchedulingPolicy.CanPatientChange(item.Status, item.ScheduledStart);
            ((LinkButton)e.Row.FindControl("RescheduleAction")).Visible = editable;
            ((LinkButton)e.Row.FindControl("CancelAction")).Visible = editable;
            ((HyperLink)e.Row.FindControl("ClinicalAction")).Visible = WebsitePermissions.Allows(Actor, WebsitePermission.AssignedClinicalHistory);
        }

        protected void AppointmentCommand(object sender, GridViewCommandEventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) == null)
                return;
            try
            {
                if (e.CommandName == "CancelAppointment")
                {
                    var result = AppointmentStore.Cancel(Actor, e.CommandArgument.ToString(), ViewState["Appointment.Revision." + e.CommandArgument] as byte[]);
                    if (result.Succeeded)
                        Complete(result.Message);
                    else
                        Show(result.Message, false);
                    return;
                }

                if (e.CommandName != "Reschedule")
                    return;
                var appointment = AppointmentStore.GetAppointment(Actor, e.CommandArgument.ToString());
                if (appointment == null || !WebsitePermissions.Allows(Actor, WebsitePermission.OwnAppointments) || !SchedulingPolicy.CanPatientChange(appointment.Status, appointment.ScheduledStart))
                {
                    Show("This appointment cannot be rescheduled online.", false);
                    return;
                }

                ViewState["EditingId"] = appointment.Id;
                ViewState["EditingRevision"] = appointment.Revision;
                RescheduleDoctor.Items.Clear();
                foreach (var doctor in DoctorRepository.GetAvailableDoctors(null))
                    RescheduleDoctor.Items.Add(new ListItem(doctor.FirstName + " " + doctor.LastName, doctor.StaffId.ToString()));
                if (RescheduleDoctor.Items.FindByValue(appointment.DoctorStaffId.ToString()) != null)
                    RescheduleDoctor.SelectedValue = appointment.DoctorStaffId.ToString();
                RescheduleDate.Text = appointment.AppointmentDate.ToString("yyyy-MM-dd");
                RescheduleReason.Text = appointment.Reason;
                RescheduleForm.Visible = true;
                RefreshReschedule(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Appointments.Command");
                Show(ErrorLogger.GetUserMessage(ex), false);
            }
        }

        protected void RefreshReschedule(object sender, EventArgs e)
        {
            try
            {
                RescheduleTime.Items.Clear();
                RescheduleTime.Items.Add(new ListItem("Choose an available time", ""));
                int doctor;
                DateTime date;
                if (int.TryParse(RescheduleDoctor.SelectedValue, out doctor) && AppointmentStore.TryParseDate(RescheduleDate.Text, out date))
                    foreach (var time in AppointmentStore.GetAvailableTimesForDoctor(doctor, date, int.Parse(Actor.Id), Convert.ToInt32(ViewState["EditingId"])))
                        RescheduleTime.Items.Add(new ListItem(AppointmentStore.FormatTimeBlockLabel(time), time));
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Appointments.Availability");
                Show(ErrorLogger.GetUserMessage(ex), false);
            }
        }

        protected void ConfirmReschedule_Click(object sender, EventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) == null)
                return;
            try
            {
                int doctor;
                DateTime date;
                TimeSpan time;
                if (!Page.IsValid || !int.TryParse(RescheduleDoctor.SelectedValue, out doctor) || !AppointmentStore.TryParseDate(RescheduleDate.Text, out date) || !AppointmentStore.TryParseTime(RescheduleTime.SelectedValue, out time))
                {
                    Show("Choose a doctor, date and available time.", false);
                    return;
                }

                var result = AppointmentStore.Reschedule(Actor, ViewState["EditingId"] as string, doctor, date, time, RescheduleReason.Text, "Booked", ViewState["EditingRevision"] as byte[]);
                if (result.Succeeded)
                    Complete(result.Message);
                else
                    Show(result.Message, false);
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Appointments.Reschedule");
                Show(ErrorLogger.GetUserMessage(ex), false);
            }
        }

        private void Complete(string message)
        {
            AuthenticationService.SetFlashMessage(message, true);
            Response.Redirect(ResolveUrl("~/appointments"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void Show(string text, bool success)
        {
            AppointmentFeedback.Visible = true;
            AppointmentFeedback.CssClass = success ? "form-feedback feedback-success" : "form-feedback feedback-error";
            AppointmentFeedback.Attributes["role"] = success ? "status" : "alert";
            AppointmentFeedback.Controls.Clear();
            AppointmentFeedback.Controls.Add(new LiteralControl(Server.HtmlEncode(text)));
        }
    }
}
