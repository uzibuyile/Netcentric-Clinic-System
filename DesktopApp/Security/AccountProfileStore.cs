using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace clinic_management_web.Accounts
{
    public sealed class AccountProfile
    {
        public long PersonId;
        public string FirstName, LastName, IdentityNumber, Gender;
        public DateTime? DateOfBirth;
        public byte[] Revision;
        public string Street, Suburb, City, Province, PostalCode;
        public int? AddressId;
    }

    public static class AccountProfileStore
    {
        public static AccountProfile Read(CurrentUser user)
        {
            if (!AccountStore.IsEligible(user))
                throw new AccountProblem("Sign in to view your account.");
            using (var c = AccountStore.Open())
            using (var cmd = AccountStore.Command(c, null, @"SELECT p.*,a.streetAddress,a.suburb,a.city,a.province,a.postalCode
                FROM dbo.Person p LEFT JOIN dbo.Address a ON a.addressID=p.addressID AND a.isDeleted=0
                WHERE p.PersonId=@Person AND p.isDeleted=0", "@Person", user.PersonId))
            using (var reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                    throw new AccountProblem("Your profile is unavailable.");
                return new AccountProfile
                {
                    PersonId = user.PersonId,
                    FirstName = (string)reader["firstName"],
                    LastName = (string)reader["lastName"],
                    IdentityNumber = reader["idNumber"] as string,
                    Gender = reader["gender"] as string,
                    DateOfBirth = reader["dateOfBirth"] as DateTime? ,
                    Revision = (byte[])reader["RowVersion"],
                    AddressId = reader["addressID"] as int? ,
                    Street = reader["streetAddress"] as string,
                    Suburb = reader["suburb"] as string,
                    City = reader["city"] as string,
                    Province = reader["province"] as string,
                    PostalCode = reader["postalCode"] as string
                };
            }
        }

        public static void ValidateAddress(string street, string suburb, string city, string province, string postal)
        {
            if (string.IsNullOrWhiteSpace(street) && string.IsNullOrWhiteSpace(suburb) && string.IsNullOrWhiteSpace(city) && string.IsNullOrWhiteSpace(province) && string.IsNullOrWhiteSpace(postal))
                return;
            if (string.IsNullOrWhiteSpace(street))
                throw new AccountProblem("Enter the street address.");
            if (string.IsNullOrWhiteSpace(city))
                throw new AccountProblem("Enter the city.");
            if (string.IsNullOrWhiteSpace(province))
                throw new AccountProblem("Enter the province.");
            if (street.Trim().Length > 200)
                throw new AccountProblem("Street address exceeds 200 characters.");
            if ((suburb ?? "").Trim().Length > 100)
                throw new AccountProblem("Suburb exceeds 100 characters.");
            if (city.Trim().Length > 100)
                throw new AccountProblem("City exceeds 100 characters.");
            if (province.Trim().Length > 100)
                throw new AccountProblem("Province exceeds 100 characters.");
            if ((postal ?? "").Trim().Length > 20)
                throw new AccountProblem("Postal code exceeds 20 digits.");
            foreach (char digit in postal ?? "")
                if (digit < '0' || digit > '9')
                    throw new AccountProblem("Use digits in the postal code.");
        }

        public static int? InsertAddress(SqlConnection c, SqlTransaction tx, string street, string suburb, string city, string province, string postal)
        {
            ValidateAddress(street, suburb, city, province, postal);
            if (string.IsNullOrWhiteSpace(street))
                return null;
            using (var cmd = AccountStore.Command(c, tx, @"INSERT dbo.Address(streetAddress,suburb,city,province,postalCode)
                VALUES(@Street,@Suburb,@City,@Province,@Postal); SELECT CONVERT(INT,SCOPE_IDENTITY());", "@Street", street.Trim(), "@Suburb", Clean(suburb), "@City", city.Trim(), "@Province", province.Trim(), "@Postal", Clean(postal)))
                return (int)cmd.ExecuteScalar();
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        public static void Save(CurrentUser user, byte[] expected, string birthDate, string street, string suburb, string city, string province, string postal)
        {
            if (!AccountStore.IsEligible(user))
                throw new AccountProblem("Sign in to update your account.");
            var prior = Read(user);
            if (expected == null)
                throw new AccountProblem("Reload your personal details first.");
            DateTime? birth = prior.DateOfBirth;
            var gender = prior.Gender;
            if (SouthAfricanIdentityValidator.IsValid(prior.IdentityNumber))
            {
                birth = SouthAfricanIdentityValidator.ConfirmDateOfBirth(prior.IdentityNumber, birthDate);
                gender = SouthAfricanIdentityValidator.GetGender(prior.IdentityNumber);
            }
            else if ((birth.HasValue ? birth.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "") != (birthDate ?? ""))
                throw new AccountProblem("Ask reception to update your birth date.");
            ValidateAddress(street, suburb, city, province, postal);
            using (var c = AccountStore.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var account = AccountStore.Read(c, tx, user.AccountId, true);
                if (account == null || account.Status != "Active" || account.Stamp.ToString("D") != user.SecurityStamp)
                    throw new AccountProblem("Account changed; sign in again.");
                // Copy on write avoids altering an address referenced by another person.
                bool sameAddress = Clean(street) == Clean(prior.Street) && Clean(suburb) == Clean(prior.Suburb) && Clean(city) == Clean(prior.City) && Clean(province) == Clean(prior.Province) && Clean(postal) == Clean(prior.PostalCode);
                var address = sameAddress ? prior.AddressId : InsertAddress(c, tx, street, suburb, city, province, postal);
                using (var cmd = AccountStore.Command(c, tx, @"UPDATE dbo.Person SET dateOfBirth=@Birth,gender=@Gender,addressID=@Address
                    WHERE PersonId=@Person AND RowVersion=@Expected AND isDeleted=0;", "@Birth", birth, "@Gender", gender, "@Address", address, "@Person", user.PersonId, "@Expected", expected))
                    if (cmd.ExecuteNonQuery() != 1)
                        throw new AccountProblem("Your details changed; reload the page.");
                AccountStore.Event(c, tx, user.AccountId, "PersonalDetailsUpdated", "Succeeded");
                tx.Commit();
            }
        }

        public static void DisableLogin(CurrentUser user, string password, bool confirmed)
        {
            if (!confirmed)
                throw new AccountProblem("Confirm that you want to disable sign-in.");
            if (string.IsNullOrEmpty(password))
                throw new AccountProblem("Enter your current password.");
            var checkedAccount = AccountStore.Reauthenticate(user, password);
            using (var c = AccountStore.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var account = AccountStore.Read(c, tx, user.AccountId, true);
                if (account == null || account.Status != "Active" || account.Stamp != checkedAccount.Stamp)
                    throw new AccountProblem("Account changed; sign in again.");
                using (var cmd = AccountStore.Command(c, tx, "UPDATE dbo.Account SET AccountStatus='Disabled',UpdatedAtUtc=SYSUTCDATETIME() WHERE AccountId=@Id", "@Id", user.AccountId))
                    cmd.ExecuteNonQuery();
                AccountStore.Event(c, tx, user.AccountId, "AccountDisabledByOwner", "Succeeded");
                tx.Commit();
            }
        }
    }
}
