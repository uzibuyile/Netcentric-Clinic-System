using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ReservoirHillsClinic
{
    public sealed partial class AuthForm
    {
        private Panel authCanvas, authComposition, welcomePanel, authCard;
        private bool arranging, layoutQueued;

        private int AuthScale(int value)
        {
            return (int)Math.Round(value * DeviceDpi / 96F);
        }

        private void InitializeAuthLayout()
        {
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(880, 640);
            var workArea = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(1080, workArea.Width - 40), Math.Min(760, workArea.Height - 32));
            BackColor = Theme.Canvas;
            KeyPreview = true;
            CancelButton = null;
            AcceptButton = SaveButton;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape && Fields.Enabled)
                {
                    e.Handled = true;
                    Close();
                }
            };

            // The authentication screen has its own bounded layout. The record-editor
            // footer is not part of sign-in, recovery or verification.
            DetachDialogLayout();
            Footer.Visible = false;
            Feedback.Dock = DockStyle.None;
            Fields.Dock = DockStyle.Fill;
            Fields.Padding = Padding.Empty;
            Fields.BackColor = Color.White;
            Fields.AutoScroll = true;
            Fields.ControlAdded += (s, e) =>
            {
                StyleAuthField(e.Control);
                QueueAuthLayout();
            };
            Fields.Layout += (s, e) => QueueAuthLayout();

            var header = new Panel { Dock = DockStyle.Top, Height = AuthScale(88), BackColor = Color.White };
            var logo = new LogoControl { Location = new Point(AuthScale(28), AuthScale(14)), Size = new Size(AuthScale(94), AuthScale(56)), BackColor = Color.White };
            logo.Click += (s, e) => { if (Fields.Enabled) Home(); };
            header.Controls.Add(logo);
            var clinicName = new Label
            {
                Text = "Reservoir Hills Clinic",
                Font = new Font(Theme.Body.FontFamily, 15, FontStyle.Bold),
                ForeColor = Theme.Ink,
                Location = new Point(AuthScale(140), AuthScale(24)),
                Size = new Size(AuthScale(360), AuthScale(36)),
                TextAlign = ContentAlignment.MiddleLeft
            };
            header.Controls.Add(clinicName);

            authCanvas = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Canvas };
            authComposition = new Panel { BackColor = Theme.Canvas };
            welcomePanel = new Panel { BackColor = Theme.Canvas };
            var welcome = new Label
            {
                Text = "Welcome to\nReservoir Hills Clinic",
                Font = new Font(Theme.Body.FontFamily, 26, FontStyle.Bold),
                ForeColor = Theme.Ink,
                Location = Point.Empty,
                Size = new Size(AuthScale(360), AuthScale(146)),
                AccessibleName = "Welcome to Reservoir Hills Clinic"
            };
            var greeting = new Label
            {
                Text = "A simpler start to your clinic day.",
                Font = new Font(Theme.Body.FontFamily, 16),
                ForeColor = Theme.Primary,
                Location = new Point(0, AuthScale(156)),
                Size = new Size(AuthScale(360), AuthScale(68))
            };
            var introduction = new Label
            {
                Text = "Sign in to continue with your daily work and support patient care.",
                Font = new Font(Theme.Body.FontFamily, 11),
                ForeColor = Theme.Muted,
                Location = new Point(0, AuthScale(238)),
                Size = new Size(AuthScale(360), AuthScale(68))
            };
            welcomePanel.Controls.Add(welcome);
            welcomePanel.Controls.Add(greeting);
            welcomePanel.Controls.Add(introduction);

            authCard = new Panel { BackColor = Color.White, Padding = new Padding(AuthScale(28)), AccessibleName = "Account form" };
            authCard.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, authCard.Width - 1, authCard.Height - 1);
            };
            authCard.Controls.Add(Fields);
            authComposition.Controls.Add(welcomePanel);
            authComposition.Controls.Add(authCard);
            authCanvas.Controls.Add(authComposition);
            Controls.Add(authCanvas);
            Controls.Add(header);
            authCanvas.SizeChanged += (s, e) => ArrangeAuthentication();
            Shown += (s, e) => ArrangeAuthentication();
        }

        private void StyleAuthField(Control control)
        {
            if (control is LinkLabel)
            {
                var link = (LinkLabel)control;
                link.AutoSize = false;
                link.TextAlign = ContentAlignment.MiddleCenter;
            }
            foreach (var input in control.Controls.OfType<TextBox>())
                input.Font = new Font(Theme.Body.FontFamily, 11);
            var secret = control as SecretInput;
            if (secret != null)
            {
                secret.BorderStyle = BorderStyle.None;
                secret.Padding = new Padding(1);
                secret.Paint += (s, e) =>
                {
                    using (var pen = new Pen(Theme.Border))
                        e.Graphics.DrawRectangle(pen, 0, 0, secret.Width - 1, secret.Height - 1);
                };
            }
            ResizeField(control);
        }

        protected override void ResizeField(Control control)
        {
            // This override also runs for the base constructor's temporary heading.
            // It depends only on the already-created Fields panel.
            int width = Math.Max(AuthScale(220), Fields.ClientSize.Width - Fields.Padding.Horizontal - AuthScale(4));
            int bottom = 12;
            var label = control as Label;
            if (control is Button)
            {
                control.Width = Math.Min(AuthScale(248), width);
                control.Height = AuthScale(44);
                control.Margin = new Padding(Math.Max(0, (width - control.Width) / 2), 0, 0, AuthScale(10));
                return;
            }
            if (control == Feedback)
            {
                control.Height = AuthScale(22);
                bottom = 8;
            }
            else if (label != null)
            {
                if (control.Font.Size >= 18) { control.Height = AuthScale(44); bottom = 6; }
                else if (label.Text == "or") { control.Height = AuthScale(18); bottom = 10; }
                else if (control.Height >= AuthScale(90)) { bottom = 12; }
                else if (control.Height >= 38) { control.Height = AuthScale(40); bottom = 10; }
                else { control.Height = AuthScale(22); bottom = 6; }
            }
            else if (control is SecretInput) { control.Height = AuthScale(44); bottom = 18; }
            else if (control.Height <= 32) { control.Height = AuthScale(24); bottom = 6; }
            else { control.Height = AuthScale(44); bottom = 18; }
            control.Width = width;
            control.Margin = new Padding(0, 0, 0, AuthScale(bottom));
        }

        private void QueueAuthLayout()
        {
            if (arranging || layoutQueued || !IsHandleCreated || IsDisposed) return;
            layoutQueued = true;
            BeginInvoke(new Action(() =>
            {
                layoutQueued = false;
                if (!IsDisposed) ArrangeAuthentication();
            }));
        }

        private void ArrangeAuthentication()
        {
            if (arranging || authCanvas == null || authCard == null) return;
            arranging = true;
            try
            {
                int areaWidth = Math.Max(AuthScale(300), authCanvas.ClientSize.Width - AuthScale(64));
                int areaHeight = Math.Max(AuthScale(240), authCanvas.ClientSize.Height - AuthScale(40));
                int compositionWidth = Math.Min(AuthScale(1000), areaWidth);
                authComposition.SetBounds((authCanvas.ClientSize.Width - compositionWidth) / 2,
                    (authCanvas.ClientSize.Height - areaHeight) / 2, compositionWidth, areaHeight);
                bool twoColumns = compositionWidth >= AuthScale(760);
                int cardWidth = Math.Min(AuthScale(456), compositionWidth);
                int cardX = twoColumns ? compositionWidth - cardWidth : (compositionWidth - cardWidth) / 2;
                authCard.SetBounds(cardX, 0, cardWidth, areaHeight);
                foreach (Control control in Fields.Controls) ResizeField(control);
                int preferredHeight = Fields.GetPreferredSize(new Size(Fields.ClientSize.Width, 0)).Height + authCard.Padding.Vertical;
                int cardHeight = Math.Min(areaHeight, Math.Max(AuthScale(380), preferredHeight));
                authCard.SetBounds(cardX, (areaHeight - cardHeight) / 2, cardWidth, cardHeight);
                welcomePanel.Visible = twoColumns;
                if (twoColumns)
                {
                    int leftWidth = cardX - AuthScale(48);
                    int welcomeWidth = Math.Min(AuthScale(360), leftWidth);
                    int textTop = 0;
                    foreach (Label label in welcomePanel.Controls.OfType<Label>())
                    {
                        var textSize = TextRenderer.MeasureText(label.Text, label.Font, new Size(welcomeWidth, int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                        label.SetBounds(0, textTop, welcomeWidth, textSize.Height + AuthScale(4));
                        textTop = label.Bottom + AuthScale(22);
                    }
                    int welcomeHeight = textTop - AuthScale(22);
                    welcomePanel.SetBounds(0, Math.Max(AuthScale(12), (areaHeight - welcomeHeight) / 2), welcomeWidth, welcomeHeight);
                }
            }
            finally { arranging = false; }
        }
    }
}
