using System;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class ConsultationRepository
    {
        public static Consultation GetByAppointmentId(int appointmentId)
        {
            const string sql = @"
SELECT TOP 1 consultationID, appointmentID, patientID, doctorStaffID, consultationDate, symptoms, diagnosis, consultationNotes, consultationStatus
FROM dbo.Consultation
WHERE appointmentID = @AppointmentId AND isDeleted = 0
ORDER BY consultationID DESC";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@AppointmentId", appointmentId);
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    return reader.Read() ? ReadConsultation(reader) : null;
                }
            }
        }

        public static void SaveForAppointment(int appointmentId, int patientId, int doctorStaffId, string symptoms, string diagnosis, string consultationNotes)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        private static Consultation ReadConsultation(IDataRecord record)
        {
            return new Consultation
            {
                ConsultationId = (int)record["consultationID"],
                AppointmentId = (int)record["appointmentID"],
                PatientId = (int)record["patientID"],
                DoctorStaffId = (int)record["doctorStaffID"],
                ConsultationDate = (DateTime)record["consultationDate"],
                Symptoms = record["symptoms"] as string,
                Diagnosis = record["diagnosis"] as string,
                ConsultationNotes = record["consultationNotes"] as string,
                ConsultationStatus = record["consultationStatus"] as string
            };
        }
    }
}
