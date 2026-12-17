using System;

namespace clinic_management_web.Models
{
    public class StaffTask
    {
        public int TaskId { get; set; }
        public int AssignedToStaffId { get; set; }
        public string AssignedToName { get; set; }
        public int AssignedByStaffId { get; set; }
        public string AssignedByName { get; set; }
        public string TaskTitle { get; set; }
        public string TaskDescription { get; set; }
        public string TaskStatus { get; set; }
        public DateTime? DueDate { get; set; }
    }
}
