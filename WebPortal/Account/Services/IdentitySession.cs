using System;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNet.Identity;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Microsoft.Owin.Extensions;
using Owin;

[assembly: OwinStartup(typeof(clinic_management_web.Accounts.AccountStartup))]
namespace clinic_management_web.Accounts
{
    public sealed class AccountStartup
    {
        public void Configuration(IAppBuilder app)
        {
            app.UseCookieAuthentication(new CookieAuthenticationOptions { AuthenticationType = DefaultAuthenticationTypes.ApplicationCookie, CookieName = "RHC.Identity", CookieHttpOnly = true, CookieSameSite = Microsoft.Owin.SameSiteMode.Lax, CookieSecure = CookieSecureOption.SameAsRequest, LoginPath = new PathString("/sign-in"), ExpireTimeSpan = TimeSpan.FromMinutes(20), SlidingExpiration = true, Provider = new CookieAuthenticationProvider { OnValidateIdentity = Validate } });
            app.UseStageMarker(Owin.PipelineStage.Authenticate);
        }

        private static Task Validate(CookieValidateIdentityContext context)
        {
            bool valid = false;
            try
            {
                long id, person;
                UserRole role;
                if (long.TryParse(context.Identity.GetUserId(), out id) && long.TryParse(Value(context.Identity, "PersonId"), out person) && Enum.TryParse(Value(context.Identity, "Workspace"), out role))
                    valid = AccountStore.IsEligible(new CurrentUser { AccountId = id, PersonId = person, Role = role, Id = Value(context.Identity, "ProfileId"), SecurityStamp = Value(context.Identity, Constants.DefaultSecurityStampClaimType) });
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Account.IdentityValidation");
            }

            if (!valid)
            {
                context.RejectIdentity();
                context.OwinContext.Authentication.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
            }

            return Task.FromResult(0);
        }

        internal static string Value(ClaimsIdentity identity, string claim)
        {
            var value = identity.FindFirst(claim);
            return value == null ? null : value.Value;
        }
    }

    public static class IdentitySession
    {
        public static void SignIn(CurrentUser workspace)
        {
            using (var manager = new AccountUserManager(new IdentityAccountStore()))
            {
                var securityUser = manager.FindByIdAsync(workspace.AccountId).GetAwaiter().GetResult();
                if (securityUser == null || securityUser.SecurityStamp != workspace.SecurityStamp)
                    throw new UnauthorizedAccessException("The account changed. Sign in again.");
                var identity = manager.CreateIdentityAsync(securityUser, DefaultAuthenticationTypes.ApplicationCookie).GetAwaiter().GetResult();
                identity.AddClaim(new Claim(ClaimTypes.Role, workspace.Role.ToString()));
                identity.AddClaim(new Claim("Workspace", workspace.Role.ToString()));
                identity.AddClaim(new Claim("ProfileId", workspace.Id));
                identity.AddClaim(new Claim("PersonId", workspace.PersonId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                HttpContext.Current.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = false }, identity);
            }
        }

        public static bool Matches(CurrentUser user)
        {
            var identity = HttpContext.Current.GetOwinContext().Authentication.User.Identity as ClaimsIdentity;
            return identity != null && identity.IsAuthenticated && identity.GetUserId() == user.AccountId.ToString(System.Globalization.CultureInfo.InvariantCulture) && AccountStartup.Value(identity, "Workspace") == user.Role.ToString() && AccountStartup.Value(identity, "ProfileId") == user.Id;
        }

        public static void SignOut()
        {
            HttpContext.Current.GetOwinContext().Authentication.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
        }
    }
}
