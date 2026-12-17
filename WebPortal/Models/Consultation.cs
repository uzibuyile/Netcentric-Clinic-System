using System;

namespace clinic_management_web.Models
{
    public class Consultation
    {
        public int ConsultationId { get; set; }
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public int DoctorStaffId { get; set; }
        public DateTime ConsultationDate { get; set; }
        public string Symptoms { get; set; }
        public string Diagnosis { get; set; }
        public string ConsultationNotes { get; set; }
        public string ConsultationStatus { get; set; }
    }
}
