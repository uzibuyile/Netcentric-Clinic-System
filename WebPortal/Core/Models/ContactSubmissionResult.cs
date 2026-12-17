using System.Collections.Generic;

namespace clinic_management_web.Core.Models
{
    public sealed class ContactSubmissionResult
    {
        public ContactSubmissionResult()
        {
            Errors = new List<string>();
        }

        public bool IsAccepted { get; set; }
        public IList<string> Errors { get; private set; }
    }
}
