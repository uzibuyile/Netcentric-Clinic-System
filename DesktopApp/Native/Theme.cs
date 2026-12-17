using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace ReservoirHillsClinic
{
    public static class Theme
    {
        public static readonly Color Primary = ColorTranslator.FromHtml("#009EFF"), Canvas = ColorTranslator.FromHtml("#F7FBFE"), Ink = ColorTranslator.FromHtml("#232225"), Muted = ColorTranslator.FromHtml("#6B7280"), Border = ColorTranslator.FromHtml("#E9E8EB"), Danger = ColorTranslator.FromHtml("#B23A3A"), Success = ColorTranslator.FromHtml("#168B4C");
        public static readonly Font Body = new Font("Segoe UI", 10F), Heading = new Font("Segoe UI", 22F, FontStyle.Bold);
        public static Label Label(string text, bool heading = false)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Height = heading ? 52 : 30,
                ForeColor = Ink,
                Font = heading ? Heading : Body,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        public static Button Button(string text, bool outline = false)
        {
            var b = new ClinicButton
            {
                Text = text,
                AutoSize = false,
                Height = 42,
                Width = 150,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = outline ? Color.White : Primary,
                ForeColor = outline ? Primary : Color.White,
                Font = new Font(Body, FontStyle.Bold),
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderColor = outline ? Primary : b.BackColor;
            b.FlatAppearance.BorderSize = outline ? 1 : 0;
            return b;
        }

        public static LinkLabel Link(string text)
        {
            return new LinkLabel
            {
                Text = text,
                Height = 28,
                AutoSize = true,
                Font = Body,
                LinkColor = ColorTranslator.FromHtml("#0384F5"),
                ActiveLinkColor = Primary,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
        }

        public static string Friendly(string text)
        {
            if (text == "appointmentID")
                return "Appointment number";
            if (text == "SystemAdmin")
                return "System Administrator";
            if (text == "HospitalAdmin")
                return "Hospital Administrator";
            var names = new Dictionary<string, string>
            {
                {
                    "RecordId",
                    "Record"
                },
                {
                    "staffNumber",
                    "Staff number"
                },
                {
                    "patientNumber",
                    "Patient number"
                },
                {
                    "Name",
                    "Name"
                },
                {
                    "AccountStatus",
                    "Sign-in"
                },
                {
                    "staffRole",
                    "Role"
                },
                {
                    "staffStatus",
                    "Status"
                },
                {
                    "patientStatus",
                    "Status"
                },
                {
                    "dateOfBirth",
                    "Date of birth"
                },
                {
                    "gender",
                    "Gender"
                },
                {
                    "race",
                    "Race"
                },
                {
                    "Phone",
                    "Cellphone"
                },
                {
                    "specialization",
                    "Specialisation"
                },
                {
                    "availabilityStatus",
                    "Availability"
                },
                {
                    "shiftName",
                    "Shift"
                },
                {
                    "adminType",
                    "Administrator type"
                },
                {
                    "appointmentTime",
                    "Time"
                },
                {
                    "appointmentDate",
                    "Date"
                },
                {
                    "appointmentStatus",
                    "Status"
                },
                {
                    "bookingChannel",
                    "Booked through"
                },
                {
                    "consultationDescription",
                    "Consultation"
                },
                {
                    "consultationStatus",
                    "Status"
                },
                {
                    "dueDate",
                    "Due date"
                },
                {
                    "taskStatus",
                    "Status"
                },
                {
                    "taskTitle",
                    "Task"
                },
                {
                    "requestReason",
                    "Reason"
                },
                {
                    "requestStatus",
                    "Status"
                },
                {
                    "fileNumber",
                    "File number"
                },
                {
                    "streetAddress",
                    "Street address"
                },
                {
                    "postalCode",
                    "Postal code"
                },
                {
                    "medicationName",
                    "Medication"
                }
            };
            string value;
            return names.TryGetValue(text, out value) ? value : Regex.Replace(text, "([a-z])([A-Z])", "$1 $2");
        }

        public static DataGridView Grid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoGenerateColumns = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                GridColor = Border,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                Font = Body
            };
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Canvas,
                ForeColor = Muted,
                Font = new Font(Body, FontStyle.Bold),
                Padding = new Padding(6)
            };
            grid.ColumnHeadersHeight = 42;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.RowTemplate.Height = 42;
            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                Padding = new Padding(6),
                SelectionBackColor = Color.FromArgb(224, 242, 255),
                SelectionForeColor = Ink,
                ForeColor = Ink,
                NullValue = "—"
            };
            grid.CellFormatting += (s, e) =>
            {
                if (e.Value is TimeSpan)
                {
                    e.Value = ((TimeSpan)e.Value).ToString(@"hh\:mm");
                    e.FormattingApplied = true;
                }
                else if (e.Value is DateTime)
                {
                    e.Value = ((DateTime)e.Value).ToString("dd MMM yyyy");
                    e.FormattingApplied = true;
                }
                else if (e.Value is string && new[]
                {
                    "CheckedIn",
                    "InProgress",
                    "PendingActivation",
                    "SystemAdmin",
                    "HospitalAdmin",
                    "FullDay",
                    "OnLeave",
                    "PendingDeletion"
                }.Contains((string)e.Value))
                {
                    e.Value = Friendly((string)e.Value);
                    e.FormattingApplied = true;
                }
            };
            return grid;
        }

        public static void Bind(DataGridView grid, DataTable table, IEnumerable<string> columns = null)
        {
            grid.DataSource = null;
            grid.Columns.Clear();
            foreach (string column in columns ?? table.Columns.Cast<DataColumn>().Select(c => c.ColumnName))
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = column, DataPropertyName = column, HeaderText = Friendly(column), MinimumWidth = 105, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.DataSource = table;
        }
    }

    internal sealed class ClinicButton : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rectangle = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);
            using (var path = new GraphicsPath())
            {
                const float diameter = 18;
                path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
                path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
                path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
                path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
                using (var brush = new SolidBrush(Enabled ? BackColor : Theme.Canvas))
                    e.Graphics.FillPath(brush, path);
                if (FlatAppearance.BorderSize > 0)
                    using (var pen = new Pen(Enabled ? FlatAppearance.BorderColor : Theme.Border))
                        e.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -6, -6));
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width < 20 || Height < 20)
                return;
            using (var path = new GraphicsPath())
            {
                const int diameter = 18;
                path.AddArc(0, 0, diameter, diameter, 180, 90);
                path.AddArc(Width - diameter, 0, diameter, diameter, 270, 90);
                path.AddArc(Width - diameter, Height - diameter, diameter, diameter, 0, 90);
                path.AddArc(0, Height - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
                var old = Region;
                Region = new Region(path);
                if (old != null)
                    old.Dispose();
            }
        }
    }

    public sealed class LogoControl : Control
    {
        private readonly List<Tuple<GraphicsPath, Color, bool>> paths = new List<Tuple<GraphicsPath, Color, bool>>();
        public LogoControl()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
            Size = new Size(92, 54);
            Cursor = Cursors.Hand;
            AccessibleName = "Clinic home";
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Clinic.Logo.svg"))
            {
                var doc = XDocument.Load(stream);
                foreach (var element in doc.Root.Elements())
                {
                    var tokens = Regex.Matches((string)element.Attribute("d"), @"[MCLHZ]|-?\d+(?:\.\d+)?").Cast<Match>().Select(m => m.Value).ToArray();
                    int i = 0;
                    char op = 'M';
                    var point = new PointF();
                    var path = new GraphicsPath();
                    Func<float> number = () => float.Parse(tokens[i++], CultureInfo.InvariantCulture);
                    while (i < tokens.Length)
                    {
                        if (char.IsLetter(tokens[i][0]))
                            op = tokens[i++][0];
                        if (op == 'Z')
                        {
                            path.CloseFigure();
                            continue;
                        }

                        if (op == 'M')
                        {
                            point = new PointF(number(), number());
                            path.StartFigure();
                            op = 'L';
                        }
                        else if (op == 'C')
                        {
                            var p1 = new PointF(number(), number());
                            var p2 = new PointF(number(), number());
                            var end = new PointF(number(), number());
                            path.AddBezier(point, p1, p2, end);
                            point = end;
                        }
                        else
                        {
                            var end = op == 'H' ? new PointF(number(), point.Y) : new PointF(number(), number());
                            path.AddLine(point, end);
                            point = end;
                        }
                    }

                    bool stroke = element.Attribute("stroke") != null;
                    paths.Add(Tuple.Create(path, ColorTranslator.FromHtml((string)element.Attribute(stroke ? "stroke" : "fill")), stroke));
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(Width / 800F, Height / 440F);
            e.Graphics.TranslateTransform((Width - 800 * scale) / 2, (Height - 440 * scale) / 2);
            e.Graphics.ScaleTransform(scale, scale);
            e.Graphics.TranslateTransform(-260, -40);
            foreach (var item in paths)
                if (item.Item3)
                {
                    using (var p = new Pen(item.Item2, 15)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    }

                    )
                        e.Graphics.DrawPath(p, item.Item1);
                }
                else
                    using (var b = new SolidBrush(item.Item2))
                        e.Graphics.FillPath(b, item.Item1);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                foreach (var item in paths)
                    item.Item1.Dispose();
            base.Dispose(disposing);
        }
    }

    public sealed class SecretInput : Panel
    {
        public readonly TextBox Input;
        public SecretInput()
        {
            Height = 40;
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;
            Input = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Body,
                UseSystemPasswordChar = true,
                MaxLength = 128,
                Location = new Point(10, 9),
                Width = 300,
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right
            };
            var eye = new Button
            {
                Dock = DockStyle.Right,
                Width = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                TabStop = false,
                AccessibleName = "Show password"
            };
            eye.FlatAppearance.BorderSize = 0;
            eye.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = new Pen(Theme.Primary, 1.5F))
                {
                    e.Graphics.DrawEllipse(p, 9, 14, 20, 11);
                    e.Graphics.DrawEllipse(p, 16, 17, 6, 6);
                    if (Input.UseSystemPasswordChar)
                        e.Graphics.DrawLine(p, 8, 12, 30, 28);
                }
            };
            eye.Click += (s, e) =>
            {
                Input.UseSystemPasswordChar = !Input.UseSystemPasswordChar;
                eye.AccessibleName = Input.UseSystemPasswordChar ? "Show password" : "Hide password";
                eye.Invalidate();
                Input.Focus();
            };
            Controls.Add(Input);
            Controls.Add(eye);
            Resize += (s, e) => Input.Width = Math.Max(20, ClientSize.Width - 58);
        }
    }

    public class InputDialog : Form
    {
        protected readonly FlowLayoutPanel Fields;
        protected readonly Label Feedback;
        protected readonly Button SaveButton;
        protected readonly Panel Footer;
        private readonly Panel dialogCard;
        private readonly Label dialogHeading;
        private readonly Button cancelButton;
        private readonly bool closeOnly;
        private readonly List<Tuple<Control, Action>> validators = new List<Tuple<Control, Action>>();
        private bool defaultLayout = true, arrangingDialog, dialogLayoutQueued, working;

        public InputDialog(string title, string action = "Save")
        {
            Text = title;
            Font = Theme.Body;
            BackColor = Theme.Canvas;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(780, 760);
            MinimumSize = new Size(560, 440);
            AutoScaleMode = AutoScaleMode.Dpi;
            closeOnly = action == "Close";
            dialogCard = new Panel
            {
                BackColor = Color.White,
                Padding = new Padding(28, 22, 28, 18),
                AccessibleName = title + " form"
            };
            Fields = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 0, 4, 12),
                BackColor = Color.White
            };
            Footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = closeOnly ? 62 : 92,
                BackColor = Color.White
            };
            Feedback = Theme.Label("");
            Feedback.Height = 26;
            Feedback.ForeColor = Theme.Danger;
            Feedback.AutoEllipsis = true;
            Feedback.Visible = !closeOnly;
            Feedback.AccessibleName = "Form message";
            SaveButton = Theme.Button(action);
            cancelButton = Theme.Button("Cancel", true);
            cancelButton.Visible = !closeOnly;
            cancelButton.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Footer.Controls.Add(Feedback);
            Footer.Controls.Add(SaveButton);
            Footer.Controls.Add(cancelButton);
            dialogCard.Controls.Add(Fields);
            dialogCard.Controls.Add(Footer);
            dialogHeading = Theme.Label(title, true);
            dialogHeading.Dock = DockStyle.Top;
            dialogHeading.Height = 64;
            dialogCard.Controls.Add(dialogHeading);
            Controls.Add(dialogCard);
            Fields.SizeChanged += (s, e) =>
            {
                foreach (Control control in Fields.Controls)
                    ResizeField(control);
                QueueDialogLayout();
            };
            Fields.Layout += (s, e) => QueueDialogLayout();
            SizeChanged += (s, e) => ArrangeDialog();
            Shown += (s, e) => ArrangeDialog();
            AcceptButton = SaveButton;
            CancelButton = closeOnly ? SaveButton : cancelButton;
            if (closeOnly)
                SaveButton.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            FormClosing += (s, e) =>
            {
                if (working)
                {
                    e.Cancel = true;
                    ShowError("Wait for the current operation to finish.");
                }
            };
            ArrangeDialog();
        }

        private int DialogScale(int value)
        {
            return (int)Math.Round(value * DeviceDpi / 96F);
        }

        // Authentication supplies its own two-column composition.
        protected void DetachDialogLayout()
        {
            defaultLayout = false;
            dialogCard.Controls.Remove(Fields);
            dialogCard.Controls.Remove(Footer);
            Controls.Remove(dialogCard);
            dialogCard.Dispose();
        }

        private void QueueDialogLayout()
        {
            if (!defaultLayout || arrangingDialog || dialogLayoutQueued || !IsHandleCreated || IsDisposed)
                return;
            dialogLayoutQueued = true;
            BeginInvoke(new Action(() =>
            {
                dialogLayoutQueued = false;
                if (!IsDisposed)
                    ArrangeDialog();
            }));
        }

        private void ArrangeDialog()
        {
            if (!defaultLayout || arrangingDialog || dialogCard == null || Fields == null)
                return;
            arrangingDialog = true;
            try
            {
                int gap = DialogScale(24);
                int width = Math.Max(DialogScale(380), Math.Min(DialogScale(680), ClientSize.Width - gap * 2));
                bool widthChanged = dialogCard.Width != width;
                var scroll = Fields.AutoScrollPosition;
                // FlowLayoutPanel retains its old virtual width after a wide
                // dialog shrinks. Recalculate it rather than showing a stale
                // horizontal scrollbar beside fields that already fit.
                if (widthChanged)
                    Fields.AutoScroll = false;
                dialogCard.Width = width;
                foreach (Control control in Fields.Controls)
                    ResizeField(control);
                int naturalHeight = Fields.Padding.Vertical + Fields.Controls.Cast<Control>()
                    .Where(control => control.Visible || !IsHandleCreated && control.Parent == Fields)
                    .Sum(control => control.Height + control.Margin.Vertical);
                int height = Math.Min(Math.Max(DialogScale(200), ClientSize.Height - gap * 2),
                    Math.Max(DialogScale(260), naturalHeight + Footer.Height + dialogHeading.Height + dialogCard.Padding.Vertical));
                dialogCard.Bounds = new Rectangle(Math.Max(0, (ClientSize.Width - width) / 2),
                    Math.Max(gap, (ClientSize.Height - height) / 2), width, height);
                int buttonWidth = DialogScale(136), buttonHeight = DialogScale(42), buttonGap = DialogScale(12);
                int top = closeOnly ? DialogScale(12) : DialogScale(40);
                Feedback.SetBounds(0, 0, Footer.ClientSize.Width, DialogScale(26));
                int right = Footer.ClientSize.Width;
                if (!closeOnly)
                {
                    cancelButton.SetBounds(right - buttonWidth, top, buttonWidth, buttonHeight);
                    right -= buttonWidth + buttonGap;
                }
                SaveButton.SetBounds(right - buttonWidth, top, buttonWidth, buttonHeight);
                if (widthChanged)
                {
                    Fields.AutoScroll = true;
                    Fields.AutoScrollPosition = new Point(0, -scroll.Y);
                }
            }
            finally
            {
                arrangingDialog = false;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ArrangeDialog();
        }

        protected virtual void ResizeField(Control control)
        {
            int width = Math.Max(DialogScale(200), Fields.ClientSize.Width - Fields.Padding.Horizontal - DialogScale(20));
            control.Width = control is Button ? Math.Min(DialogScale(248), width) : width;
            if (control is LinkLabel)
                ((LinkLabel)control).AutoSize = false;
        }

        public void ValidateInput(Control input, Action validate)
        {
            validators.Add(Tuple.Create(input, validate));
        }

        public bool CheckInput(Control input, Action validate)
        {
            try
            {
                validate();
                return true;
            }
            catch (Exception ex)
            {
                ShowError(Failure.Message(ex), input);
                return false;
            }
        }

        public void ShowError(string message, Control input = null)
        {
            Feedback.ForeColor = Theme.Danger;
            Feedback.Text = Regex.Replace(message ?? "", @"\s+", " ").Trim();
            Feedback.AccessibleDescription = Feedback.Text;
            if (input != null && input.CanFocus)
            {
                Fields.ScrollControlIntoView(input.Parent == Fields ? input : input.Parent);
                input.Focus();
            }
        }

        public void Add(Control control)
        {
            control.Margin = new Padding(0, 0, 0, control is Label && !(control is LinkLabel) && control.Height <= 30 ? 4 : 14);
            ResizeField(control);
            Fields.Controls.Add(control);
        }

        public void Note(string text)
        {
            var label = Theme.Label(text);
            label.ForeColor = Theme.Muted;
            label.Height = 44;
            Add(label);
        }

        public TextBox TextField(string label, string value = "", int max = 200, string kind = null, bool multi = false)
        {
            Add(Theme.Label(label));
            var input = new TextBox
            {
                Text = value ?? "",
                Font = Theme.Body,
                MaxLength = max,
                Multiline = multi,
                Height = multi ? 90 : 32,
                BorderStyle = BorderStyle.None,
                AccessibleName = label
            };
            if (multi)
            {
                input.ScrollBars = ScrollBars.Vertical;
                input.AcceptsReturn = true;
            }

            if (kind != null)
                Constrain(input, kind);
            var frame = new Panel
            {
                Height = multi ? 110 : 42,
                BackColor = Color.White,
                Padding = new Padding(10)
            };
            frame.Paint += (s, e) =>
            {
                using (var p = new Pen(Theme.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, frame.Width - 1, frame.Height - 1);
            };
            input.Dock = DockStyle.Fill;
            frame.Controls.Add(input);
            Add(frame);
            return input;
        }

        public static void Constrain(TextBox input, string kind)
        {
            Func<char, bool> allowed = ch => kind == "name" ? char.IsLetter(ch) || char.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark || char.GetUnicodeCategory(ch) == UnicodeCategory.SpacingCombiningMark || char.GetUnicodeCategory(ch) == UnicodeCategory.EnclosingMark || " '’-".Contains(ch) : ch >= '0' && ch <= '9' || kind == "phone" && ch == '+' || kind == "date" && ch == '-';
            input.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !allowed(e.KeyChar))
                    e.Handled = true;
            };
            bool cleaning = false;
            input.TextChanged += (s, e) =>
            {
                if (cleaning)
                    return;
                var clean = new string (input.Text.Where(allowed).ToArray());
                if (clean != input.Text)
                {
                    int caret = input.SelectionStart;
                    cleaning = true;
                    input.Text = clean;
                    input.SelectionStart = Math.Min(caret, clean.Length);
                    cleaning = false;
                }
            };
        }

        public ComboBox Select(string label, IEnumerable<string> choices, string value = null)
        {
            Add(Theme.Label(label));
            var box = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Theme.Body,
                AccessibleName = label
            };
            foreach (string choice in choices)
                box.Items.Add(choice);
            box.SelectedItem = value;
            if (box.SelectedIndex < 0 && box.Items.Count > 0)
                box.SelectedIndex = 0;
            Add(box);
            return box;
        }

        public ComboBox Lookup(string label, DataTable choices, int? selected = null)
        {
            Add(Theme.Label(label));
            var options = choices.Copy();
            if (!selected.HasValue)
            {
                var placeholder = options.NewRow();
                placeholder["Id"] = 0;
                placeholder["Label"] = "Choose " + label.ToLowerInvariant() + "…";
                options.Rows.InsertAt(placeholder, 0);
            }

            var box = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Theme.Body,
                AccessibleName = label,
                DisplayMember = "Label",
                ValueMember = "Id",
                DataSource = options
            };
            if (selected.HasValue)
                box.SelectedValue = selected.Value;
            else
                box.SelectedValue = 0;
            Add(box);
            box.HandleCreated += (s, e) => box.BeginInvoke(new Action(() =>
            {
                if (!box.IsDisposed)
                    box.SelectedValue = selected ?? 0;
            }));
            return box;
        }

        public DateTimePicker Date(string label, DateTime? value, bool optional = false)
        {
            Add(Theme.Label(label));
            var box = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd MMM yyyy",
                ShowCheckBox = optional,
                Value = value ?? DateTime.Today,
                Checked = value.HasValue || !optional,
                Font = Theme.Body,
                Height = 32,
                AccessibleName = label
            };
            Add(box);
            return box;
        }

        public SecretInput Password(string label, bool requirements = false)
        {
            Add(Theme.Label(label));
            var input = new SecretInput
            {
                AccessibleName = label
            };
            Add(input);
            if (requirements)
            {
                var card = new Label
                {
                    Height = 104,
                    BackColor = Color.White,
                    ForeColor = Theme.Muted,
                    Font = Theme.Body,
                    Padding = new Padding(12),
                    Visible = false
                };
                Action update = () =>
                {
                    string value = input.Input.Text;
                    card.Text = (value.Length >= 8 ? "✓" : "•") + " At least 8 characters\n" + (value.Any(char.IsUpper) ? "✓" : "•") + " An uppercase letter\n" + (value.Any(char.IsLower) ? "✓" : "•") + " A lowercase letter\n" + (value.Any(char.IsDigit) ? "✓" : "•") + " A number";
                };
                input.Input.Enter += (s, e) =>
                {
                    update();
                    card.Visible = true;
                };
                input.Input.Leave += (s, e) => card.Visible = false;
                input.Input.TextChanged += (s, e) => update();
                Add(card);
            }

            return input;
        }

        public CheckBox Check(string label)
        {
            var c = new CheckBox
            {
                Text = label,
                Height = 42,
                Font = Theme.Body
            };
            Add(c);
            return c;
        }

        protected async Task<bool> Execute(Func<Task> work, string success = null)
        {
            if (!SaveButton.Enabled)
                return false;
            SaveButton.Enabled = false;
            Fields.Enabled = false;
            Feedback.Text = "";
            UseWaitCursor = true;
            working = true;
            cancelButton.Enabled = false;
            try
            {
                await work();
                if (success != null)
                {
                    Feedback.ForeColor = Theme.Success;
                    Feedback.Text = success;
                }

                return true;
            }
            catch (Exception ex)
            {
                ShowError(Failure.Message(ex));
                return false;
            }
            finally
            {
                if (!IsDisposed)
                {
                    SaveButton.Enabled = true;
                    Fields.Enabled = true;
                    UseWaitCursor = false;
                    cancelButton.Enabled = true;
                    working = false;
                }
            }
        }

        protected async Task<bool> ExecuteWork(Action work)
        {
            UiResult<bool> result = null;
            bool completed = await Execute(async () =>
            {
                result = await UiWork.Run(work);
                if (!result.Succeeded)
                    ShowError(Failure.Message(result.Error));
            });
            return completed && result != null && result.Succeeded;
        }

        internal async Task<UiResult<T>> Read<T>(Func<T> work)
        {
            UiResult<T> result = null;
            await Execute(async () =>
            {
                result = await UiWork.Run(work);
                if (!result.Succeeded)
                    ShowError(Failure.Message(result.Error));
            });
            return result;
        }

        public void OnSave(Func<Action> prepare, bool close = true)
        {
            if (closeOnly)
                return;
            SaveButton.Click += async (s, e) =>
            {
                foreach (var validator in validators)
                    if (!CheckInput(validator.Item1, validator.Item2))
                        return;
                Action work = null;
                if (!CheckInput(null, () => work = prepare()))
                    return;
                if (await ExecuteWork(() =>
                {
                    if (DesktopSession.User != null)
                        DesktopSession.Require();
                    work();
                }) && close)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };
        }
    }
}
