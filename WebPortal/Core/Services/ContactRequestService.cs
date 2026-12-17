using System;
using clinic_management_web.Core.Interfaces;
using clinic_management_web.Core.Models;
using clinic_management_web.Core.Validators;
using clinic_management_web.Data.Database;
using clinic_management_web.Data.Repositories;

namespace clinic_management_web.Core.Services
{
    public sealed class ContactRequestService : IContactRequestService
    {
        private readonly ContactRequestRepository repository;
        private readonly ContactRequestValidator validator;
        public ContactRequestService() : this(new ContactRequestRepository(new ClinicSqlConnectionFactory()), new ContactRequestValidator())
        {
        }

        public ContactRequestService(ContactRequestRepository repository, ContactRequestValidator validator)
        {
            if (repository == null)
            {
                throw new ArgumentNullException("repository");
            }

            if (validator == null)
            {
                throw new ArgumentNullException("validator");
            }

            this.repository = repository;
            this.validator = validator;
        }

        public ContactSubmissionResult Submit(ContactRequest request, DateTime formOpenedAtUtc)
        {
            var result = new ContactSubmissionResult();
            if (request == null)
            {
                result.Errors.Add("Enter your enquiry details.");
                return result;
            }

            // A populated hidden field is a bot signal. Give a generic success
            // response and do not persist the request, so the form cannot be used
            // to probe anti-spam behaviour.
            if (!string.IsNullOrWhiteSpace(request.HoneypotValue))
            {
                result.IsAccepted = true;
                return result;
            }

            var now = DateTime.UtcNow;
            if (formOpenedAtUtc.Kind == DateTimeKind.Utc && formOpenedAtUtc <= now && now.Subtract(formOpenedAtUtc).TotalSeconds < 2)
            {
                result.Errors.Add("Please take a moment to review your enquiry before sending it.");
                return result;
            }

            request.FullName = (request.FullName ?? string.Empty).Trim();
            request.EmailAddress = (request.EmailAddress ?? string.Empty).Trim();
            request.Subject = (request.Subject ?? string.Empty).Trim();
            request.Message = (request.Message ?? string.Empty).Trim();
            request.SubmittedAtUtc = now;
            var validationErrors = validator.Validate(request);
            if (validationErrors.Count > 0)
            {
                foreach (var error in validationErrors)
                {
                    result.Errors.Add(error);
                }

                return result;
            }

            try
            {
                repository.Insert(request);
                result.IsAccepted = true;
            }
            catch (Exception exception)
            {
                ErrorLogger.Log(exception, "Saving public contact request");
                result.Errors.Add(ErrorLogger.GetUserMessage(exception));
            }

            return result;
        }
    }
}
