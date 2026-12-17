namespace clinic_management_web.Models
{
    public class Patient
    {
        public int PatientId { get; set; }
        public string PatientNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Race { get; set; }
        public System.DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }

        public int? Age
        {
            get
            {
                if (!DateOfBirth.HasValue)
                    return SouthAfricanIdentityValidator.GetAge(IdNumber);
                var today = System.DateTime.Today;
                int age = today.Year - DateOfBirth.Value.Year;
                if (DateOfBirth.Value > today.AddYears(-age))
                    age--;
                return age;
            }
        }

        public string PhoneNumber { get; set; }
        public string IdNumber { get; set; }
        public string EmailAddress { get; set; }
        public string PatientStatus { get; set; }
        public string PasswordHash { get; set; }
        public int? CreatedByStaffId { get; set; }
        public bool IsDeleted { get; set; }
    }
}
