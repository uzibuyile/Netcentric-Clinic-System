using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class PatientRepository
    {
        public static IList<Patient> FindByIdNumber(string idNumber)
        {
            // The shared database reserves identity numbers even for soft-deleted
            // records. Registration must not try to recreate that identity.
            const string sql = "SELECT * FROM dbo.vw_PatientDirectory WHERE idNumber = @IdNumber";
            var patients = new List<Patient>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@IdNumber", SqlDbType.NVarChar, 40).Value = idNumber;
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        patients.Add(ReadPatient(reader));
                    }
                }
            }

            return patients;
        }

        public static IList<Patient> Search(string searchTerm)
        {
            var sql = "SELECT * FROM dbo.vw_PatientDirectory WHERE isDeleted = 0";
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                sql += " AND (firstName LIKE @Search OR lastName LIKE @Search OR emailAddress LIKE @Search OR patientNumber LIKE @Search)";
            }

            sql += " ORDER BY firstName, lastName";
            var patients = new List<Patient>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    command.Parameters.AddWithValue("@Search", "%" + searchTerm.Trim() + "%");
                }

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        patients.Add(ReadPatient(reader));
                    }
                }
            }

            return patients;
        }

        public static int CreateByStaff(Patient patient, int createdByStaffId)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static void UpdateDetails(int patientId, string firstName, string lastName, string phoneNumber)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static void SetStatus(int patientId, string status)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static Patient GetByEmail(string email)
        {
            const string sql = "SELECT * FROM dbo.vw_PatientDirectory WHERE emailAddress = @Email AND isDeleted = 0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@Email", email);
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    return reader.Read() ? ReadPatient(reader) : null;
                }
            }
        }

        public static Patient GetById(int patientId)
        {
            const string sql = "SELECT * FROM dbo.vw_PatientDirectory WHERE patientID = @PatientId AND isDeleted = 0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@PatientId", patientId);
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    return reader.Read() ? ReadPatient(reader) : null;
                }
            }
        }

        private static Patient ReadPatient(IDataRecord record)
        {
            return new Patient
            {
                PatientId = (int)record["patientID"],
                PatientNumber = record["patientNumber"] == DBNull.Value ? null : Convert.ToString(record["patientNumber"], System.Globalization.CultureInfo.InvariantCulture),
                FirstName = (string)record["firstName"],
                LastName = (string)record["lastName"],
                Race = record["race"] as string,
                DateOfBirth = record["dateOfBirth"] as DateTime? ,
                Gender = record["gender"] as string,
                PhoneNumber = record["phoneNumber"] as string,
                IdNumber = record["idNumber"] as string,
                EmailAddress = record["emailAddress"] as string,
                PatientStatus = record["patientStatus"] as string,
                PasswordHash = null,
                CreatedByStaffId = record["createdByStaffID"] as int? ,
                IsDeleted = (bool)record["isDeleted"]
            };
        }
    }
}
