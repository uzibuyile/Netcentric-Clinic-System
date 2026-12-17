using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace clinic_management_web
{
    public enum UserRole
    {
        Patient,
        Doctor,
        Receptionist,
        HospitalAdmin,
        SystemAdmin
    }

    public sealed class CurrentUser
    {
        public long AccountId { get; set; }
        public long PersonId { get; set; }
        public string Id { get; set; }
        public string Email { get; set; }
        public string DisplayName { get; set; }
        public UserRole Role { get; set; }
        public string SecurityStamp { get; set; }
        public DateTime SignedInAtUtc { get; set; }
    }

    public static class ErrorLogger
    {
        private static readonly object Gate = new object ();
        public static void Log(Exception exception, string context)
        {
            if (exception == null)
                return;
            try
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Reservoir Hills Clinic", "Logs");
                Directory.CreateDirectory(path);
                var sql = exception.GetBaseException() as SqlException;
                // Exception messages can contain contact values. Keep identifiers and
                // diagnostic categories, never passwords, OTPs, message bodies or keys.
                var entry = DateTime.UtcNow.ToString("u") + " | " + context + " | " + exception.GetBaseException().GetType().Name + (sql == null ? "" : " | SQL " + sql.Number) + Environment.NewLine + exception.GetBaseException().StackTrace + Environment.NewLine;
                lock (Gate)
                    File.AppendAllText(Path.Combine(path, "clinic.log"), entry);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}

namespace clinic_management_web.Data
{
    public static class DatabaseHelper
    {
        public static string ConnectionString
        {
            get
            {
                var setting = ConfigurationManager.ConnectionStrings["ClinicManagementDB"];
                if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
                    throw new ConfigurationErrorsException("The clinic connection is not configured.");
                return setting.ConnectionString;
            }
        }
    }
}

namespace ReservoirHillsClinic
{
    public sealed class ClinicProblem : ArgumentException
    {
        public ClinicProblem(string message) : base(message)
        {
        }
    }

    public static class Failure
    {
        public static string Message(Exception exception)
        {
            var problem = exception.GetBaseException();
            ErrorLogger.Log(problem, "Desktop.Operation");
            if (problem is ClinicProblem || problem is AccountProblem)
                return OneLine(problem.Message);
            var sql = problem as SqlException;
            if (sql != null)
            {
                if (sql.Number == 2601 || sql.Number == 2627)
                {
                    if (sql.Message.Contains("PersonContact"))
                        return "That cellphone or email is already recorded for another person.";
                    if (sql.Message.Contains("IdNumber"))
                        return "That ID number already belongs to a recorded person.";
                    if (sql.Message.Contains("Consultation"))
                        return "A consultation already exists for this appointment.";
                    return "This record already exists. Refresh the list.";
                }

                if (sql.Number == 547)
                    return "The selected linked record is unavailable or still in use.";
                if (sql.Number == 515)
                    return "A required record value is missing. Refresh and complete the form.";
                if (sql.Number == 2628 || sql.Number == 8152)
                    return "An entered value is longer than its field allows.";
                if (sql.Number == 1205)
                    return "Another save conflicted with this one. Refresh before trying again.";
            }

            if (problem is UnauthorizedAccessException)
                return "Your access changed. Sign in again.";
            if (problem is ConfigurationErrorsException)
                return OneLine(problem.Message);
            var text = AccountFailureText.Describe(problem, "Desktop");
            return OneLine(text);
        }

        private static string OneLine(string message)
        {
            return Regex.Replace(message ?? "The operation could not be completed.", @"\s+", " ").Trim();
        }
    }

    public static class DesktopSession
    {
        public static CurrentUser User { get; private set; }

        private static DateTime lastActivity;
        public static string RoleTitle(UserRole role)
        {
            return role == UserRole.SystemAdmin ? "System Administrator" : role == UserRole.HospitalAdmin ? "Hospital Administrator" : role.ToString();
        }

        public static void Start(CurrentUser user)
        {
            if (user == null || user.Role == UserRole.Patient)
                throw new ClinicProblem("Desktop access is for clinic staff.");
            User = user;
            lastActivity = DateTime.UtcNow;
        }

        public static void Touch()
        {
            lastActivity = DateTime.UtcNow;
        }

        public static void Clear()
        {
            User = null;
            lastActivity = DateTime.MinValue;
        }

        public static bool Expired
        {
            get
            {
                int minutes;
                if (!int.TryParse(ConfigurationManager.AppSettings["DesktopSessionMinutes"], out minutes) || minutes < 1)
                    minutes = 20;
                return User == null || DateTime.UtcNow - lastActivity > TimeSpan.FromMinutes(minutes);
            }
        }

        public static CurrentUser Require()
        {
            int minutes;
            if (!int.TryParse(ConfigurationManager.AppSettings["DesktopSessionMinutes"], out minutes) || minutes < 1)
                minutes = 20;
            if (User == null || DateTime.UtcNow - lastActivity > TimeSpan.FromMinutes(minutes) || !AccountStore.IsEligible(User))
            {
                Clear();
                throw new UnauthorizedAccessException("Your sign-in expired. Sign in again.");
            }

            Touch();
            return User;
        }
    }

    public static class Db
    {
        public static SqlConnection Open()
        {
            return AccountStore.Open();
        }

        public static SqlCommand Command(SqlConnection c, SqlTransaction tx, string sql, params object[] parameters)
        {
            return AccountStore.Command(c, tx, sql, parameters);
        }

        public static DataTable Table(SqlConnection c, SqlTransaction tx, string sql, params object[] parameters)
        {
            using (var cmd = Command(c, tx, sql, parameters))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public static object Scalar(SqlConnection c, SqlTransaction tx, string sql, params object[] parameters)
        {
            using (var cmd = Command(c, tx, sql, parameters))
                return cmd.ExecuteScalar();
        }

        public static int Execute(SqlConnection c, SqlTransaction tx, string sql, params object[] parameters)
        {
            using (var cmd = Command(c, tx, sql, parameters))
                return cmd.ExecuteNonQuery();
        }

        public static T Write<T>(CurrentUser actor, Func<SqlConnection, SqlTransaction, T> work)
        {
            return Transaction(actor, work, false);
        }

        public static T ScheduledWrite<T>(CurrentUser actor, Func<SqlConnection, SqlTransaction, T> work)
        {
            return Transaction(actor, work, true);
        }

        private static T Transaction<T>(CurrentUser actor, Func<SqlConnection, SqlTransaction, T> work, bool scheduling)
        {
            using (var c = Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                if (scheduling)
                {
                    var lockResult = Scalar(c, tx, "DECLARE @r INT; EXEC @r=sys.sp_getapplock @Resource=N'Clinic.SharedAppointmentSchedule',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; SELECT @r;");
                    if (Convert.ToInt32(lockResult) < 0)
                        throw new ClinicProblem("The schedule is busy. Refresh and try again.");
                }

                Guard(c, tx, actor);
                var result = work(c, tx);
                tx.Commit();
                return result;
            }
        }

        public static void Guard(SqlConnection c, SqlTransaction tx, CurrentUser actor)
        {
            if (actor == null || actor.Role == UserRole.Patient || actor.AccountId <= 0)
                throw new UnauthorizedAccessException();
            Guid stamp;
            int staff;
            if (!Guid.TryParse(actor.SecurityStamp, out stamp) || !int.TryParse(actor.Id, out staff))
                throw new UnauthorizedAccessException();
            string locks = tx == null ? "" : " WITH(UPDLOCK,HOLDLOCK) ";
            var found = Scalar(c, tx, @"SELECT COUNT(*) FROM dbo.Account a " + locks + @"
JOIN dbo.Person p ON p.PersonId=a.PersonId JOIN dbo.Staff s " + locks + @" ON s.PersonId=p.PersonId
WHERE a.AccountId=@Account AND a.PersonId=@Person AND a.AccountStatus='Active' AND a.RequiresPasswordReset=0
AND a.PasswordHash IS NOT NULL AND a.SecurityStamp=@Stamp AND p.isDeleted=0
AND (a.LockedUntilUtc IS NULL OR a.LockedUntilUtc<=SYSUTCDATETIME())
AND s.staffID=@Staff AND s.staffRole=@Role AND s.staffStatus='Active' AND s.isDeleted=0;", "@Account", actor.AccountId, "@Person", actor.PersonId, "@Stamp", stamp, "@Staff", staff, "@Role", actor.Role.ToString());
            if (Convert.ToInt32(found) != 1)
                throw new UnauthorizedAccessException();
        }

        public static void Demand(CurrentUser actor, params UserRole[] roles)
        {
            if (actor == null || !roles.Contains(actor.Role))
                throw new UnauthorizedAccessException();
        }

        public static void Changed(int count)
        {
            if (count != 1)
                throw new ClinicProblem("This record changed. Refresh it before saving again.");
        }

        public static string Text(DataRow row, string column)
        {
            return row == null || !row.Table.Columns.Contains(column) || row[column] == DBNull.Value ? "" : Convert.ToString(row[column]);
        }

        public static int Id(DataRow row, string column)
        {
            return Convert.ToInt32(row[column]);
        }

        public static byte[] Version(DataRow row, string column)
        {
            return row[column] as byte[];
        }
    }
}
