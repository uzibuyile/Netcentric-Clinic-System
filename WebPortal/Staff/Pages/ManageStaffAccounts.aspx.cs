using System;
using System.Web.UI;

namespace clinic_management_web
{
    public partial class ManageStaffAccounts : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (AuthenticationService.RequireAuthenticated(this) == null)
                return;
            if (Request.HttpMethod == "POST")
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                return;
            }

            Response.Redirect(ResolveUrl("~/system/accounts"), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
