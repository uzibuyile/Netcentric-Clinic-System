using System;
using System.Web.UI;

namespace clinic_management_web
{
    public class ContactReceivedPage : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            var accepted = Session["Contact.AcceptedAtUtc"];
            if (!(accepted is DateTime) || (DateTime)accepted < DateTime.UtcNow.AddMinutes(-30))
            {
                Response.Redirect(ResolveUrl("~/Contact.aspx"), false);
                Context.ApplicationInstance.CompleteRequest();
            }

            Response.Cache.SetNoStore();
        }
    }
}
