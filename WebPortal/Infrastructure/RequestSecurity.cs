using System;
using System.Security.Cryptography;
using System.Web;
using System.Web.UI;

namespace clinic_management_web
{
    public static class RequestSecurity
    {
        private const string TokenKey = "Clinic.CsrfToken";
        public static void Attach(Page page)
        {
            if (page == null || page.Session == null)
                return;
            page.PreLoad += delegate
            {
                if (string.Equals(page.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    var expected = page.Session[TokenKey] as string;
                    var supplied = page.Request.Form["__ClinicCsrf"];
                    if (string.IsNullOrEmpty(expected) || !FixedEquals(expected, supplied))
                        throw new HttpException(403, "Your form session expired. Reload the page and try again.");
                }
            };
            page.PreRender += delegate
            {
                var token = page.Session[TokenKey] as string;
                if (token == null)
                {
                    var bytes = new byte[32];
                    using (var random = RandomNumberGenerator.Create())
                        random.GetBytes(bytes);
                    token = Convert.ToBase64String(bytes);
                    page.Session[TokenKey] = token;
                }

                page.ClientScript.RegisterHiddenField("__ClinicCsrf", token);
                page.Response.Cache.SetCacheability(HttpCacheability.NoCache);
                page.Response.Cache.SetNoStore();
            };
        }

        private static bool FixedEquals(string expected, string supplied)
        {
            if (supplied == null || expected.Length != supplied.Length)
                return false;
            var diff = 0;
            for (var i = 0; i < expected.Length; i++)
                diff |= expected[i] ^ supplied[i];
            return diff == 0;
        }
    }
}
