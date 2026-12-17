using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using System.Web.SessionState;
using System.Web.UI;

namespace clinic_management_web
{
    public class Global : HttpApplication
    {
        void Application_Start(object sender, EventArgs e)
        {
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            HostedNotificationWorker.Start();
        }

        void Application_PreRequestHandlerExecute(object sender, EventArgs e)
        {
            RequestSecurity.Attach(Context.Handler as Page);
        }

        void Application_BeginRequest(object sender, EventArgs e)
        {
            if (System.Configuration.ConfigurationManager.AppSettings["ClinicEnvironment"] == "Production" && !Request.IsSecureConnection)
            {
                var secureUrl = new UriBuilder(Request.Url)
                {
                    Scheme = Uri.UriSchemeHttps,
                    Port = -1
                };
                Response.Redirect(secureUrl.Uri.AbsoluteUri, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (Request.IsSecureConnection)
                Response.Headers["Strict-Transport-Security"] = "max-age=31536000";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["X-Frame-Options"] = "DENY";
            Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        }

        void Application_Error(object sender, EventArgs e)
        {
            var exception = Server.GetLastError();
            var httpError = exception as HttpException;
            if (httpError != null && httpError.GetHttpCode() == 403)
            {
                Server.ClearError();
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                Response.ContentType = "text/html";
                Response.Write("<!doctype html><html lang=\"en\"><meta name=\"viewport\" content=\"width=device-width\"><title>Form session expired | Reservoir Hills Clinic</title><body><main><h1>Your form session expired</h1><p>Reload the page and submit your form again.</p><a href=\"/sign-in\">Return to sign in</a></main></body></html>");
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ErrorLogger.Log(exception, Request != null && Request.Url != null ? Request.Url.AbsolutePath : null);
            try
            {
                if (Context.Session != null)
                    Context.Session["Clinic.LastFailureText"] = ErrorLogger.GetUserMessage(exception);
            }
            catch (HttpException)
            {
            }

            // Never expose framework exception output to a patient or staff
            // member. Individual pages retain their own helpful validation
            // messages; unexpected failures end at the dedicated error page.
            if (Request != null && !Request.Path.EndsWith("/Error.aspx", StringComparison.OrdinalIgnoreCase))
            {
                Server.ClearError();
                Response.Redirect(VirtualPathUtility.ToAbsolute(httpError != null && httpError.GetHttpCode() == 404 ? "~/NotFound.aspx" : "~/Error.aspx"), false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }
    }
}
