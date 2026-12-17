using System;
using System.Configuration;
using System.Web;
using System.Web.UI;

namespace clinic_management_web
{
    public static class DevelopmentOtpConsole
    {
        // This deliberately never writes a token to server logs or persistent files.
        public static bool CanDisplay(string code, string channel)
        {
            if (!string.Equals(ConfigurationManager.AppSettings["ClinicEnvironment"], "Development", StringComparison.Ordinal) || (channel != "Phone" && channel != "Email") || ConfigurationManager.AppSettings[channel == "Phone" ? "PhoneOtpDevelopmentMode" : "OtpDevelopmentMode"] != "true" || code == null || code.Length != 6)
                return false;
            foreach (var digit in code)
                if (digit < '0' || digit > '9')
                    return false;
            return true;
        }

        public static void Render(Page page, string code, string channel)
        {
            if (page == null || !CanDisplay(code, channel))
                return;
            var content = page.Master == null ? null : page.Master.FindControl("MainContent");
            var target = content == null ? null : content.FindControl("Destination") as System.Web.UI.WebControls.Literal;
            if (target == null)
                return;
            target.EnableViewState = false;
            target.Text += "<span class=\"development-otp\"><span>Development verification code</span><strong>" + HttpUtility.HtmlEncode(code) + "</strong><span>Expires in 5 minutes.</span></span>";
        }
    }
}
