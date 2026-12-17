using System;

namespace clinic_management_web.Models
{
    public class ActivityEntry
    {
        public DateTime OccurredUtc { get; set; }
        public string ActorName { get; set; }
        public string ActorRole { get; set; }
        public string Action { get; set; }
        public string Details { get; set; }
    }
}
