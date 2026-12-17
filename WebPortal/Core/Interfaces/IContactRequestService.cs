using System;
using clinic_management_web.Core.Models;

namespace clinic_management_web.Core.Interfaces
{
    public interface IContactRequestService
    {
        ContactSubmissionResult Submit(ContactRequest request, DateTime formOpenedAtUtc);
    }
}
