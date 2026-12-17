using clinic_management_web.Accounts;

namespace clinic_management_web
{
    public static class AccountSecurity
    {
        public static string GetStamp(CurrentUser user)
        {
            var a = AccountStore.Get(user.AccountId);
            return a == null ? null : a.Stamp.ToString("D");
        }

        public static bool StampMatches(CurrentUser user)
        {
            return AccountStore.IsEligible(user);
        }

        public static bool RequiresPasswordChange(CurrentUser user)
        {
            var a = user == null ? null : AccountStore.Get(user.AccountId);
            return a != null && a.Reset;
        }
    }
}
