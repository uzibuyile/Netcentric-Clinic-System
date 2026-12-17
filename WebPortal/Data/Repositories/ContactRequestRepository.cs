using System;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Core.Models;
using clinic_management_web.Data.Database;

namespace clinic_management_web.Data.Repositories
{
    /// <summary>Stores general enquiries in the shared table without collecting network identifiers.</summary>
    public sealed class ContactRequestRepository
    {
        private readonly ClinicSqlConnectionFactory connectionFactory;
        public ContactRequestRepository(ClinicSqlConnectionFactory connectionFactory)
        {
            if (connectionFactory == null)
                throw new ArgumentNullException("connectionFactory");
            this.connectionFactory = connectionFactory;
        }

        public long Insert(ContactRequest request)
        {
            if (request == null)
                throw new ArgumentException("Enter your enquiry details.");
            const string sql = @"DECLARE @New TABLE(Id BIGINT);
INSERT dbo.ContactMessages(SenderName,EmailAddress,Subject,Message)
OUTPUT inserted.ContactMessageId INTO @New
VALUES(@SenderName,@EmailAddress,@Subject,@Message);
SELECT Id FROM @New;";
            using (var connection = connectionFactory.CreateConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@SenderName", SqlDbType.NVarChar, 160).Value = request.FullName;
                command.Parameters.Add("@EmailAddress", SqlDbType.NVarChar, 256).Value = request.EmailAddress;
                command.Parameters.Add("@Subject", SqlDbType.NVarChar, 200).Value = request.Subject;
                command.Parameters.Add("@Message", SqlDbType.NVarChar, 4000).Value = request.Message;
                connection.Open();
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }
    }
}
