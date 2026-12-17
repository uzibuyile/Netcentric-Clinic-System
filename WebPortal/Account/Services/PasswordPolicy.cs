using System;

namespace clinic_management_web
{
    public static class PasswordPolicy
    {
        public static bool MeetsRequirements(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 128)
            {
                return false;
            }

            var hasLower = false;
            var hasUpper = false;
            var hasNumber = false;
            foreach (var character in password)
            {
                if (char.IsLower(character))
                {
                    hasLower = true;
                }
                else if (char.IsUpper(character))
                {
                    hasUpper = true;
                }
                else if (char.IsDigit(character))
                {
                    hasNumber = true;
                }
            }

            return hasLower && hasUpper && hasNumber;
        }
    }
}
