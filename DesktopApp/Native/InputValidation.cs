using System;
using System.Threading.Tasks;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    // These checks use the website's identity/contact rules and run before any
    // database work. Stores still validate again before writing.
    internal static class InputRules
    {
        public static void Identity(string value)
        {
            if (!SouthAfricanIdentityValidator.IsValid(value))
                throw new ClinicProblem("Enter a valid South African ID.");
        }

        public static void Contact(string value, string kind, bool required = false)
        {
            if (string.IsNullOrWhiteSpace(value) && !required)
                return;
            string channel;
            if (AccountStore.Normalize(value, out channel) == null || channel != kind)
                throw new ClinicProblem(kind == "Email" ? "Enter a valid email address." : "Enter a valid cellphone number.");
        }

        public static void RequiredPassword(string value)
        {
            if (string.IsNullOrEmpty(value))
                throw new ClinicProblem("Enter your current password.");
        }

        public static void Code(string value)
        {
            if (value == null || value.Length != 6)
                throw new ClinicProblem("Enter the six-digit verification code.");
            foreach (char digit in value)
                if (digit < '0' || digit > '9')
                    throw new ClinicProblem("Use digits in the verification code.");
        }
    }

    internal sealed class UiResult<T>
    {
        public T Value { get; private set; }
        public Exception Error { get; private set; }
        public bool Succeeded { get { return Error == null; } }

        public static UiResult<T> Capture(Func<T> work)
        {
            try
            {
                return new UiResult<T> { Value = work() };
            }
            catch (Exception error)
            {
                return new UiResult<T> { Error = error };
            }
        }
    }

    internal static class UiWork
    {
        // Expected validation/concurrency/provider failures are caught on the
        // worker itself, then presented by the UI without a faulted worker task.
        public static Task<UiResult<T>> Run<T>(Func<T> work)
        {
            return Task.Run(() => UiResult<T>.Capture(work));
        }

        public static Task<UiResult<bool>> Run(Action work)
        {
            return Run(() => { work(); return true; });
        }
    }
}
