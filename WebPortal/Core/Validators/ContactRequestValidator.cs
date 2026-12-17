using System.Collections.Generic;
using System.Text.RegularExpressions;
using clinic_management_web.Core.Models;

namespace clinic_management_web.Core.Validators
{
    public sealed class ContactRequestValidator
    {
        private static readonly Regex EmailPattern = new Regex("^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        public IList<string> Validate(ContactRequest request)
        {
            var errors = new List<string>();
            if (request == null)
            {
                errors.Add("Enter your enquiry details.");
                return errors;
            }

            if (string.IsNullOrWhiteSpace(request.FullName))
            {
                errors.Add("Enter your name.");
            }

            if (!string.IsNullOrWhiteSpace(request.FullName) && request.FullName.Trim().Length > 120)
                errors.Add("Name exceeds 120 characters.");
            else if (!string.IsNullOrWhiteSpace(request.FullName) && (!Regex.IsMatch(request.FullName, @"^[\p{L}\p{M} '\u2019-]+$") || !Regex.IsMatch(request.FullName, @"\p{L}")))
                errors.Add("Use letters, spaces, apostrophes or hyphens in your name.");
            if (string.IsNullOrWhiteSpace(request.EmailAddress) || request.EmailAddress.Trim().Length > 256 || !EmailPattern.IsMatch(request.EmailAddress.Trim()))
            {
                errors.Add("Enter a valid email address.");
            }

            if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Trim().Length > 160)
            {
                errors.Add("Enter a short subject of up to 160 characters.");
            }

            if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 2000)
            {
                errors.Add("Enter a message of up to 2,000 characters.");
            }

            return errors;
        }
    }
}
