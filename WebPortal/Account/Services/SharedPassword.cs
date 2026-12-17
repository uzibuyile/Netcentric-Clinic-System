using System;
using System.Security.Cryptography;

namespace clinic_management_web.Accounts
{
    // This format is deliberately independent of ASP.NET and can be used by the desktop client.
    public static class SharedPassword
    {
        public const string Scheme = "PBKDF2-SHA256-v1";
        public const int Iterations = 600000;
        public static string Hash(string password)
        {
            if (!PasswordPolicy.MeetsRequirements(password))
                throw new ArgumentException("Use 8–128 characters, including an uppercase letter, a lowercase letter and a number.");
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return Iterations + "." + Convert.ToBase64String(salt) + "." + Convert.ToBase64String(kdf.GetBytes(32));
        }

        public static bool Verify(string password, string hash, string scheme)
        {
            if (scheme != Scheme || password == null || password.Length > 128 || hash == null)
                return false;
            try
            {
                var parts = hash.Split('.');
                int iterations;
                if (parts.Length != 3 || !int.TryParse(parts[0], out iterations) || iterations < Iterations || iterations > 2000000)
                    return false;
                var salt = Convert.FromBase64String(parts[1]);
                var expected = Convert.FromBase64String(parts[2]);
                if (salt.Length != 16 || expected.Length != 32)
                    return false;
                using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                    return Equal(expected, kdf.GetBytes(32));
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static bool Equal(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;
            var difference = 0;
            for (int i = 0; i < left.Length; i++)
                difference |= left[i] ^ right[i];
            return difference == 0;
        }
    }
}
