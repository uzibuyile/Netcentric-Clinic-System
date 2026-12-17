using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;

namespace clinic_management_web.Accounts
{
    // A security principal, not a Patient/Staff entity. Id is Account.AccountId.
    public sealed class SecurityUser : IUser<long>
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public long PersonId { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordScheme { get; set; }
        public string SecurityStamp { get; set; }
        public string AccountStatus { get; set; }
        public bool RequiresPasswordReset { get; set; }
        public byte[] Revision { get; set; }
    }

    public sealed class IdentityAccountStore : IUserPasswordStore<SecurityUser, long>, IUserSecurityStampStore<SecurityUser, long>
    {
        private readonly SqlConnection connection;
        private readonly SqlTransaction transaction;
        public IdentityAccountStore()
        {
        }

        public IdentityAccountStore(SqlConnection connection, SqlTransaction transaction)
        {
            this.connection = connection;
            this.transaction = transaction;
        }

        private T Run<T>(Func<SqlConnection, SqlTransaction, T> action)
        {
            if (connection != null)
                return action(connection, transaction);
            using (var c = AccountStore.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var result = action(c, tx);
                tx.Commit();
                return result;
            }
        }

        public Task<SecurityUser> FindByIdAsync(long id)
        {
            return Task.FromResult(Run((c, t) =>
            {
                using (var cmd = AccountStore.Command(c, t, @"SELECT * FROM dbo.Account WITH(UPDLOCK,HOLDLOCK) WHERE AccountId=@Id", "@Id", id))
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                        return null;
                    return new SecurityUser
                    {
                        Id = id,
                        UserName = id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        PersonId = (long)r["PersonId"],
                        PasswordHash = r["PasswordHash"] as string,
                        PasswordScheme = r["PasswordScheme"] as string,
                        SecurityStamp = ((Guid)r["SecurityStamp"]).ToString("D"),
                        AccountStatus = (string)r["AccountStatus"],
                        RequiresPasswordReset = (bool)r["RequiresPasswordReset"],
                        Revision = (byte[])r["RowVersion"]
                    };
                }
            }));
        }

        public Task<SecurityUser> FindByNameAsync(string name)
        {
            long id;
            return long.TryParse(name, out id) ? FindByIdAsync(id) : Task.FromResult<SecurityUser>(null);
        }

        public Task CreateAsync(SecurityUser user)
        {
            Run((c, t) =>
            {
                using (var cmd = AccountStore.Command(c, t, @"DECLARE @New TABLE(Id BIGINT); INSERT dbo.Account(PersonId,PasswordHash,PasswordScheme,SecurityStamp,AccountStatus,RequiresPasswordReset)
                    OUTPUT inserted.AccountId INTO @New VALUES(@Person,@Hash,@Scheme,@Stamp,@Status,@Reset); SELECT Id FROM @New", "@Person", user.PersonId, "@Hash", user.PasswordHash, "@Scheme", user.PasswordScheme, "@Stamp", Guid.Parse(user.SecurityStamp), "@Status", user.AccountStatus ?? "PendingActivation", "@Reset", user.RequiresPasswordReset))
                    user.Id = (long)cmd.ExecuteScalar();
                user.UserName = user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return 0;
            });
            return Task.FromResult(0);
        }

        public Task UpdateAsync(SecurityUser user)
        {
            Run((c, t) =>
            {
                using (var cmd = AccountStore.Command(c, t, @"UPDATE dbo.Account SET PasswordHash=@Hash,PasswordScheme=@Scheme,SecurityStamp=@Stamp,
                    AccountStatus=@Status,RequiresPasswordReset=@Reset,UpdatedAtUtc=SYSUTCDATETIME(),
                    PasswordChangedAtUtc=CASE WHEN (PasswordHash<>@Hash OR PasswordHash IS NULL AND @Hash IS NOT NULL) THEN SYSUTCDATETIME() ELSE PasswordChangedAtUtc END,
                    FailedLoginCount=CASE WHEN PasswordHash<>@Hash OR PasswordHash IS NULL AND @Hash IS NOT NULL THEN 0 ELSE FailedLoginCount END,
                    LockedUntilUtc=CASE WHEN PasswordHash<>@Hash OR PasswordHash IS NULL AND @Hash IS NOT NULL THEN NULL ELSE LockedUntilUtc END
                    WHERE AccountId=@Id AND PersonId=@Person AND RowVersion=@Revision AND AccountStatus<>'Disabled';
                    IF @@ROWCOUNT<>1 THROW 51432,'Account changed. Reload and try again.',1;", "@Hash", user.PasswordHash, "@Scheme", user.PasswordScheme, "@Stamp", Guid.Parse(user.SecurityStamp), "@Status", user.AccountStatus, "@Reset", user.RequiresPasswordReset, "@Id", user.Id, "@Person", user.PersonId, "@Revision", user.Revision))
                    cmd.ExecuteNonQuery();
                // The database trigger owns final invalidation; return its actual stamp/revision to Identity.
                using (var cmd = AccountStore.Command(c, t, "SELECT SecurityStamp,RowVersion FROM dbo.Account WHERE AccountId=@Id", "@Id", user.Id))
                using (var r = cmd.ExecuteReader())
                {
                    r.Read();
                    user.SecurityStamp = ((Guid)r[0]).ToString("D");
                    user.Revision = (byte[])r[1];
                }

                return 0;
            });
            return Task.FromResult(0);
        }

        public Task DeleteAsync(SecurityUser user)
        {
            user.AccountStatus = "Disabled";
            return UpdateAsync(user);
        }

        public Task SetPasswordHashAsync(SecurityUser user, string hash)
        {
            user.PasswordHash = hash;
            user.PasswordScheme = hash == null ? null : SharedPassword.Scheme;
            if (hash != null)
            {
                user.RequiresPasswordReset = false;
                user.AccountStatus = "Active";
            }

            return Task.FromResult(0);
        }

        public Task<string> GetPasswordHashAsync(SecurityUser user)
        {
            return Task.FromResult(user.PasswordScheme == SharedPassword.Scheme ? user.PasswordHash : null);
        }

        public Task<bool> HasPasswordAsync(SecurityUser user)
        {
            return Task.FromResult(user.PasswordHash != null);
        }

        public Task SetSecurityStampAsync(SecurityUser user, string stamp)
        {
            user.SecurityStamp = stamp;
            return Task.FromResult(0);
        }

        public Task<string> GetSecurityStampAsync(SecurityUser user)
        {
            return Task.FromResult(user.SecurityStamp);
        }

        public void Dispose()
        { /* Bound SQL resources belong to the calling atomic workflow. */
        }
    }

    public sealed class SharedIdentityPasswordHasher : IPasswordHasher
    {
        public string HashPassword(string password)
        {
            return SharedPassword.Hash(password);
        }

        public PasswordVerificationResult VerifyHashedPassword(string hashedPassword, string providedPassword)
        {
            return SharedPassword.Verify(providedPassword, hashedPassword, SharedPassword.Scheme) ? PasswordVerificationResult.Success : PasswordVerificationResult.Failed;
        }
    }

    public sealed class SharedIdentityPasswordValidator : IIdentityValidator<string>
    {
        public Task<IdentityResult> ValidateAsync(string password)
        {
            return Task.FromResult(PasswordPolicy.MeetsRequirements(password) ? IdentityResult.Success : IdentityResult.Failed("Use 8–128 characters, including an uppercase letter, a lowercase letter and a number."));
        }
    }

    public sealed class AccountUserManager : UserManager<SecurityUser, long>
    {
        public AccountUserManager(IdentityAccountStore store) : base(store)
        {
            PasswordHasher = new SharedIdentityPasswordHasher();
            PasswordValidator = new SharedIdentityPasswordValidator();
            UserValidator = new UserValidator<SecurityUser, long>(this)
            {
                AllowOnlyAlphanumericUserNames = false,
                RequireUniqueEmail = false
            };
        }

        public static bool CheckPassword(AccountRecord a, string password)
        {
            using (var manager = new AccountUserManager(new IdentityAccountStore()))
            {
                var user = manager.FindByIdAsync(a.AccountId).GetAwaiter().GetResult();
                return user != null && manager.CheckPasswordAsync(user, password).GetAwaiter().GetResult();
            }
        }
    }

    // Identity's reset-token hook validates the shared OTP inside the same SQL transaction as the password save.
    internal sealed class DatabaseOtpTokenProvider : IUserTokenProvider<SecurityUser, long>
    {
        private readonly SqlConnection connection;
        private readonly SqlTransaction transaction;
        private readonly AccountFlow flow;
        public DatabaseOtpTokenProvider(SqlConnection c, SqlTransaction tx, AccountFlow flow)
        {
            connection = c;
            transaction = tx;
            this.flow = flow;
        }

        public Task<bool> ValidateAsync(string purpose, string token, UserManager<SecurityUser, long> manager, SecurityUser user)
        {
            return Task.FromResult(purpose == "ResetPassword" && user.Id == flow.AccountId && user.SecurityStamp == flow.Stamp.ToString("D") && SharedOtp.ValidateToken(connection, transaction, flow, token));
        }

        public Task<string> GenerateAsync(string purpose, UserManager<SecurityUser, long> manager, SecurityUser user)
        {
            throw new NotSupportedException("Request a durable challenge through the shared OTP delivery workflow.");
        }

        public Task NotifyAsync(string token, UserManager<SecurityUser, long> manager, SecurityUser user)
        {
            return Task.FromResult(0);
        }

        public Task<bool> IsValidProviderForUserAsync(UserManager<SecurityUser, long> manager, SecurityUser user)
        {
            return Task.FromResult(user.Id == flow.AccountId);
        }
    }
}
