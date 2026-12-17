using System.Data.SqlClient;

namespace clinic_management_web.Data.Database
{
    /// <summary>
    /// Keeps connection creation in one place so future clients can reuse the
    /// same repository implementation without copying configuration logic.
    /// </summary>
    public sealed class ClinicSqlConnectionFactory
    {
        public SqlConnection CreateConnection()
        {
            return new SqlConnection(DatabaseHelper.ConnectionString);
        }
    }
}
