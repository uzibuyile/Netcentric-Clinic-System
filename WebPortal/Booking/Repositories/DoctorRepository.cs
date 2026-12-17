using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class DoctorRepository
    {
        public static IList<Doctor> GetAvailableDoctors(string searchTerm)
        {
            var doctors = new List<Doctor>();
            var sql = @"
SELECT d.staffID, d.specialization, d.availabilityStatus, d.shiftName, s.firstName, s.lastName
FROM dbo.Doctor d
JOIN dbo.vw_StaffDirectory s ON s.staffID = d.staffID
JOIN dbo.Person n ON n.PersonId=s.PersonId AND n.isDeleted=0
WHERE d.availabilityStatus = 'Available' AND d.shiftName='FullDay' AND d.isDeleted=0 AND s.isDeleted = 0 AND s.staffStatus='Active' AND s.staffRole='Doctor'";
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                sql += " AND (s.firstName LIKE @Search OR s.lastName LIKE @Search OR d.specialization LIKE @Search)";
            }

            sql += " ORDER BY s.firstName, s.lastName";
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
                        doctors.Add(ReadDoctor(reader));
                    }
                }
            }

            return doctors;
        }

        public static Doctor GetById(int staffId)
        {
            const string sql = @"
SELECT d.staffID, d.specialization, d.availabilityStatus, d.shiftName, s.firstName, s.lastName
FROM dbo.Doctor d
JOIN dbo.vw_StaffDirectory s ON s.staffID = d.staffID
JOIN dbo.Person n ON n.PersonId=s.PersonId AND n.isDeleted=0
WHERE d.staffID = @StaffId AND s.isDeleted = 0 AND s.staffStatus='Active' AND s.staffRole='Doctor' AND d.availabilityStatus='Available' AND d.shiftName='FullDay' AND d.isDeleted=0";
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@StaffId", staffId);
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    return reader.Read() ? ReadDoctor(reader) : null;
                }
            }
        }

        private static Doctor ReadDoctor(IDataRecord record)
        {
            return new Doctor
            {
                StaffId = (int)record["staffID"],
                FirstName = (string)record["firstName"],
                LastName = (string)record["lastName"],
                Specialization = record["specialization"] as string,
                AvailabilityStatus = record["availabilityStatus"] as string,
                ShiftName = record["shiftName"] as string
            };
        }
    }
}
