using System;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace clinic_management_web
{
    public class PortalReadOnly : Page
    {
        protected Literal ViewHeading, ViewIntroduction, DetailHeading;
        protected Panel ViewNotice, ViewFilters, DateFilters;
        protected TextBox ViewSearch, FromDate, UntilDate;
        protected Button FilterView;
        protected GridView ViewGrid, DetailGrid;
        private CurrentUser UserAccount
        {
            get
            {
                return AuthenticationService.CurrentUser;
            }
        }

        private string Mode
        {
            get
            {
                return Convert.ToString(RouteData.Values["view"] ?? Request.QueryString["view"] ?? "tasks");
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) == null)
                return;
            if (Request.HttpMethod == "POST" && Request.Form["ctl00$MainContent$FilterView"] == null)
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                ViewFilters.Visible = false;
                ViewGrid.Visible = false;
                ViewHeading.Text = "Access restricted";
                ViewIntroduction.Text = "Only supported read-only filters can be submitted on this page.";
                return;
            }

            if (!IsPostBack)
            {
                FromDate.Text = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
                UntilDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
                BindView();
            }
        }

        protected void FilterView_Click(object sender, EventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) != null)
                BindView();
        }

        private void BindView()
        {
            try
            {
                DateFilters.Visible = Mode == "reports";
                ViewFilters.Visible = Mode == "reports" || Mode == "patients" || Mode == "accounts" || Mode == "tasks";
                switch (Mode)
                {
                    case "patients":
                        ViewHeading.Text = "Patient lookup";
                        ViewIntroduction.Text = "Find an existing patient by name or patient number. Visit reception to register or update a record.";
                        ViewGrid.DataSource = PortalRepository.Patients(UserAccount, ViewSearch.Text);
                        break;
                    case "tasks":
                        ViewHeading.Text = "Staff tasks";
                        ViewIntroduction.Text = "Review assigned work, due dates and progress. Task updates are handled at the clinic.";
                        ViewGrid.DataSource = PortalRepository.Tasks(UserAccount, ViewSearch.Text);
                        break;
                    case "staff":
                        ViewHeading.Text = "Staff overview";
                        ViewGrid.DataSource = PortalRepository.StaffDirectory(UserAccount);
                        break;
                    case "accounts":
                        ViewHeading.Text = "Account overview";
                        ViewIntroduction.Text = "Review staff roles, activation and login status. Account changes are handled at the clinic.";
                        ViewGrid.DataSource = PortalRepository.Accounts(UserAccount, ViewSearch.Text);
                        break;
                    case "security":
                        ViewHeading.Text = "Security overview";
                        ViewIntroduction.Text = "Recent website authentication outcomes. No credentials or clinical details are shown.";
                        ViewGrid.DataSource = PortalRepository.SecurityEvents(UserAccount);
                        break;
                    case "system":
                        WebsitePermissions.Demand(UserAccount, WebsitePermission.SystemStatus);
                        ViewHeading.Text = "System status";
                        ViewIntroduction.Text = Server.HtmlEncode("Application available · Environment: " + ConfigurationManager.AppSettings["ClinicEnvironment"] + " · Version " + typeof(PortalReadOnly).Assembly.GetName().Version + " · Message delivery status is shown below.");
                        ViewGrid.DataSource = PortalRepository.NotificationHealth(UserAccount);
                        break;
                    case "reports":
                        DateTime from, until;
                        if (!AppointmentStore.TryParseDate(FromDate.Text, out from) || !AppointmentStore.TryParseDate(UntilDate.Text, out until))
                            throw new ArgumentException("Choose valid start and end dates.");
                        ViewHeading.Text = "Operational reports";
                        ViewIntroduction.Text = "Review appointment totals for the selected dates.";
                        ViewGrid.DataSource = PortalRepository.DailyReport(UserAccount, from, until);
                        DetailHeading.Text = "Doctor workload";
                        DetailGrid.DataSource = PortalRepository.WorkloadReport(UserAccount, from, until);
                        DetailGrid.DataBind();
                        break;
                    case "clinical":
                        WebsitePermissions.Demand(UserAccount, WebsitePermission.AssignedClinicalHistory);
                        int id;
                        if (!int.TryParse(Request.QueryString["appointment"], out id) || AppointmentStore.GetAppointment(UserAccount, id.ToString()) == null)
                            throw new UnauthorizedAccessException();
                        ViewHeading.Text = "Consultation history";
                        ViewIntroduction.Text = "Read-only records for your assigned appointment. Clinical records are updated at the clinic.";
                        ViewGrid.DataSource = PortalRepository.Consultations(UserAccount, id);
                        DetailHeading.Text = "Prescription history";
                        DetailGrid.DataSource = PortalRepository.Prescriptions(UserAccount, id);
                        DetailGrid.DataBind();
                        break;
                    case "requests":
                        WebsitePermissions.Demand(UserAccount, WebsitePermission.PatientRequestSummaries);
                        ViewHeading.Text = "Patient requests";
                        ViewIntroduction.Text = "Review patient action requests and their current status. Decisions are recorded at the clinic.";
                        ViewGrid.DataSource = PortalRepository.PatientRequests(UserAccount);
                        break;
                    default:
                        throw new UnauthorizedAccessException();
                }

                ViewGrid.DataBind();
            }
            catch (UnauthorizedAccessException)
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                ViewFilters.Visible = false;
                ViewGrid.Visible = false;
                DetailGrid.Visible = false;
                ViewHeading.Text = "Access restricted";
                ViewIntroduction.Text = "This information is not available for your website role.";
            }
            catch (ArgumentException ex)
            {
                Notice(ex.Message);
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "PortalReadOnly.BindView");
                Notice(ErrorLogger.GetUserMessage(ex));
            }
        }

        private void Notice(string text)
        {
            ViewNotice.Visible = true;
            ViewNotice.CssClass = "form-feedback feedback-error";
            ViewNotice.Attributes["role"] = "alert";
            ViewNotice.Controls.Clear();
            ViewNotice.Controls.Add(new LiteralControl(Server.HtmlEncode(text)));
        }
    }
}
