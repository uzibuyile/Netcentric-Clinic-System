using System;
using System.Web.UI;

namespace clinic_management_web
{
    public class AccessRestrictedPage : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.StatusCode = 403;
            Response.StatusDescription = "Forbidden";
            Response.TrySkipIisCustomErrors = true;
            Response.Cache.SetNoStore();
        }
    }
}
