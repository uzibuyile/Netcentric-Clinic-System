using System;
using System.Text;

namespace clinic_management_web
{
    public static class PhoneNumberNormalizer
    {
        // The clinic's existing records use South African numbers in a mixture
        // of 0XXXXXXXXX, 27XXXXXXXXX and +27XXXXXXXXX formats. The original
        // stored value is preserved; this gives the website one comparison key.
        public static string ToSouthAfricanE164(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var digits = new StringBuilder();
            foreach (var character in value)
            {
                if (character >= '0' && character <= '9')
                {
                    digits.Append(character);
                }
                else if (character != '+' && character != ' ' && character != '-' && character != '(' && character != ')')
                {
                    return null;
                }
            }

            var number = digits.ToString();
            if (number.Length == 10 && number.StartsWith("0", StringComparison.Ordinal))
            {
                number = "27" + number.Substring(1);
            }

            return number.Length == 11 && number.StartsWith("27", StringComparison.Ordinal) ? "+" + number : null;
        }

        public static bool IsSouthAfricanMobile(string value)
        {
            var normalised = ToSouthAfricanE164(value);
            if (string.IsNullOrWhiteSpace(normalised) || normalised.Length != 12)
            {
                return false;
            }

            var mobilePrefix = normalised[3];
            return mobilePrefix == '6' || mobilePrefix == '7' || mobilePrefix == '8';
        }
    }
}
