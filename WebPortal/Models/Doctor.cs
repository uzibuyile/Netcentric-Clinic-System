namespace clinic_management_web.Models
{
    public class Doctor
    {
        public int StaffId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Specialization { get; set; }
        public string AvailabilityStatus { get; set; }
        public string ShiftName { get; set; }
    }
}
