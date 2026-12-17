using System;

namespace clinic_management_web.Core.Models
{
    /// <summary>
    /// A patient-facing clinic offering. This model intentionally contains no
    /// patient information so it can be shared by web and future desktop clients.
    /// </summary>
    public sealed class ClinicService
    {
        public int ClinicServiceId { get; set; }
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public string ServiceCode { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int TypicalDurationMinutes { get; set; }
        public int DisplayOrder { get; set; }

        public string DepartmentLabel
        {
            get
            {
                return string.IsNullOrWhiteSpace(DepartmentName) ? "General clinic care" : DepartmentName;
            }
        }

        public string DurationLabel
        {
            get
            {
                return TypicalDurationMinutes > 0 ? string.Format("About {0} minutes", TypicalDurationMinutes) : "Timing confirmed by the clinic";
            }
        }
    }
}
