using System;

namespace clinic_management_web.Core.Models
{
    /// <summary>
    /// A non-clinical, general enquiry. Do not use this model for medical records
    /// or urgent-care communications.
    /// </summary>
    public sealed class ContactRequest
    {
        public string FullName { get; set; }
        public string EmailAddress { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public string HoneypotValue { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
    }
}
