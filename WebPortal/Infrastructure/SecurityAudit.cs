using System;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public static class SecurityAudit
    {
        public static void Record(string eventType, string accountType, int? accountId, bool succeeded)
        {
            try
            {
                using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
                using (var command = new SqlCommand("INSERT dbo.WebsiteSecurityEvent(EventType,AccountType,AccountId,Outcome) VALUES(@Event,@Type,@Id,@Outcome)", connection))
                {
                    command.Parameters.Add("@Event", SqlDbType.NVarChar, 50).Value = eventType;
                    command.Parameters.Add("@Type", SqlDbType.NVarChar, 10).Value = (object)accountType ?? DBNull.Value;
                    command.Parameters.Add("@Id", SqlDbType.Int).Value = (object)accountId ?? DBNull.Value;
                    command.Parameters.Add("@Outcome", SqlDbType.NVarChar, 20).Value = succeeded ? "Succeeded" : "Rejected";
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "SecurityAudit.Record");
            }
        }
    }
}
