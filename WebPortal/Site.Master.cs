using System;
using System.Web.UI;

namespace clinic_management_web
{
    public partial class SiteMaster : MasterPage
    {
        protected System.Web.UI.WebControls.Panel AuthBranding;
        protected System.Web.UI.WebControls.Literal AccountNavigation;
        protected void Page_Load(object sender, EventArgs e)
        {
            var privateAccount = Page is AccountPages.Manage || Page is AccountPages.ManagePassword || Page is AccountPages.ChangeEmail || Page is AccountPages.ManageLogins;
            AuthBranding.Visible = Page is Accounts.AccountPage && !privateAccount;
            SiteNav.Visible = !(Page is Accounts.AccountPage) || privateAccount;
            if (privateAccount && !(Page is AccountPages.Manage))
                AccountNavigation.Text = "<nav class=\"account-subnav\" aria-label=\"Account navigation\"><a href=\"" + ResolveUrl("~/account") + "\">← My account</a><a href=\"" + ResolveUrl("~/portal") + "\">Dashboard</a></nav>";
            if (Page is Accounts.AccountPage && !privateAccount)
            {
                SiteNav.Visible = false;
                return;
            }

            var user = AuthenticationService.CurrentUser;
            var isAuthenticated = user != null;
            var isPatientUser = isAuthenticated && user.Role == UserRole.Patient;
            var isStaffUser = isAuthenticated && user.Role != UserRole.Patient;
            HomeNav.Visible = !isAuthenticated;
            AboutNav.Visible = !isAuthenticated;
            ContactNav.Visible = !isAuthenticated;
            LoginNav.Visible = !isAuthenticated;
            SignUpNav.Visible = !isAuthenticated;
            FaqNav.Visible = !isAuthenticated;
            BookAppointmentNav.Visible = !isAuthenticated;
            DashboardNav.Visible = isAuthenticated;
            AppointmentsNav.Visible = isPatientUser;
            AccountNav.Visible = isAuthenticated;
            LogoutNav.Visible = isAuthenticated;
            StaffToolsNav.Visible = isStaffUser;
            if (isStaffUser)
            {
                var canManageAppointments = AuthenticationService.CanManageAppointments(user);
                var canManageStaffTasks = AuthenticationService.CanManageStaffTasks(user);
                BookForPatientMenuItem.Visible = canManageAppointments;
                ManagePatientsMenuItem.Visible = WebsitePermissions.Allows(user, WebsitePermission.PatientLookup);
                StaffAccountsMenuItem.Visible = WebsitePermissions.Allows(user, WebsitePermission.AccountOverview);
                StaffTasksMenuItem.Visible = WebsitePermissions.Allows(user, WebsitePermission.AssignedTasks) || WebsitePermissions.Allows(user, WebsitePermission.ManagedTasks);
                StaffAppointmentsMenuItem.Visible = WebsitePermissions.Allows(user, WebsitePermission.AppointmentSchedule) || WebsitePermissions.Allows(user, WebsitePermission.AssignedAppointments);
                StaffTasksMenuItemLabel.Text = WebsitePermissions.Allows(user, WebsitePermission.ManagedTasks) ? "Task progress" : "My Tasks";
                switch (user.Role)
                {
                    case UserRole.Doctor:
                        StaffToolsLabel.Text = "My Work";
                        StaffAppointmentsMenuItemLabel.Text = "My Assigned Appointments";
                        break;
                    case UserRole.Receptionist:
                        StaffToolsLabel.Text = "Front Desk";
                        StaffAppointmentsMenuItemLabel.Text = "Manage Appointments";
                        break;
                    case UserRole.HospitalAdmin:
                    case UserRole.SystemAdmin:
                        StaffToolsLabel.Text = "Administration";
                        StaffAppointmentsMenuItemLabel.Text = "Appointment Records";
                        break;
                }
            }

            if (isAuthenticated)
            {
                var roleLabel = user.Role == UserRole.SystemAdmin ? "System Administrator" : user.Role == UserRole.HospitalAdmin ? "Hospital Administrator" : user.Role.ToString();
                CurrentUserLiteral.Text = Server.HtmlEncode(string.Format("{0} ({1})", user.DisplayName, roleLabel));
            }
        }

        protected void LogoutButton_Click(object sender, EventArgs e)
        {
            AuthenticationService.SignOut();
            Response.Redirect(ResolveUrl("~/Default.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (Page is Accounts.AccountPage || Response.IsRequestBeingRedirected)
            {
                return;
            }

            var message = AuthenticationService.ConsumeFlashMessage();
            if (message == null)
            {
                return;
            }

            GlobalStatusMessage.CssClass = message.IsSuccess ? "form-feedback auth-feedback auth-feedback-success" : "form-feedback auth-feedback auth-feedback-error";
            GlobalStatusMessage.Attributes["role"] = message.IsSuccess ? "status" : "alert";
            GlobalStatusMessage.Attributes["aria-live"] = message.IsSuccess ? "polite" : "assertive";
            GlobalStatusMessage.Controls.Clear();
            GlobalStatusMessage.Controls.Add(new LiteralControl(Server.HtmlEncode(message.Message)));
            GlobalStatusMessage.Visible = true;
        }
    }
}
