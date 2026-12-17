using System;
using System.Globalization;

namespace clinic_management_web
{
    public static class SouthAfricanIdentityValidator
    {
        public static bool IsValid(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber) || idNumber.Length != 13)
            {
                return false;
            }

            for (var index = 0; index < idNumber.Length; index++)
            {
                if (idNumber[index] < '0' || idNumber[index] > '9')
                {
                    return false;
                }
            }

            DateTime birthDate;
            if (!DateTime.TryParseExact(idNumber.Substring(0, 6), "yyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out birthDate))
            {
                return false;
            }

            if (idNumber[10] != '0' && idNumber[10] != '1')
            {
                return false;
            }

            var sum = 0;
            var shouldDouble = true;
            for (var index = idNumber.Length - 2; index >= 0; index--)
            {
                var digit = idNumber[index] - '0';
                if (shouldDouble)
                {
                    digit *= 2;
                    if (digit > 9)
                    {
                        digit -= 9;
                    }
                }

                sum += digit;
                shouldDouble = !shouldDouble;
            }

            return (10 - (sum % 10)) % 10 == idNumber[12] - '0';
        }

        public static DateTime? GetDateOfBirth(string idNumber)
        {
            if (!IsValid(idNumber))
                return null;
            var today = DateTime.Today;
            int year = (today.Year / 100) * 100 + int.Parse(idNumber.Substring(0, 2), CultureInfo.InvariantCulture);
            int month = int.Parse(idNumber.Substring(2, 2), CultureInfo.InvariantCulture);
            int day = int.Parse(idNumber.Substring(4, 2), CultureInfo.InvariantCulture);
            if (year > today.Year || (year == today.Year && (month > today.Month || month == today.Month && day > today.Day)))
                year -= 100;
            return new DateTime(year, month, day);
        }

        public static string GetGender(string idNumber)
        {
            return IsValid(idNumber) ? (idNumber[6] >= '5' ? "Male" : "Female") : null;
        }

        public static DateTime ConfirmDateOfBirth(string idNumber, string entered)
        {
            var suggested = GetDateOfBirth(idNumber);
            if (!suggested.HasValue)
                throw new Accounts.AccountProblem("Enter a valid South African ID.");
            if (string.IsNullOrWhiteSpace(entered))
                return suggested.Value;
            DateTime date;
            if (!DateTime.TryParseExact(entered, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                throw new Accounts.AccountProblem("Enter a valid date of birth.");
            if (date > DateTime.Today)
                throw new Accounts.AccountProblem("Date of birth cannot be in the future.");
            if (date.ToString("yyMMdd", CultureInfo.InvariantCulture) != idNumber.Substring(0, 6))
                throw new Accounts.AccountProblem("Date of birth must match your ID.");
            return date;
        }

        public static int? GetAge(string idNumber)
        {
            var birthDate = GetDateOfBirth(idNumber);
            if (!birthDate.HasValue)
                return null;
            var today = DateTime.Today;
            int age = today.Year - birthDate.Value.Year;
            if (birthDate.Value > today.AddYears(-age))
                age--;
            return age;
        }
    }
}
