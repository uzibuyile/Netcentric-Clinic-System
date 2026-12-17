using System;
using System.Web.UI;

namespace clinic_management_web
{
    public partial class PageNotFound : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.StatusCode = 404;
            Response.StatusDescription = "Not Found";
            Response.TrySkipIisCustomErrors = true;
        }
    }
}
