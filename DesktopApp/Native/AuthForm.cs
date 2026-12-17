using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed partial class AuthForm : InputDialog
    {
        private AccountFlow flow;
        private string emailValue = "";
        private TextBox email, code;
        private SecretInput password, confirmation;
        private Label clock, development;
        private Button resend;
        private readonly Timer countdown = new Timer
        {
            Interval = 500
        };
        public CurrentUser SignedInUser { get; private set; }

        public AuthForm() : base("Sign in", "Sign in")
        {
            InitializeAuthLayout();
            countdown.Tick += (s, e) => Tick();
            countdown.Start();
            Home();
        }

        private void Clear(string title, string button)
        {
            Fields.Controls.Remove(SaveButton);
            Fields.Controls.Remove(Feedback);
            while (Fields.Controls.Count > 0)
                Fields.Controls[0].Dispose();
            Fields.AutoScrollPosition = Point.Empty;
            Text = title;
            SaveButton.Text = button;
            Feedback.Text = "";
            Add(Theme.Label(title, true));
            Add(Feedback);
            Feedback.ForeColor = Theme.Danger;
            flow = null;
            code = null;
            resend = null;
        }

        private void Home()
        {
            Clear("Sign in", "Sign in");
            email = TextField("Email address", emailValue, 254);
            var passwordRow = new Panel
            {
                Height = 30
            };
            var passwordLabel = Theme.Label("Password");
            passwordLabel.Dock = DockStyle.Left;
            passwordLabel.Width = 120;
            var forgot = Theme.Link("Reset password");
            forgot.Dock = DockStyle.Right;
            forgot.LinkClicked += (s, e) => Recovery(false);
            passwordRow.Controls.Add(passwordLabel);
            passwordRow.Controls.Add(forgot);
            Add(passwordRow);
            password = new SecretInput();
            Add(password);
            Add(SaveButton);
            var divider = Theme.Label("or");
            divider.TextAlign = ContentAlignment.MiddleCenter;
            Add(divider);
            var activate = Theme.Button("Activate account", true);
            activate.Click += (s, e) => Recovery(true);
            Add(activate);
            ReplaceSave(async () =>
            {
                emailValue = email.Text.Trim();
                string pass = password.Input.Text;
                if (!CheckInput(email, () => InputRules.Contact(emailValue, "Email", true)))
                    return;
                if (!CheckInput(password.Input, () =>
                {
                    if (string.IsNullOrEmpty(pass))
                        throw new ClinicProblem("Enter your password.");
                }))
                    return;
                AccountFlow pending = null;
                SignedInUser = null;
                if (await ExecuteWork(() =>
                {
                    try
                    {
                        SignedInUser = DesktopAuthentication.SignIn(emailValue, pass);
                    }
                    catch (AccountProblem ex)
                    {
                        if (ex.Message != "Verify your email first.")
                            throw;
                        pending = DesktopAuthentication.ResumeVerification(emailValue, pass);
                    }
                }))
                {
                    if (pending != null)
                        Verify(pending);
                    else if (SignedInUser != null)
                    {
                        DialogResult = DialogResult.OK;
                        Close();
                    }
                }
            });
        }

        private EventHandler saveHandler;
        private void ReplaceSave(Func<Task> action)
        {
            if (saveHandler != null)
                SaveButton.Click -= saveHandler;
            saveHandler = async (s, e) => await action();
            SaveButton.Click += saveHandler;
        }

        private void Recovery(bool activate)
        {
            if (email != null && !email.IsDisposed)
                emailValue = email.Text.Trim();
            Clear(activate ? "Activate account" : "Reset password", "Send code");
            Note(activate ? "Activate an account created at the clinic." : "Receive a code to reset your password.");
            email = TextField("Email address", emailValue, 254);
            Add(SaveButton);
            var back = Theme.Link("Return to sign in");
            back.LinkClicked += (s, e) => Home();
            Add(back);
            ReplaceSave(async () =>
            {
                emailValue = email.Text.Trim();
                if (!CheckInput(email, () => InputRules.Contact(emailValue, "Email", true)))
                    return;
                AccountFlow next = null;
                if (await ExecuteWork(() => next = DesktopAuthentication.BeginRecovery(emailValue, activate)))
                    Verify(next);
            });
        }

        private void Verify(AccountFlow next)
        {
            Clear("Verify your email", "Verify code");
            flow = next;
            Note("Enter the code sent to " + flow.Destination + ".");
            code = TextField("Verification code", "", 6, "digits");
            code.TextAlign = HorizontalAlignment.Center;
            clock = Theme.Label("");
            Add(clock);
            development = Theme.Label(string.IsNullOrEmpty(flow.DevelopmentCode) ? "" : "Development code: " + flow.DevelopmentCode);
            development.Visible = !string.IsNullOrEmpty(flow.DevelopmentCode);
            Add(development);
            if (flow.Purpose == "ActivateAccount" || flow.Purpose == "ResetPassword")
            {
                password = Password("New password", true);
                confirmation = Password("Confirm password");
                Note("Use at least 8 characters, with an uppercase letter, a lowercase letter and a number.");
            }

            Add(SaveButton);
            resend = Theme.Button("Resend code", true);
            resend.Click += async (s, e) =>
            {
                var current = flow;
                AccountFlow renewed = null;
                if (await ExecuteWork(() => renewed = DesktopAuthentication.Resend(current)))
                {
                    flow = renewed;
                    development.Text = string.IsNullOrEmpty(flow.DevelopmentCode) ? "" : "Development code: " + flow.DevelopmentCode;
                    development.Visible = !string.IsNullOrEmpty(flow.DevelopmentCode);
                    code.Clear();
                    Tick();
                }
            };
            Add(resend);
            var back = Theme.Link("Return to sign in");
            back.LinkClicked += (s, e) => Home();
            Add(back);
            ReplaceSave(async () =>
            {
                string entered = code.Text;
                string chosen = flow.Purpose == "VerifyContact" ? null : password.Input.Text;
                if (!CheckInput(code, () => InputRules.Code(entered)))
                    return;
                if (chosen != null)
                {
                    if (!CheckInput(password.Input, () => DesktopAuthentication.ValidatePassword(chosen)))
                        return;
                    if (chosen != confirmation.Input.Text)
                    {
                        ShowError("Passwords do not match.", confirmation.Input);
                        return;
                    }
                }

                var current = flow;
                if (await ExecuteWork(() => DesktopAuthentication.Complete(current, entered, chosen)))
                {
                    Home();
                    Feedback.ForeColor = Theme.Success;
                    Feedback.Text = "Email verified. You can sign in now.";
                }
            });
            Tick();
        }

        private void Tick()
        {
            if (flow == null || code == null || code.IsDisposed)
                return;
            int seconds = Math.Max(0, (int)Math.Ceiling((flow.ResendAvailableAtUtc - DateTime.UtcNow).TotalSeconds));
            resend.Enabled = seconds == 0 && Fields.Enabled;
            resend.Text = seconds == 0 ? "Resend code" : "Resend in " + seconds + "s";
            var remaining = flow.ExpiresAtUtc - DateTime.UtcNow;
            clock.Text = remaining <= TimeSpan.Zero ? "Code expired. Request a new code." : "Code expires in " + remaining.ToString(@"m\:ss");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                countdown.Dispose();
                Footer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
