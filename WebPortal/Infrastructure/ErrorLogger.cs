using System;
using System.Data.SqlClient;
using System.IO;
using System.Web;

namespace clinic_management_web
{
    public static class ErrorLogger
    {
        private const string ContextKey = "Clinic.ErrorContext";
        private const string ReferenceKey = "Clinic.ErrorReference";
        /// <summary>
        /// Keeps infrastructure details out of the UI while making a failed
        /// clinic-system request unmistakable to the person using the form.
        /// </summary>
        public static string GetUserMessage(Exception exception, string context = null)
        {
            var problem = exception as Accounts.AccountProblem;
            if (problem != null)
                return problem.Message;
            var argument = exception as ArgumentException;
            if (argument != null && argument.Message.Length <= 110 && !argument.Message.Contains("\n") && !argument.Message.Contains("\r"))
                return argument.Message;
            return Accounts.AccountFailureText.Describe(exception, context ?? "Page");
        }

        private static bool ContainsSqlError(Exception exception, params int[] numbers)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                var sql = current as SqlException;
                if (sql == null)
                    continue;
                foreach (SqlError error in sql.Errors)
                    foreach (var number in numbers)
                        if (error.Number == number)
                            return true;
            }

            return false;
        }

        public static void Log(Exception exception, string context)
        {
            if (exception == null)
            {
                return;
            }

            try
            {
                var httpContext = HttpContext.Current;
                var reference = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
                if (httpContext != null)
                {
                    httpContext.Items[ContextKey] = context;
                    httpContext.Items[ReferenceKey] = reference;
                }

                var logPath = httpContext != null ? httpContext.Server.MapPath("~/App_Data/errors.log") : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "errors.log");
                Directory.CreateDirectory(Path.GetDirectoryName(logPath));
                var entry = DateTime.UtcNow.ToString("u") + " | " + reference + " | " + (context ?? "Unknown") + Environment.NewLine + exception + Environment.NewLine + new string ('-', 60) + Environment.NewLine;
                File.AppendAllText(logPath, entry);
            }
            catch
            {
            }
        }

        private static bool IsDatabaseConnectivityFailure(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                var sqlException = current as SqlException;
                if (sqlException != null)
                {
                    foreach (SqlError error in sqlException.Errors)
                    {
                        switch (error.Number)
                        {
                            case -2: // Query or connection timeout
                            case 2: // SQL Server instance unavailable
                            case 26: // Error locating server or instance
                            case 40: // Could not open a connection
                            case 50: // LocalDB runtime or named-instance connection unavailable
                            case 53: // Network path unavailable
                            case 64:
                            case 233:
                            case 4060: // Database unavailable
                            case 10053:
                            case 10054:
                            case 10060:
                            case 11001:
                            case 18456: // Login failure / unavailable database access
                                return true;
                        }
                    }
                }

                if (current is TimeoutException)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
