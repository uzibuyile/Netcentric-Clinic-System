using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Routing;
using Microsoft.AspNet.FriendlyUrls;

namespace clinic_management_web
{
    public static class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.RouteExistingFiles = true;
            routes.Add("LegacyAccountUrls", new Route("Auth/Pages/{page}", new LegacyAccountRedirect()));
            routes.MapPageRoute("AccountDirectory", "account/", "~/Account/Manage.aspx");
            // Public-facing endpoints stay stable even though Web Forms pages are
            // organised by feature behind the scenes.
            routes.MapPageRoute("Home", "", "~/Default.aspx");
            routes.MapPageRoute("ContactReceived", "contact/received", "~/ContactReceived.aspx");
            routes.MapPageRoute("SignIn", "sign-in", "~/Account/Login.aspx");
            routes.MapPageRoute("Register", "register", "~/Account/Register.aspx");
            routes.MapPageRoute("ActivateAccount", "activate-account", "~/Account/Forgot.aspx", false, new RouteValueDictionary { { "activate", "1" } });
            routes.MapPageRoute("ActivateStaffAccount", "activate-staff-account", "~/Account/Forgot.aspx", false, new RouteValueDictionary { { "activate", "1" } });
            routes.MapPageRoute("ForgotPassword", "forgot-password", "~/Account/Forgot.aspx");
            routes.MapPageRoute("ResetPassword", "reset-password", "~/Account/ResetPassword.aspx");
            routes.MapPageRoute("VerifyEmail", "verify-email", "~/Account/Confirm.aspx");
            routes.MapPageRoute("VerifyPhone", "verify-phone", "~/Account/VerifyPhoneNumber.aspx");
            routes.MapPageRoute("PatientPortal", "portal", "~/Dashboard/Pages/Dashboard.aspx");
            routes.MapPageRoute("Profile", "account", "~/Account/Manage.aspx");
            routes.MapPageRoute("PatientLookup", "records/patients", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "patients" } });
            routes.MapPageRoute("StaffDirectory", "staff/directory", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "staff" } });
            routes.MapPageRoute("StaffTasks", "tasks", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "tasks" } });
            routes.MapPageRoute("OperationalReports", "reports", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "reports" } });
            routes.MapPageRoute("ClinicalHistory", "clinical", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "clinical" } });
            routes.MapPageRoute("AccountOverview", "system/accounts", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "accounts" } });
            routes.MapPageRoute("SecurityOverview", "system/security", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "security" } });
            routes.MapPageRoute("SystemStatus", "system/status", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "system" } });
            routes.MapPageRoute("PatientRequests", "requests", "~/PortalFeatures/ReadOnly.aspx", false, new RouteValueDictionary { { "view", "requests" } });
            routes.MapPageRoute("BookAppointment", "appointments/book", "~/Booking/Pages/BookAppointment.aspx");
            routes.MapPageRoute("ManageAppointments", "appointments", "~/Booking/Pages/ManageAppointments.aspx");
            routes.MapPageRoute("ManageStaffAccounts", "admin/accounts", "~/Staff/Pages/ManageStaffAccounts.aspx");
            routes.MapPageRoute("ManageStaffTasks", "admin/tasks", "~/Staff/Pages/ManageStaffTasks.aspx");
            var settings = new FriendlyUrlSettings();
            settings.AutoRedirectMode = RedirectMode.Permanent;
            routes.EnableFriendlyUrls(settings);
        }
    }
}

namespace clinic_management_web
{
    internal sealed class LegacyAccountRedirect : System.Web.Routing.IRouteHandler
    {
        public System.Web.IHttpHandler GetHttpHandler(System.Web.Routing.RequestContext context)
        {
            string page = Convert.ToString(context.RouteData.Values["page"]).ToLowerInvariant();
            if (page.EndsWith(".aspx"))
                page = page.Substring(0, page.Length - 5);
            string target;
            switch (page)
            {
                case "login":
                    target = "~/sign-in";
                    break;
                case "register":
                    target = "~/register";
                    break;
                case "forgotpassword":
                    target = "~/forgot-password";
                    break;
                case "activateaccount":
                case "activatestaffaccount":
                    target = "~/Account/Forgot.aspx?activate=1";
                    break;
                case "resetpassword":
                    target = "~/Account/ResetPassword.aspx";
                    break;
                case "verifyemail":
                    target = "~/Account/Confirm.aspx";
                    break;
                case "verifyphone":
                    target = "~/Account/VerifyPhoneNumber.aspx";
                    break;
                default:
                    throw new System.Web.HttpException(404, "Account page not found.");
            }

            return new Redirect(target);
        }

        private sealed class Redirect : System.Web.IHttpHandler
        {
            private readonly string target;
            public Redirect(string target)
            {
                this.target = target;
            }

            public bool IsReusable
            {
                get
                {
                    return false;
                }
            }

            public void ProcessRequest(System.Web.HttpContext context)
            {
                context.Response.StatusCode = 303;
                context.Response.RedirectLocation = System.Web.VirtualPathUtility.ToAbsolute(target);
                context.ApplicationInstance.CompleteRequest();
            }
        }
    }
}
