using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class StaffRepository
    {
        public static IList<Staff> GetAll()
        {
            const string sql = "SELECT * FROM dbo.vw_StaffDirectory WHERE isDeleted = 0 ORDER BY firstName, lastName";
            var staff = new List<Staff>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        staff.Add(ReadStaff(reader));
                    }
                }
            }

            return staff;
        }

        public static string GetAdminType(int staffId)
        {
            const string sql = "SELECT adminType FROM dbo.Administrator WHERE staffID = @StaffId AND isDeleted = 0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@StaffId", staffId);
                connection.Open();
                var result = command.ExecuteScalar();
                return result as string;
            }
        }

        public static int Create(Staff staff, string specialization, string availabilityStatus, string shiftName)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static void UpdateDetails(int staffId, string firstName, string lastName, string phoneNumber)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static void SetStatus(int staffId, string status)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static Staff GetByEmail(string emailAddress)
        {
            const string sql = "SELECT * FROM dbo.vw_StaffDirectory WHERE emailAddress = @EmailAddress AND isDeleted = 0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@EmailAddress", emailAddress);
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    return reader.Read() ? ReadStaff(reader) : null;
                }
            }
        }

        public static Staff GetById(int staffId)
        {
            const string sql = "SELECT * FROM dbo.vw_StaffDirectory WHERE staffID = @StaffId AND isDeleted = 0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@StaffId", staffId);
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    return reader.Read() ? ReadStaff(reader) : null;
                }
            }
        }

        public static int GetCountByRole(string staffRole)
        {
            const string sql = "SELECT COUNT(1) FROM dbo.vw_StaffDirectory WHERE staffRole = @StaffRole AND isDeleted = 0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@StaffRole", staffRole);
                connection.Open();
                return (int)command.ExecuteScalar();
            }
        }

        private static Staff ReadStaff(IDataRecord record)
        {
            return new Staff
            {
                StaffId = (int)record["staffID"],
                StaffNumber = record["staffNumber"] as string,
                FirstName = (string)record["firstName"],
                LastName = (string)record["lastName"],
                PhoneNumber = record["phoneNumber"] as string,
                IdNumber = record["idNumber"] as string,
                Username = null,
                EmailAddress = record["emailAddress"] as string,
                PasswordHash = null,
                StaffRole = record["staffRole"] as string,
                StaffStatus = record["staffStatus"] as string,
                MustChangePassword = false,
                ResetQuestion = null,
                ResetAnswerHash = null,
                IsDeleted = (bool)record["isDeleted"]
            };
        }
    }
}
