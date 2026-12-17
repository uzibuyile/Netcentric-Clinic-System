using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public static class AccountScreens
    {
        public static async Task<bool> Show(IWin32Window owner, CurrentUser actor)
        {
            var profile = await Task.Run(() => AccountProfileStore.Read(actor));
            bool signOut = false;
            using (var menu = new InputDialog("My account", "Close"))
            {
                menu.Note(actor.DisplayName + " · " + DesktopSession.RoleTitle(actor.Role));
                menu.Note(actor.Email);
                var personal = Theme.Button("Personal details", true);
                menu.Add(personal);
                personal.Click += (s, e) =>
                {
                    using (var dialog = new InputDialog("Personal details"))
                    {
                        dialog.Note(profile.FirstName + " " + profile.LastName + " · " + profile.Gender);
                        var birth = dialog.TextField("Date of birth (yyyy-mm-dd)", profile.DateOfBirth?.ToString("yyyy-MM-dd"), 10, "date");
                        var street = dialog.TextField("Street address (optional)", profile.Street, 200);
                        var suburb = dialog.TextField("Suburb", profile.Suburb, 100);
                        var city = dialog.TextField("City", profile.City, 100);
                        var province = dialog.TextField("Province", profile.Province, 100);
                        var postal = dialog.TextField("Postal code", profile.PostalCode, 20, "digits");
                        birth.ReadOnly = !SouthAfricanIdentityValidator.IsValid(profile.IdentityNumber);
                        dialog.ValidateInput(birth, () =>
                        {
                            if (!birth.ReadOnly)
                                SouthAfricanIdentityValidator.ConfirmDateOfBirth(profile.IdentityNumber, birth.Text);
                        });
                        dialog.ValidateInput(street, () => AccountProfileStore.ValidateAddress(street.Text, suburb.Text, city.Text, province.Text, postal.Text));
                        dialog.OnSave(() =>
                        {
                            string b = birth.Text, st = street.Text, su = suburb.Text, c = city.Text, p = province.Text, po = postal.Text;
                            return () => AccountProfileStore.Save(actor, profile.Revision, b, st, su, c, p, po);
                        });
                        if (dialog.ShowDialog(menu) == DialogResult.OK)
                            menu.Close();
                    }
                };
                var password = Theme.Button("Change password", true);
                menu.Add(password);
                password.Click += (s, e) =>
                {
                    using (var dialog = new InputDialog("Change password"))
                    {
                        var old = dialog.Password("Current password");
                        var next = dialog.Password("New password", true);
                        var confirm = dialog.Password("Confirm password");
                        dialog.Note("Use at least 8 characters, with an uppercase letter, a lowercase letter and a number.");
                        dialog.ValidateInput(old.Input, () => InputRules.RequiredPassword(old.Input.Text));
                        dialog.ValidateInput(next.Input, () => DesktopAuthentication.ValidatePassword(next.Input.Text));
                        dialog.ValidateInput(confirm.Input, () =>
                        {
                            if (next.Input.Text != confirm.Input.Text)
                                throw new ClinicProblem("Passwords do not match.");
                        });
                        dialog.OnSave(() =>
                        {
                            string before = old.Input.Text, after = next.Input.Text;
                            if (after != confirm.Input.Text)
                                throw new ClinicProblem("Passwords do not match.");
                            return () => DesktopAuthentication.ChangePassword(actor, before, after);
                        });
                        if (dialog.ShowDialog(menu) == DialogResult.OK)
                        {
                            signOut = true;
                            menu.Close();
                        }
                    }
                };
                var email = Theme.Button("Change email address", true);
                menu.Add(email);
                email.Click += async (s, e) =>
                {
                    AccountFlow flow = null;
                    using (var dialog = new InputDialog("Change email address", "Send code"))
                    {
                        var destination = dialog.TextField("New email address", "", 254);
                        var proof = dialog.Password("Current password");
                        dialog.Note("Verify your new email address before it replaces the current one.");
                        dialog.ValidateInput(destination, () => InputRules.Contact(destination.Text, "Email", true));
                        dialog.ValidateInput(proof.Input, () => InputRules.RequiredPassword(proof.Input.Text));
                        dialog.OnSave(() =>
                        {
                            string value = destination.Text, pass = proof.Input.Text;
                            return () => flow = DesktopAuthentication.BeginEmailChange(actor, pass, value);
                        });
                        if (dialog.ShowDialog(menu) != DialogResult.OK)
                            return;
                    }

                    if (await VerifyEmail(menu, flow))
                    {
                        signOut = true;
                        menu.Close();
                    }
                };
                var advanced = Theme.Link("Advanced account settings");
                menu.Add(advanced);
                advanced.LinkClicked += (s, e) =>
                {
                    using (var dialog = new InputDialog("Delete account", "Disable sign-in"))
                    {
                        dialog.Note("This disables your sign-in on both applications. Clinic records are retained.");
                        var proof = dialog.Password("Current password");
                        var confirm = dialog.Check("Disable my sign-in account");
                        dialog.ValidateInput(proof.Input, () => InputRules.RequiredPassword(proof.Input.Text));
                        dialog.ValidateInput(confirm, () =>
                        {
                            if (!confirm.Checked)
                                throw new ClinicProblem("Confirm that you want to disable sign-in.");
                        });
                        dialog.OnSave(() =>
                        {
                            string pass = proof.Input.Text;
                            bool agreed = confirm.Checked;
                            return () => AccountProfileStore.DisableLogin(actor, pass, agreed);
                        });
                        if (dialog.ShowDialog(menu) == DialogResult.OK)
                        {
                            signOut = true;
                            menu.Close();
                        }
                    }
                };
                menu.OnSave(() => () =>
                {
                });
                menu.ShowDialog(owner);
            }

            return signOut;
        }

        private static Task<bool> VerifyEmail(IWin32Window owner, AccountFlow initial)
        {
            var flow = initial;
            using (var dialog = new InputDialog("Verify new email", "Verify code"))
            using (var timer = new Timer
            {
                Interval = 500
            }

            )
            {
                dialog.Note("Enter the code sent to " + flow.Destination + ".");
                var code = dialog.TextField("Verification code", "", 6, "digits");
                var clock = Theme.Label("");
                dialog.Add(clock);
                var dev = Theme.Label(string.IsNullOrEmpty(flow.DevelopmentCode) ? "" : "Development code: " + flow.DevelopmentCode);
                dev.Visible = !string.IsNullOrEmpty(flow.DevelopmentCode);
                dialog.Add(dev);
                var resend = Theme.Button("Resend code", true);
                dialog.Add(resend);
                bool sending = false;
                Action updateClock = () =>
                {
                    int seconds = Math.Max(0, (int)Math.Ceiling((flow.ResendAvailableAtUtc - DateTime.UtcNow).TotalSeconds));
                    resend.Enabled = seconds == 0 && !sending;
                    resend.Text = seconds == 0 ? "Resend code" : "Resend in " + seconds + "s";
                    var left = flow.ExpiresAtUtc - DateTime.UtcNow;
                    clock.Text = left <= TimeSpan.Zero ? "Code expired. Request a new code." : "Code expires in " + left.ToString(@"m\:ss");
                };
                timer.Tick += (s, e) => updateClock();
                resend.Click += async (s, e) =>
                {
                    sending = true;
                    updateClock();
                    try
                    {
                        var current = flow;
                        var result = await dialog.Read(() => DesktopAuthentication.Resend(current));
                        if (result == null || !result.Succeeded)
                            return;
                        flow = result.Value;
                        code.Clear();
                        dev.Text = string.IsNullOrEmpty(flow.DevelopmentCode) ? "" : "Development code: " + flow.DevelopmentCode;
                        dev.Visible = !string.IsNullOrEmpty(flow.DevelopmentCode);
                    }
                    catch (Exception ex)
                    {
                        dialog.ShowError(Failure.Message(ex));
                    }
                    finally
                    {
                        sending = false;
                        if (!dialog.IsDisposed)
                            updateClock();
                    }
                };
                dialog.ValidateInput(code, () => InputRules.Code(code.Text));
                dialog.OnSave(() =>
                {
                    string value = code.Text;
                    var current = flow;
                    if (value.Length != 6)
                        throw new ClinicProblem("Enter the six-digit verification code.");
                    return () => DesktopAuthentication.Complete(current, value, null);
                });
                updateClock();
                timer.Start();
                return Task.FromResult(dialog.ShowDialog(owner) == DialogResult.OK);
            }
        }
    }
}
