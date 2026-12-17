namespace clinic_management_web.Models
{
    public class Staff
    {
        public int StaffId { get; set; }
        public string StaffNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string PhoneNumber { get; set; }
        public string IdNumber { get; set; }
        public string Username { get; set; }
        public string EmailAddress { get; set; }
        public string PasswordHash { get; set; }
        public string StaffRole { get; set; }
        public string StaffStatus { get; set; }
        public bool MustChangePassword { get; set; }
        public string ResetQuestion { get; set; }
        public string ResetAnswerHash { get; set; }
        public bool IsDeleted { get; set; }

        public bool IsActive()
        {
            return !IsDeleted && string.Equals(StaffStatus, "Active", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
