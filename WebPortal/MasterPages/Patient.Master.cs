using System;
using System.Web.UI;

namespace clinic_management_web.MasterPages
{
    public partial class PatientMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            var user = AuthenticationService.RequireAuthenticated(Page);
            if (user == null)
            {
                return;
            }

            if (user.Role != UserRole.Patient)
            {
                Response.Redirect(ResolveUrl("~/portal"), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            PatientNameLiteral.Text = Server.HtmlEncode(user.DisplayName);
        }

        protected void LogoutButton_Click(object sender, EventArgs e)
        {
            AuthenticationService.SignOut();
            Response.Redirect(ResolveUrl("~/Default.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
