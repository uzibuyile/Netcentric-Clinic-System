using System;
using System.Web.UI;
using clinic_management_web.Core.Services;

namespace clinic_management_web
{
    public partial class Services : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            var catalogue = new ClinicServiceCatalog().GetPublicServices();
            ServicesEmptyPanel.Visible = catalogue.Services == null || catalogue.Services.Count == 0;
            ServicesRepeater.Visible = !ServicesEmptyPanel.Visible;
            if (!ServicesEmptyPanel.Visible)
            {
                ServicesRepeater.DataSource = catalogue.Services;
                ServicesRepeater.DataBind();
            }

            if (catalogue.IsFallback)
            {
                ServicesStatusLiteral.Text = "<p class=\"services-status\">The service catalogue is unavailable. Contact the clinic for service details.</p>";
            }
        }
    }
}
