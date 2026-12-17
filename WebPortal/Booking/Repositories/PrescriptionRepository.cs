using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class PrescriptionRepository
    {
        public static IList<Prescription> GetByConsultationId(int consultationId)
        {
            const string sql = @"
SELECT prescriptionID, consultationID, patientID, doctorStaffID, medicationName, dosage, instructions, startDate, endDate
FROM dbo.Prescription
WHERE consultationID = @ConsultationId AND isDeleted = 0
ORDER BY startDate DESC, prescriptionID DESC";
            var prescriptions = new List<Prescription>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@ConsultationId", consultationId);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        prescriptions.Add(ReadPrescription(reader));
                    }
                }
            }

            return prescriptions;
        }

        public static void Create(int consultationId, int patientId, int doctorStaffId, string medicationName, string dosage, string instructions, DateTime startDate, DateTime? endDate)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        private static Prescription ReadPrescription(IDataRecord record)
        {
            return new Prescription
            {
                PrescriptionId = (int)record["prescriptionID"],
                ConsultationId = (int)record["consultationID"],
                PatientId = (int)record["patientID"],
                DoctorStaffId = (int)record["doctorStaffID"],
                MedicationName = (string)record["medicationName"],
                Dosage = record["dosage"] as string,
                Instructions = record["instructions"] as string,
                StartDate = (DateTime)record["startDate"],
                EndDate = record["endDate"] as DateTime?
            };
        }
    }
}
