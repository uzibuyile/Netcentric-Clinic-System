using System;
using System.Web;
using System.Web.UI;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public static class AuthenticationService
    {
        private const string CurrentUserKey = "ClinicManagement.CurrentUser";
        private const string ReturnUrlKey = "ClinicManagement.ReturnUrl";
        private const string FlashMessageKey = "ClinicManagement.AuthFlashMessage";
        public static CurrentUser CurrentUser
        {
            get
            {
                var context = HttpContext.Current;
                if (context == null || context.Session == null)
                    return null;
                var user = context.Session[CurrentUserKey] as CurrentUser;
                return user != null && context.Request.Cookies["RHC.SessionBinding"] != null && user.BrowserBinding == context.Request.Cookies["RHC.SessionBinding"].Value && Accounts.IdentitySession.Matches(user) ? user : null;
            }
        }

        public static void SignIn(CurrentUser user)
        {
            if (user == null || HttpContext.Current == null || HttpContext.Current.Session == null)
            {
                return;
            }

            user.SignedInAtUtc = DateTime.UtcNow;
            if (!Accounts.AccountStore.IsEligible(user))
                throw new UnauthorizedAccessException("This workspace is unavailable.");
            Accounts.IdentitySession.SignIn(user);
            var binding = new byte[32];
            using (var random = System.Security.Cryptography.RandomNumberGenerator.Create())
                random.GetBytes(binding);
            user.BrowserBinding = Convert.ToBase64String(binding);
            HttpContext.Current.Response.Cookies.Set(new HttpCookie("RHC.SessionBinding", user.BrowserBinding) { HttpOnly = true, Secure = HttpContext.Current.Request.IsSecureConnection, SameSite = SameSiteMode.Lax, Path = "/" });
            HttpContext.Current.Session[CurrentUserKey] = user;
        }

        public static void SignOut(bool preserveAnonymousSession = false)
        {
            if (HttpContext.Current != null && HttpContext.Current.Session != null)
            {
                Accounts.IdentitySession.SignOut();
                HttpContext.Current.Session.Clear();
                // A password-change redirect may retain only its new one-shot
                // feedback after Clear; all authentication state is still removed.
                if (!preserveAnonymousSession)
                    HttpContext.Current.Session.Abandon();
                HttpContext.Current.Response.Cookies.Set(new HttpCookie("RHC.SessionBinding", string.Empty) { Expires = DateTime.UtcNow.AddDays(-1), HttpOnly = true, Secure = HttpContext.Current.Request.IsSecureConnection, SameSite = SameSiteMode.Lax, Path = "/" });
            }
        }

        public static CurrentUser RequireAuthenticated(Page page)
        {
            var user = CurrentUser;
            if (user != null && IsStillActive(user))
            {
                return user;
            }

            if (user != null)
            {
                SignOut();
            }

            RememberReturnUrl(page, page.Request.RawUrl);
            page.Response.Redirect(page.ResolveUrl("~/sign-in"), false);
            HttpContext.Current.ApplicationInstance.CompleteRequest();
            return null;
        }

        public static void RememberReturnUrl(Page page, string returnUrl)
        {
            if (page == null || page.Session == null || !IsSafeLocalReturnUrl(returnUrl))
            {
                return;
            }

            page.Session[ReturnUrlKey] = returnUrl;
        }

        public static bool IsStillActive(CurrentUser user)
        {
            return Accounts.AccountStore.IsEligible(user);
        }

        public static bool IsStaff(CurrentUser user)
        {
            return user != null && user.Role != UserRole.Patient;
        }

        public static bool CanManageAppointments(CurrentUser user)
        {
            return false;
        }

        public static bool CanViewAllAppointments(CurrentUser user)
        {
            return WebsitePermissions.Allows(user, WebsitePermission.AppointmentSchedule);
        }

        public static bool CanViewDoctorActivity(CurrentUser user)
        {
            return WebsitePermissions.Allows(user, WebsitePermission.OperationalReports);
        }

        public static bool CanManagePatients(CurrentUser user)
        {
            return false;
        }

        public static bool CanManageStaffAccounts(CurrentUser user)
        {
            return false;
        }

        public static bool CanManageStaffTasks(CurrentUser user)
        {
            return false;
        }

        public static string GetPostLoginUrl(Page page)
        {
            var current = page.Session[CurrentUserKey] as CurrentUser;
            if (current != null && AccountSecurity.RequiresPasswordChange(current))
                return page.ResolveUrl("~/account");
            var returnUrl = page.Session[ReturnUrlKey] as string;
            page.Session.Remove(ReturnUrlKey);
            return IsSafeLocalReturnUrl(returnUrl) ? returnUrl : page.ResolveUrl("~/portal");
        }

        public static void SetFlashMessage(string message, bool isSuccess)
        {
            if (HttpContext.Current == null || HttpContext.Current.Session == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            HttpContext.Current.Session[FlashMessageKey] = new AuthenticationFlashMessage
            {
                Message = message,
                IsSuccess = isSuccess
            };
        }

        public static AuthenticationFlashMessage ConsumeFlashMessage()
        {
            if (HttpContext.Current == null || HttpContext.Current.Session == null)
            {
                return null;
            }

            var message = HttpContext.Current.Session[FlashMessageKey] as AuthenticationFlashMessage;
            HttpContext.Current.Session.Remove(FlashMessageKey);
            return message;
        }

        private static bool IsSafeLocalReturnUrl(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith("/", StringComparison.Ordinal) || returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.StartsWith("/\\", StringComparison.Ordinal) || returnUrl.IndexOf('\\') >= 0)
            {
                return false;
            }

            Uri parsed;
            return Uri.TryCreate(returnUrl, UriKind.Relative, out parsed);
        }
    }

    public sealed class CurrentUser
    {
        public long AccountId { get; set; }
        public long PersonId { get; set; }
        public string Id { get; set; }
        public string Email { get; set; }
        public string DisplayName { get; set; }
        public UserRole Role { get; set; }
        public DateTime SignedInAtUtc { get; set; }
        public string SecurityStamp { get; set; }
        public string BrowserBinding { get; set; }
    }

    public sealed class AuthenticationFlashMessage
    {
        public string Message { get; set; }
        public bool IsSuccess { get; set; }
    }
}
