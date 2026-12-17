using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace clinic_management_web.Accounts
{
    public abstract class AccountPage : Page
    {
        protected abstract string Screen { get; }

        private const string FlowKey = "Account.PendingFlow";
        private CurrentUser user;
        protected AccountFlow Flow
        {
            get
            {
                return Session[FlowKey] as AccountFlow;
            }

            set
            {
                Session[FlowKey] = value;
            }
        }

        private Control Field(string name)
        {
            return Master.FindControl("MainContent").FindControl(name);
        }

        private string Input(string name)
        {
            var box = Field(name) as TextBox;
            return box == null ? "" : box.Text;
        }

        protected override void OnInit(EventArgs e)
        {
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            bool privatePage = Screen == "Manage" || Screen == "ManagePassword" || Screen == "ChangeEmail" || Screen == "ManageLogins";
            if (privatePage)
            {
                user = AuthenticationService.RequireAuthenticated(this);
                if (user == null)
                    return;
            }

            if (!IsPostBack)
            {
                var flash = AuthenticationService.ConsumeFlashMessage();
                if (flash != null)
                    Feedback(flash.Message, flash.IsSuccess);
                if (Screen == "Login")
                    AuthenticationService.RememberReturnUrl(this, Request.QueryString["ReturnUrl"]);
                if (Screen == "Confirm" || Screen == "VerifyPhoneNumber" || Screen == "ResetPassword")
                {
                    var flow = Flow;
                    if (flow == null)
                    {
                        Feedback("Start a verification request.", false);
                        Field("VerificationPanel").Visible = false;
                    }
                    else
                    {
                        ((Literal)Field("Destination")).Text = HttpUtility.HtmlEncode("Enter the code sent to " + Mask(flow.Destination) + ". It expires in 5 minutes.");
                        Field("NewPasswordPanel").Visible = (flow.Purpose == "ResetPassword" || flow.Purpose == "ActivateAccount") && flow.PasswordHash == null;
                    }
                }

                if (Screen == "Manage" && user != null)
                {
                    try
                    {
                        LoadSummary();
                    }
                    catch (Exception ex)
                    {
                        ShowFailure(ex);
                    }
                }

                if (Screen == "Forgot")
                    ((Literal)Field("RecoveryTitle")).Text = Activating ? "Activate your account" : "Reset your password";
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            var flow = Flow;
            var button = Field("ResendButton") as Button;
            if (flow != null && button != null)
            {
                button.Attributes["data-resend-cooldown"] = "true";
                button.Attributes["data-resend-seconds"] = Math.Max(0, (int)Math.Ceiling((flow.ResendAvailableAtUtc - DateTime.UtcNow).TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                button.Attributes["data-resend-storage-key"] = "OtpResend:" + flow.AccountId + ":" + flow.Purpose;
                var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                button.Attributes["data-resend-until"] = Math.Max(0, (long)(flow.ResendAvailableAtUtc - epoch).TotalMilliseconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            if (flow != null && Field("Destination") != null)
            {
                ((Literal)Field("Destination")).Text = HttpUtility.HtmlEncode("Enter the code sent to " + Mask(flow.Destination) + ".");
                if (flow.ExpiresAtUtc > DateTime.UtcNow)
                    DevelopmentOtpConsole.Render(this, flow.DevelopmentCode, flow.Channel);
                else
                    flow.DevelopmentCode = null;
            }

            if (Screen == "Manage" && IsPostBack && Request.Form["ctl00$MainContent$DeleteAccountButton"] != null)
            {
                var advanced = Field("AdvancedSettings") as System.Web.UI.HtmlControls.HtmlGenericControl;
                if (advanced != null)
                    advanced.Attributes["open"] = "open";
            }

            foreach (string name in new[] { "PrivacyAck", "DeleteConfirmation" })
            {
                var check = Field(name) as CheckBox;
                if (check != null) { check.InputAttributes["required"] = "required"; check.InputAttributes["aria-required"] = "true"; }
            }
            base.OnPreRender(e);
        }

        protected void Submit(object sender, EventArgs e)
        {
            try
            {
                if (AuthenticationService.CurrentUser == null || (Screen != "Login" && Screen != "Register" && Screen != "Forgot"))
                    if (!ValidateRequiredInput()) return;
                if (Screen == "Login")
                {
                    if (AuthenticationService.CurrentUser != null)
                    {
                        Go("~/account");
                        return;
                    }

                    CurrentUser signed;
                    try
                    {
                        signed = AccountStore.LoginChecked(Input("Identifier"), Input("Password"));
                    }
                    catch (AccountProblem ex)
                    {
                        if (ex.Message != "Verify your cellphone first." && ex.Message != "Verify your email first.")
                            throw;
                        var id = AccountStore.VerifyPasswordForContact(Input("Identifier"), Input("Password"));
                        string channel;
                        var destination = AccountStore.Normalize(Input("Identifier"), out channel);
                        var pending = Flow;
                        if (pending == null || pending.AccountId != id || pending.Destination != destination || pending.Purpose != "VerifyContact" || pending.ExpiresAtUtc <= DateTime.UtcNow)
                            Flow = SharedOtp.Send(id, destination, channel, "VerifyContact");
                        Go("~/Account/Confirm.aspx");
                        return;
                    }

                    Session.Remove(FlowKey);
                    AuthenticationService.SignIn(signed);
                    Go(AuthenticationService.GetPostLoginUrl(this));
                }
                else if (Screen == "Register")
                {
                    if (AuthenticationService.CurrentUser != null)
                        throw new ArgumentException("Sign out before registering.");
                    if (!((CheckBox)Field("PrivacyAck")).Checked)
                        throw new ArgumentException("Accept the privacy policy and terms.");
                    ValidateNewPassword();
                    long id = AccountStore.Register(Input("FirstName"), Input("LastName"), Input("IdNumber"), Input("Phone"), Input("Email"), ((DropDownList)Field("Race")).SelectedValue, Input("NewPassword"), Input("DateOfBirth"), Input("Street"), Input("Suburb"), Input("City"), Input("Province"), Input("PostalCode"));
                    string channel;
                    string email = AccountStore.Normalize(Input("Email"), out channel);
                    Flow = null;
                    Flow = SharedOtp.Send(id, email, "Email", "VerifyContact");
                    Go("~/Account/Confirm.aspx");
                }
                else if (Screen == "Forgot")
                {
                    if (AuthenticationService.CurrentUser != null)
                        throw new ArgumentException("Sign out before account recovery.");
                    Flow = null;
                    bool activation = Activating;
                    var id = AccountStore.FindForRecoveryChecked(Input("Identifier"), activation);
                    string channel;
                    string destination = AccountStore.Normalize(Input("Identifier"), out channel);
                    Flow = SharedOtp.Send(id, destination, channel, activation ? "ActivateAccount" : "ResetPassword");
                    Go("~/Account/Confirm.aspx");
                }
                else if (Screen == "Confirm" || Screen == "VerifyPhoneNumber" || Screen == "ResetPassword")
                    Verify();
                else if (Screen == "ManagePassword")
                    ChangePassword();
                else if (Screen == "ChangeEmail")
                    BeginContactChange();
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        private void ValidateNewPassword()
        {
            string password = Input("NewPassword");
            if (password.Length < 8)
                throw new AccountProblem("Use at least 8 password characters.");
            if (password.Length > 128)
                throw new AccountProblem("Password exceeds 128 characters.");
            bool upper = false, lower = false, digit = false;
            foreach (var ch in password)
            {
                upper |= char.IsUpper(ch);
                lower |= char.IsLower(ch);
                digit |= char.IsDigit(ch);
            }

            if (!upper)
                throw new AccountProblem("Add an uppercase letter.");
            if (!lower)
                throw new AccountProblem("Add a lowercase letter.");
            if (!digit)
                throw new AccountProblem("Add a number to your password.");
            if (password != Input("ConfirmPassword"))
                throw new AccountProblem("The passwords do not match.");
        }

        private void Verify()
        {
            var flow = Flow;
            if (flow == null)
                throw new ArgumentException("Start a verification request.");
            var hash = flow.PasswordHash;
            if ((flow.Purpose == "ResetPassword" || flow.Purpose == "ActivateAccount") && hash == null)
                ValidateNewPassword();
            SharedOtp.ConsumeChecked(flow, Input("Code"), (c, tx, a) =>
            {
                if (flow.Purpose == "ActivateAccount")
                {
                    if (a.Status != "PendingActivation" && !a.Reset)
                        throw new ArgumentException("Account is already activated.");
                    if (hash != null)
                        AccountStore.SetPassword(c, tx, a, hash, true);
                    else
                        AccountStore.ResetWithIdentity(c, tx, a, flow, Input("Code"), Input("NewPassword"), true);
                    SharedOtp.VerifyContact(c, tx, a, flow);
                }
                else if (flow.Purpose == "ResetPassword")
                {
                    if (a.Status != "Active")
                        throw new ArgumentException("Activate your clinic account.");
                    AccountStore.ResetWithIdentity(c, tx, a, flow, Input("Code"), Input("NewPassword"), false);
                }
                else
                    SharedOtp.VerifyContact(c, tx, a, flow);
            });
            Flow = null;
            AuthenticationService.SignOut(true);
            AuthenticationService.SetFlashMessage(flow.Purpose == "VerifyContact" ? "Your contact is verified. Sign in to continue." : flow.Purpose == "ActivateAccount" ? "Your account is activated. Sign in to continue." : flow.Purpose == "ResetPassword" ? "Your password is reset. Sign in to continue." : "Your contact is updated. Sign in to continue.", true);
            Go("~/Account/ResetPasswordConfirmation.aspx");
        }

        protected void Resend(object sender, EventArgs e)
        {
            try
            {
                var flow = Flow;
                if (flow == null)
                    throw new ArgumentException("Start a verification request.");
                if (flow.AccountId == 0)
                    throw new AccountProblem("Start a verification request.");
                Flow = SharedOtp.Send(flow.AccountId, flow.Destination, flow.Channel, flow.Purpose, flow.PasswordHash, flow.Stamp);
                Feedback("A new code has been requested. Only the newest code works.", true);
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        private void ChangePassword()
        {
            if (user == null)
                return;
            var a = AccountStore.Reauthenticate(user, Input("CurrentPassword"));
            ValidateNewPassword();
            using (var c = AccountStore.Open())
            using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                var fresh = AccountStore.Read(c, tx, a.AccountId, true);
                if (fresh == null || fresh.Stamp != a.Stamp || fresh.Stamp.ToString("D") != user.SecurityStamp || fresh.Status != "Active")
                    throw new ArgumentException("Account changed; sign in again.");
                using (var manager = new AccountUserManager(new IdentityAccountStore(c, tx)))
                {
                    var result = manager.ChangePasswordAsync(a.AccountId, Input("CurrentPassword"), Input("NewPassword")).GetAwaiter().GetResult();
                    if (!result.Succeeded)
                        throw new ArgumentException(string.Join(" ", result.Errors));
                }

                AccountStore.Event(c, tx, a.AccountId, "PasswordChanged", "Succeeded");
                tx.Commit();
            }

            AuthenticationService.SignOut(true);
            AuthenticationService.SetFlashMessage("Your password has been changed.", true);
            Go("~/sign-in");
        }

        private void BeginContactChange()
        {
            if (user == null)
                return;
            var a = AccountStore.Reauthenticate(user, Input("CurrentPassword"));
            string channel;
            string destination = AccountStore.Normalize(Input("Identifier"), out channel);
            if (destination == null || channel != "Email")
                throw new ArgumentException("Enter a valid email address.");
            if (!AccountStore.IsEligible(user))
                throw new ArgumentException("Account changed; sign in again.");
            Flow = SharedOtp.Send(user.AccountId, destination, channel, "ChangeContact", null, a.Stamp);
            Go("~/Account/Confirm.aspx");
        }

        private void LoadSummary()
        {
            var a = AccountStore.Get(user.AccountId);
            var profile = AccountProfileStore.Read(user);
            ViewState["Profile.Revision"] = profile.Revision;
            ((Literal)Field("PersonalDetailsNotice")).Text = SouthAfricanIdentityValidator.IsValid(profile.IdentityNumber) && (!profile.DateOfBirth.HasValue || string.IsNullOrEmpty(profile.Gender)) ? "<p class=\"account-muted\">Calculated from your ID. Check the birth year, then save your personal details.</p>" : "";
            ((HiddenField)Field("ProfileIdentity")).Value = profile.IdentityNumber ?? "";
            var date = profile.DateOfBirth ?? SouthAfricanIdentityValidator.GetDateOfBirth(profile.IdentityNumber);
            ((TextBox)Field("ProfileBirthDate")).Text = date.HasValue ? date.Value.ToString("yyyy-MM-dd") : "";
            ((TextBox)Field("ProfileBirthDate")).ReadOnly = !SouthAfricanIdentityValidator.IsValid(profile.IdentityNumber);
            ((TextBox)Field("ProfileGender")).Text = SouthAfricanIdentityValidator.GetGender(profile.IdentityNumber) ?? profile.Gender ?? "";
            ((TextBox)Field("ProfileStreet")).Text = profile.Street ?? "";
            ((TextBox)Field("ProfileSuburb")).Text = profile.Suburb ?? "";
            ((TextBox)Field("ProfileCity")).Text = profile.City ?? "";
            ((TextBox)Field("ProfileProvince")).Text = profile.Province ?? "";
            ((TextBox)Field("ProfilePostal")).Text = profile.PostalCode ?? "";
            ((Literal)Field("ContactSummary")).Text = "";

            Field("VerifyEmail").Visible = false;
            ((Literal)Field("Summary")).Text = "<p class=\"account-name\">" + HttpUtility.HtmlEncode(a.Name) + "</p><p>Current workspace: " + HttpUtility.HtmlEncode(user.Role == UserRole.SystemAdmin ? "System Administrator" : user.Role == UserRole.HospitalAdmin ? "Hospital Administrator" : user.Role.ToString()) + "</p>";
            ((Literal)Field("Summary")).Text += "<dl class=\"account-identity\"><dt>ID number</dt><dd>" + HttpUtility.HtmlEncode(profile.IdentityNumber ?? "Not provided") + "</dd></dl>";
            using (var c = AccountStore.Open())
            using (var cmd = AccountStore.Command(c, null, "SELECT IdentifierType,NormalizedValue,CanSignIn,VerifiedAtUtc FROM dbo.PersonContact WHERE PersonId=@Person ORDER BY IdentifierType", "@Person", user.PersonId))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    var type = (string)r["IdentifierType"];
                    bool verified = (bool)r["CanSignIn"] && r["VerifiedAtUtc"] != DBNull.Value;
                    ((Literal)Field("ContactSummary")).Text += "<div class=\"account-contact\"><span>" + (type == "Phone" ? "Cellphone" : "Email") + "</span><strong>" + HttpUtility.HtmlEncode((string)r["NormalizedValue"]) + "</strong><small>" + (type == "Phone" ? "Optional contact number" : verified ? "Verified" : "Verification required") + "</small></div>";
                    if (type == "Phone")
                    {
                        ((Literal)Field("ContactSummary")).Text += "<div class=\"phone-verification-unavailable\"><p class=\"field-help\" role=\"status\">Phone verification is currently not supported.</p><button type=\"button\" class=\"btn btn-outline-primary\" disabled aria-disabled=\"true\">Send code</button></div>";
                    }
                    if (type == "Email") Field("VerifyEmail").Visible = !verified;
                }

            if (string.IsNullOrWhiteSpace(a.Email))
                ((Literal)Field("ContactSummary")).Text += "<p class=\"account-muted\">No email address added.</p>";
            var workspaces = AccountStore.Workspaces(a);
            Field("SwitchButton").Visible = workspaces.Count > 1;
            ((Button)Field("SwitchButton")).Text = user.Role == UserRole.Patient ? "Switch to staff view" : "Switch to patient view";
            Field("Preferences").Visible = user.Role == UserRole.Patient;
            if (user.Role == UserRole.Patient)
                using (var c = AccountStore.Open())
                using (var cmd = AccountStore.Command(c, null, "SELECT AppointmentEmailEnabled FROM dbo.NotificationPreference WHERE PatientId=@Id", "@Id", int.Parse(user.Id)))
                {
                    var value = cmd.ExecuteScalar();
                    ((CheckBox)Field("AppointmentEmail")).Checked = value == null || Convert.ToBoolean(value);
                }
        }

        protected void SavePersonalDetails(object sender, EventArgs e)
        {
            try
            {
                var current = AuthenticationService.RequireAuthenticated(this);
                if (current == null)
                    return;
                AccountProfileStore.Save(current, ViewState["Profile.Revision"] as byte[], Input("ProfileBirthDate"), Input("ProfileStreet"), Input("ProfileSuburb"), Input("ProfileCity"), Input("ProfileProvince"), Input("ProfilePostal"));
                LoadSummary();
                Feedback("Your personal details are saved.", true);
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        protected void DeleteAccount(object sender, EventArgs e)
        {
            try
            {
                var current = AuthenticationService.RequireAuthenticated(this);
                if (current == null)
                    return;
                AccountProfileStore.DisableLogin(current, Input("DeletePassword"), ((CheckBox)Field("DeleteConfirmation")).Checked);
                Flow = null;
                AuthenticationService.SignOut(true);
                AuthenticationService.SetFlashMessage("Your sign-in is disabled. Your clinic records are retained.", true);
                Go("~/sign-in");
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        protected void SavePreferences(object sender, EventArgs e)
        {
            try
            {
                var current = AuthenticationService.RequireAuthenticated(this);
                if (current == null)
                    return;
                if (current.Role != UserRole.Patient)
                    throw new ArgumentException("Switch to your patient workspace.");
                using (var c = AccountStore.Open())
                using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
                using (var cmd = AccountStore.Command(c, tx, @"UPDATE dbo.NotificationPreference WITH(UPDLOCK,HOLDLOCK) SET AppointmentEmailEnabled=@Enabled WHERE PatientId=@Id;
                    IF @@ROWCOUNT=0 INSERT dbo.NotificationPreference(PatientId,AppointmentEmailEnabled) VALUES(@Id,@Enabled);", "@Id", int.Parse(current.Id), "@Enabled", ((CheckBox)Field("AppointmentEmail")).Checked))
                {
                    cmd.ExecuteNonQuery();
                    tx.Commit();
                }

                Feedback("Your appointment message preference is saved. Security codes are unaffected.", true);
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        protected void SwitchWorkspace(object sender, EventArgs e)
        {
            try
            {
                var current = AuthenticationService.RequireAuthenticated(this);
                if (current == null)
                    return;
                foreach (var workspace in AccountStore.Workspaces(AccountStore.Get(current.AccountId)))
                    if (workspace.Role != current.Role)
                    {
                        Session.Remove(FlowKey);
                        AuthenticationService.SignIn(workspace);
                        Go("~/portal");
                        return;
                    }

                Feedback("No other active workspace.", false);
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        protected void VerifyExistingContact(object sender, EventArgs e)
        {
            try
            {
                var current = AuthenticationService.RequireAuthenticated(this);
                if (current == null)
                    return;
                string type = ((Button)sender).CommandArgument;
                if (type != "Email") throw new AccountProblem("Verification is available by email only.");
                using (var c = AccountStore.Open())
                using (var cmd = AccountStore.Command(c, null, "SELECT NormalizedValue,VerifiedAtUtc,CanSignIn FROM dbo.PersonContact WHERE PersonId=@Person AND IdentifierType=@Type", "@Person", current.PersonId, "@Type", type))
                {
                    string contact;
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            throw new AccountProblem(type == "Phone" ? "Add a cellphone number first." : "Add an email address first.");
                        if (reader["VerifiedAtUtc"] != DBNull.Value && (bool)reader["CanSignIn"])
                            throw new AccountProblem(type == "Phone" ? "Cellphone is already verified." : "Email is already verified.");
                        contact = (string)reader["NormalizedValue"];
                    }

                    Flow = SharedOtp.Send(current.AccountId, contact, type, "VerifyContact", null, Guid.Parse(current.SecurityStamp));
                    Go("~/Account/Confirm.aspx");
                }
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }

        protected void SignOut(object sender, EventArgs e)
        {
            AuthenticationService.SignOut();
            Go("~/sign-in");
        }

        private void Feedback(string message, bool success)
        {
            var feedback = Field("Feedback") as Literal;
            if (feedback != null)
                feedback.Text = "<p class=\"account-feedback " + (success ? "account-success" : "account-error") + "\" role=\"" + (success ? "status" : "alert") + "\" aria-live=\"" + (success ? "polite" : "assertive") + "\">" + HttpUtility.HtmlEncode(message) + "</p>";
        }

        private void ShowFailure(Exception exception)
        {
            ErrorLogger.Log(exception, "Account." + Screen);
            string message = AccountFailureText.Describe(exception, Screen);
            string field = FailureField(exception);
            if (field != null && Field(field) != null)
            {
                FieldError(field, message);
                Feedback("Check the highlighted field and try again.", false);
            }
            else Feedback(message, false);
        }

        private bool ValidateRequiredInput()
        {
            string[] names = Screen == "Register" ? new[] { "FirstName", "LastName", "IdNumber", "Email", "NewPassword", "ConfirmPassword" }
                : Screen == "Login" ? new[] { "Identifier", "Password" }
                : Screen == "Forgot" ? new[] { "Identifier" }
                : Screen == "ManagePassword" ? new[] { "CurrentPassword", "NewPassword", "ConfirmPassword" }
                : Screen == "ChangeEmail" ? new[] { "Identifier", "CurrentPassword" }
                : new string[0];
            if ((Screen == "Confirm" || Screen == "ResetPassword" || Screen == "VerifyPhoneNumber") && Flow != null)
                names = (Flow.Purpose == "ResetPassword" || Flow.Purpose == "ActivateAccount") && Flow.PasswordHash == null
                    ? new[] { "Code", "NewPassword", "ConfirmPassword" } : new[] { "Code" };
            bool valid = true;
            foreach (string name in names)
                if (string.IsNullOrWhiteSpace(Input(name)))
                {
                    FieldError(name, RequiredMessage(name)); valid = false;
                }
            if (Screen == "Register" && !((CheckBox)Field("PrivacyAck")).Checked)
            { FieldError("PrivacyAck", "Acknowledge the privacy policy and terms before continuing."); valid = false; }
            if ((Screen == "Confirm" || Screen == "ResetPassword" || Screen == "VerifyPhoneNumber") && Flow != null && Input("Code").Length > 0
                && !System.Text.RegularExpressions.Regex.IsMatch(Input("Code"), @"\A[0-9]{6}\z"))
            { FieldError("Code", "Enter exactly 6 digits."); valid = false; }
            if (!valid) Feedback("Complete the required fields marked below.", false);
            return valid;
        }

        private static string RequiredMessage(string name)
        {
            switch (name)
            {
                case "FirstName": return "Enter your first name.";
                case "LastName": return "Enter your surname.";
                case "IdNumber": return "Enter your 13-digit South African ID number.";
                case "Email": case "Identifier": return "Enter your email address.";
                case "CurrentPassword": case "DeletePassword": return "Enter your current password.";
                case "NewPassword": return "Create a new password.";
                case "ConfirmPassword": return "Enter your new password again to confirm it.";
                case "Code": return "Enter the six-digit verification code.";
                default: return "Enter your password.";
            }
        }

        private void FieldError(string name, string message)
        {
            var field = Field(name) as WebControl;
            if (field == null) return;
            string id = field.ClientID + "_field_error";
            var attributes = field is CheckBox ? ((CheckBox)field).InputAttributes : field.Attributes;
            attributes["aria-invalid"] = "true";
            attributes["aria-describedby"] = ((attributes["aria-describedby"] ?? "") + " " + id).Trim();
            field.CssClass += " field-invalid";
            var output = Field(name + "Error") as Literal;
            if (output != null)
                output.Text = "<span id=\"" + id + "\" class=\"field-error\" data-server-field-error=\"true\" aria-live=\"polite\">" + HttpUtility.HtmlEncode(message) + "</span>";
        }

        private string FailureField(Exception exception)
        {
            // Never infer an input error from infrastructure failures or raw database text.
            if (!(exception is AccountProblem) && !(exception is ArgumentException)) return null;
            string message = exception.Message;
            if (message == "The passwords do not match.") return "ConfirmPassword";
            if (message == "Incorrect verification code.") return "Code";
            if (message == "Current password is incorrect.") return Screen == "Manage" ? "DeletePassword" : "CurrentPassword";
            if (message == "Incorrect password." || message == "Enter your password.") return "Password";
            if (message == "Accept the privacy policy and terms.") return "PrivacyAck";
            if (message == "Confirm that you want to disable sign-in.") return "DeleteConfirmation";
            if (message == "Enter your current password.") return Screen == "Manage" ? "DeletePassword" : "CurrentPassword";
            if (message == "Enter a valid South African ID.") return "IdNumber";
            if (message.Contains("first name")) return "FirstName";
            if (message.Contains("surname")) return "LastName";
            if (message == "Enter a valid cellphone number or leave it blank.") return "Phone";
            if (message == "Enter a valid email address." || message == "Enter your email address." || message == "Enter your registered email address.") return Screen == "Register" ? "Email" : "Identifier";
            if (message == "Use at least 8 password characters." || message == "Password exceeds 128 characters." || message == "Add an uppercase letter." || message == "Add a lowercase letter." || message == "Add a number to your password.") return Field("NewPassword") != null ? "NewPassword" : "Password";
            if (message == "Enter the street address.") return Screen == "Manage" ? "ProfileStreet" : "Street";
            if (message == "Enter the city.") return Screen == "Manage" ? "ProfileCity" : "City";
            if (message == "Enter the province.") return Screen == "Manage" ? "ProfileProvince" : "Province";
            if (message == "Use digits in the postal code.") return Screen == "Manage" ? "ProfilePostal" : "PostalCode";
            return null;
        }

        private void Go(string path)
        {
            Response.Redirect(ResolveUrl(path), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private bool Activating
        {
            get
            {
                return Request.QueryString["activate"] == "1" || Convert.ToString(RouteData.Values["activate"]) == "1";
            }
        }

        private static string Mask(string value)
        {
            int at = value.IndexOf('@');
            return at > 0 ? value.Substring(0, 1) + "***" + value.Substring(at) : "***" + value.Substring(Math.Max(0, value.Length - 4));
        }
    }
}
