using System;
using System.Web.UI;

namespace clinic_management_web
{
    public partial class GenericErrorPage : Page
    {
        protected System.Web.UI.WebControls.Literal FailureReason;
        protected void Page_Load(object sender, EventArgs e)
        {
            FailureReason.Text = Server.HtmlEncode(Session["Clinic.LastFailureText"] as string ?? "No page error was recorded.");
            Session.Remove("Clinic.LastFailureText");
        }
    }
}
