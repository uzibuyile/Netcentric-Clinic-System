using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Core.Models;
using clinic_management_web.Data.Database;

namespace clinic_management_web.Data.Repositories
{
    /// <summary>
    /// ADO.NET data access for the public service catalogue. All values are
    /// read through a fixed, parameter-free query; writes elsewhere use typed
    /// SqlParameter instances rather than concatenated SQL.
    /// </summary>
    public sealed class ClinicServiceRepository
    {
        private readonly ClinicSqlConnectionFactory connectionFactory;
        public ClinicServiceRepository(ClinicSqlConnectionFactory connectionFactory)
        {
            if (connectionFactory == null)
            {
                throw new ArgumentNullException("connectionFactory");
            }

            this.connectionFactory = connectionFactory;
        }

        public IList<ClinicService> GetActiveServices()
        {
            const string sql = @"
SELECT s.ServiceId AS ClinicServiceId,
       s.DepartmentId,
       d.DepartmentName AS DepartmentName,
       s.ServiceCode,
       s.ServiceName AS Name,
       s.Description,
       s.DurationMinutes AS TypicalDurationMinutes,
       s.ServiceId AS DisplayOrder
FROM dbo.Services AS s
LEFT JOIN dbo.Departments AS d ON d.DepartmentId = s.DepartmentId
WHERE s.IsActive = 1
ORDER BY d.DepartmentName, s.ServiceName;";
            var services = new List<ClinicService>();
            using (var connection = connectionFactory.CreateConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                command.CommandType = CommandType.Text;
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        services.Add(new ClinicService { ClinicServiceId = reader.GetInt32(reader.GetOrdinal("ClinicServiceId")), DepartmentId = reader.IsDBNull(reader.GetOrdinal("DepartmentId")) ? (int? )null : reader.GetInt32(reader.GetOrdinal("DepartmentId")), DepartmentName = reader.IsDBNull(reader.GetOrdinal("DepartmentName")) ? null : reader.GetString(reader.GetOrdinal("DepartmentName")), ServiceCode = reader.GetString(reader.GetOrdinal("ServiceCode")), Name = reader.GetString(reader.GetOrdinal("Name")), Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? string.Empty : reader.GetString(reader.GetOrdinal("Description")), TypicalDurationMinutes = Convert.ToInt32(reader["TypicalDurationMinutes"]), DisplayOrder = reader.GetInt32(reader.GetOrdinal("DisplayOrder")) });
                    }
                }
            }

            return services;
        }
    }
}
