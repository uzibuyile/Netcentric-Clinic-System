using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace clinic_management_web
{
    public partial class Dashboard : Page
    {
        protected PlaceHolder RoleDashboard;
        protected void Page_Load(object sender, EventArgs e)
        {
            var user = AuthenticationService.RequireAuthenticated(this);
            if (user == null)
                return;
            try
            {
                Add("<p class=\"portal-role\">" + Server.HtmlEncode(RoleDisplayName(user.Role)) + "</p><h1>Welcome, " + Server.HtmlEncode(user.DisplayName) + "</h1><p>Review your clinic information and choose your next action.</p>");
                var links = new System.Text.StringBuilder("<div class=\"portal-actions\">");
                Link(links, user, WebsitePermission.OwnProfile, "account", "My account");
                Link(links, user, WebsitePermission.OwnAppointments, "appointments/book", "Book an appointment");
                Link(links, user, WebsitePermission.OwnAppointments, "appointments", "My appointments");
                Link(links, user, WebsitePermission.AppointmentSchedule, "appointments", "Appointment schedule");
                Link(links, user, WebsitePermission.AssignedAppointments, "appointments", "My assigned appointments");
                Link(links, user, WebsitePermission.PatientLookup, "records/patients", "Patient lookup");
                Link(links, user, WebsitePermission.AssignedTasks, "tasks", "My tasks");
                Link(links, user, WebsitePermission.ManagedTasks, "tasks", "Task progress");
                Link(links, user, WebsitePermission.StaffDirectory, "staff/directory", "Staff overview");
                Link(links, user, WebsitePermission.OperationalReports, "reports", "Operational reports");
                Link(links, user, WebsitePermission.PatientRequestSummaries, "requests", "Patient requests");
                Link(links, user, WebsitePermission.AccountOverview, "system/accounts", "Account overview");
                Link(links, user, WebsitePermission.SecurityOverview, "system/security", "Security events");
                Link(links, user, WebsitePermission.SystemStatus, "system/status", "System status");
                links.Append("</div>");
                Add(links.ToString());
                if (user.Role == UserRole.SystemAdmin)
                {
                    Add("<h2>Account overview</h2>");
                    Grid(PortalRepository.Accounts(user, ""));
                    Add("<h2>Recent security events</h2>");
                    Grid(PortalRepository.SecurityEvents(user));
                    return;
                }

                var appointments = AppointmentStore.GetAppointments(user);
                var today = SchedulingPolicy.ClinicNow.Date;
                var now = SchedulingPolicy.ClinicNow;
                Add("<div class=\"portal-stats\">");
                Stat(appointments.Count(a => a.AppointmentDate.Date == today), "Appointments today", "Today");
                Stat(appointments.Count(a => a.ScheduledStart > now && a.Status != "Cancelled" && a.Status != "Completed" && a.Status != "Missed"), "Upcoming", "Upcoming");
                Stat(appointments.Count(a => a.Status == "Completed"), "Completed", "Completed");
                Stat(appointments.Count(a => a.Status == "Cancelled"), "Cancelled", "Cancelled");
                Add("</div>");
                Add("<h2>" + (user.Role == UserRole.Doctor ? "Your assigned schedule" : "Upcoming appointments") + "</h2>");
                var schedule = appointments.Where(a => a.ScheduledStart > SchedulingPolicy.ClinicNow && a.Status == "Booked").OrderBy(a => a.ScheduledStart).Take(10).Select(a => new { Date = a.AppointmentDate.ToString("dd MMM yyyy"), Time = a.AppointmentTime.ToString("hh\\:mm"), Doctor = a.DoctorName, Patient = a.PatientName, Status = a.Status }).ToList();
                Grid(schedule);
                if (WebsitePermissions.Allows(user, WebsitePermission.AssignedTasks) || WebsitePermissions.Allows(user, WebsitePermission.ManagedTasks))
                {
                    Add("<h2>Task overview</h2>");
                    Grid(PortalRepository.Tasks(user, ""));
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Dashboard.Load");
                Add("<div class=\"form-feedback feedback-error\" role=\"alert\">" + Server.HtmlEncode(ErrorLogger.GetUserMessage(ex)) + "</div>");
            }
        }

        private void Stat(int count, string label, string filter)
        {
            var url = ResolveUrl("~/appointments?filter=" + filter);
            Add("<a class=\"portal-stat-link\" href=\"" + Server.HtmlEncode(url) + "\" aria-label=\"" + Server.HtmlEncode(label + ": " + count + ". View appointments") + "\"><strong>" + count + "</strong><span>" + Server.HtmlEncode(label) + "</span><span class=\"stat-action\">View appointments →</span></a>");
        }

        private void Add(string html)
        {
            RoleDashboard.Controls.Add(new LiteralControl(html));
        }

        private void Grid(object source)
        {
            Add("<div class=\"table-responsive\">");
            var grid = new GridView
            {
                AutoGenerateColumns = true,
                CssClass = "table appointment-table",
                EmptyDataText = "No records to show.",
                GridLines = GridLines.None,
                DataSource = source
            };
            RoleDashboard.Controls.Add(grid);
            grid.DataBind();
            Add("</div>");
        }

        private void Link(System.Text.StringBuilder html, CurrentUser user, WebsitePermission permission, string url, string label)
        {
            if (WebsitePermissions.Allows(user, permission))
                html.Append("<a class=\"btn btn-outline-primary\" href=\"").Append(ResolveUrl("~/" + url)).Append("\">").Append(Server.HtmlEncode(label)).Append("</a>");
        }

        private static string RoleDisplayName(UserRole role)
        {
            switch (role)
            {
                case UserRole.HospitalAdmin:
                    return "Hospital Administrator";
                case UserRole.SystemAdmin:
                    return "System Administrator";
                default:
                    return role.ToString();
            }
        }
    }
}
