using System.Collections.Generic;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class ActivityRepository
    {
        private const string DoctorActivitySql = @"
    SELECT c.consultationDate AS OccurredUtc, (s.firstName + ' ' + s.lastName) AS ActorName, s.staffRole AS ActorRole,
           'Consultation recorded' AS [Action], COALESCE(NULLIF(c.diagnosis, ''), NULLIF(c.symptoms, ''), 'No diagnosis recorded') AS Details
    FROM dbo.Consultation c
    JOIN dbo.vw_StaffDirectory s ON s.staffID = c.doctorStaffID
    WHERE c.isDeleted = 0

    UNION ALL

    SELECT p.startDate AS OccurredUtc, (s.firstName + ' ' + s.lastName) AS ActorName, s.staffRole AS ActorRole,
           'Prescription issued' AS [Action], p.medicationName AS Details
    FROM dbo.Prescription p
    JOIN dbo.vw_StaffDirectory s ON s.staffID = p.doctorStaffID
    WHERE p.isDeleted = 0";
        public static IList<ActivityEntry> GetDoctorActivity(int limit)
        {
            var sql = "SELECT TOP (@Limit) OccurredUtc, ActorName, ActorRole, [Action], Details FROM (" + DoctorActivitySql + ") AS DoctorActivity ORDER BY OccurredUtc DESC";
            return ReadActivity(sql, limit);
        }

        public static IList<ActivityEntry> GetAllStaffActivity(int limit)
        {
            var sql = @"
SELECT TOP (@Limit) OccurredUtc, ActorName, ActorRole, [Action], Details
FROM (" + DoctorActivitySql + @"

    UNION ALL

    SELECT a.appointmentDate AS OccurredUtc, (s.firstName + ' ' + s.lastName) AS ActorName, s.staffRole AS ActorRole,
           'Appointment booked' AS [Action], ('Scheduled for ' + CONVERT(varchar(20), a.appointmentDate, 106)) AS Details
    FROM dbo.Appointment a
    JOIN dbo.vw_StaffDirectory s ON s.staffID = a.bookedByStaffID
    WHERE a.isDeleted = 0 AND a.bookedByStaffID IS NOT NULL
) AS AllActivity
ORDER BY OccurredUtc DESC";
            return ReadActivity(sql, limit);
        }

        private static IList<ActivityEntry> ReadActivity(string sql, int limit)
        {
            var entries = new List<ActivityEntry>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@Limit", limit);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        entries.Add(new ActivityEntry { OccurredUtc = reader.GetDateTime(reader.GetOrdinal("OccurredUtc")), ActorName = reader["ActorName"] as string, ActorRole = reader["ActorRole"] as string, Action = reader["Action"] as string, Details = reader["Details"] as string });
                    }
                }
            }

            return entries;
        }
    }
}
