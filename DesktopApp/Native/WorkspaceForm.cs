using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public sealed class WorkspaceForm : Form
    {
        private readonly CurrentUser actor;
        private readonly FlowLayoutPanel navigation;
        private readonly Panel content;
        private readonly Label feedback;
        private readonly Timer session = new Timer
        {
            Interval = 30000
        }, maintenance = new Timer
        {
            Interval = 60000
        };
        private readonly Stack<Tuple<Module?, string>> trail = new Stack<Tuple<Module?, string>>();
        private Module? selected;
        private string currentFilter = "All";
        private bool busy, polling, sending;
        private DataGridView grid;
        private TextBox search;
        private ComboBox filter;
        private CheckBox archived;
        private Label pagination;
        private Button previous, next;
        private int page, total;
        public WorkspaceForm(CurrentUser user)
        {
            actor = user;
            DesktopSession.Start(user);
            Text = "Reservoir Hills Clinic";
            Size = new Size(1320, 840);
            MinimumSize = new Size(1100, 720);
            StartPosition = FormStartPosition.CenterScreen;
            Font = Theme.Body;
            BackColor = Theme.Canvas;
            AutoScaleMode = AutoScaleMode.Dpi;
            var top = new Panel
            {
                Dock = DockStyle.Top,
                Height = 86,
                Padding = new Padding(20, 8, 20, 8),
                BackColor = Color.White
            };
            var logo = new LogoControl
            {
                Dock = DockStyle.Left,
                Width = 100
            };
            logo.Click += async (s, e) => await Navigate(null);
            var title = Theme.Label("Reservoir Hills Clinic");
            title.Dock = DockStyle.Left;
            title.Width = 270;
            title.Font = new Font(Theme.Body.FontFamily, 15, FontStyle.Bold);
            var account = Theme.Button("My account", true);
            account.Margin = new Padding(8, 0, 0, 0);
            var logout = Theme.Button("Sign out", true);
            logout.Margin = new Padding(8, 0, 0, 0);
            logout.Width = 110;
            logout.Click += (s, e) => Close();
            top.Controls.Add(title);
            top.Controls.Add(logo);
            var headerActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, Width = 390, FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false, Padding = new Padding(0, 13, 0, 0)
            };
            var help = Theme.Button("Help", true);
            help.Margin = new Padding(8, 0, 0, 0);
            help.Width = 82;
            help.Click += (s, e) =>
            {
                using (var dialog = new InputDialog("Workspace help", "Close"))
                {
                    dialog.Note("Use Home or Back to return to a previous view.");
                    var instructions = dialog.TextField("Working with records", "Choose a page from the menu. Search and status filters narrow the list. Click Open on a row for its available actions. Create and Edit open a separate form. Save validates the entries; Cancel closes the form.\r\n\r\nDashboard numbers open the matching records. Lists show 50 records at a time. Archived records are available only to the administrator responsible for them.", 2000, multi: true);
                    instructions.ReadOnly = true;
                    instructions.Parent.Height = 235;
                    dialog.Note("Use My account to change your personal details, password or email address.");
                    dialog.OnSave(() => () =>
                    {
                    });
                    dialog.ShowDialog(this);
                }
            };
            headerActions.Controls.Add(help);
            headerActions.Controls.Add(account);
            headerActions.Controls.Add(logout);
            top.Controls.Add(headerActions);
            navigation = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 220,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(16),
                BackColor = Color.White
            };
            var role = Theme.Label(DesktopSession.RoleTitle(actor.Role));
            role.Height = 60;
            role.Width = 180;
            role.ForeColor = Theme.Muted;
            navigation.Controls.Add(role);
            AddNavigation("Home", null);
            foreach (Module module in Enum.GetValues(typeof(Module)))
            {
                if (!Modules.CanRead(actor, module) || module == Module.History)
                    continue;
                AddNavigation(module == Module.Reports ? "Reports" : Modules.Get(module, actor).Title, module);
            }

            content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24)
            };
            feedback = Theme.Label("");
            feedback.Dock = DockStyle.Bottom;
            feedback.Height = 38;
            feedback.Padding = new Padding(20, 0, 0, 0);
            feedback.ForeColor = Theme.Danger;
            feedback.AutoEllipsis = true;
            Controls.Add(content);
            Controls.Add(navigation);
            Controls.Add(feedback);
            Controls.Add(top);
            account.Click += async (s, e) => await Run(async () =>
            {
                if (await AccountScreens.Show(this, actor))
                    Close();
            });
            Shown += async (s, e) =>
            {
                await Navigate(null, remember: false);
                session.Start();
                maintenance.Start();
                await Deliver();
            };
            session.Tick += async (s, e) =>
            {
                if (polling)
                    return;
                polling = true;
                try
                {
                    bool valid = !DesktopSession.Expired && await Task.Run(() => AccountStore.IsEligible(actor));
                    if (!valid)
                        Expire();
                }
                catch (Exception ex)
                {
                    content.Controls.Clear();
                    feedback.Text = Failure.Message(ex);
                }
                finally
                {
                    polling = false;
                }
            };
            maintenance.Tick += async (s, e) => await Deliver();
            FormClosed += (s, e) =>
            {
                session.Stop();
                maintenance.Stop();
                DesktopSession.Clear();
            };
        }

        private void AddNavigation(string title, Module? module)
        {
            var button = Theme.Button(title, true);
            button.Width = 184;
            button.Height = 38;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.FlatAppearance.BorderSize = 0;
            button.Click += async (s, e) => await Navigate(module);
            navigation.Controls.Add(button);
        }

        private async Task Deliver()
        {
            if (sending || IsDisposed || DesktopSession.User == null)
                return;
            sending = true;
            try
            {
                await Task.Run(() =>
                {
                    Db.Demand(actor, UserRole.SystemAdmin, UserRole.HospitalAdmin, UserRole.Receptionist, UserRole.Doctor);
                    if (AccountStore.IsEligible(actor))
                        ClinicStore.MaintainNotifications();
                });
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Desktop.NotificationWorker");
            }
            finally
            {
                sending = false;
            }
        }

        private void Expire()
        {
            foreach (Form form in OwnedForms)
                form.Close();
            content.Controls.Clear();
            DesktopSession.Clear();
            Close();
        }

        private async Task Run(Func<Task> work)
        {
            if (busy)
                return;
            busy = true;
            feedback.Text = "";
            navigation.Enabled = content.Enabled = false;
            UseWaitCursor = true;
            try
            {
                await Task.Run(() => DesktopSession.Require());
                await work();
            }
            catch (UnauthorizedAccessException)
            {
                Expire();
            }
            catch (Exception ex)
            {
                if (grid != null && !grid.IsDisposed)
                    grid.DataSource = null;
                feedback.ForeColor = Theme.Danger;
                feedback.Text = Failure.Message(ex);
            }
            finally
            {
                if (!IsDisposed)
                {
                    busy = false;
                    navigation.Enabled = content.Enabled = true;
                    UseWaitCursor = false;
                }
            }
        }

        private async Task Navigate(Module? module, string chosenFilter = "All", bool remember = true)
        {
            await Run(async () =>
            {
                if (remember)
                    trail.Push(Tuple.Create(selected, currentFilter));
                selected = module;
                currentFilter = chosenFilter;
                page = 0;
                while (content.Controls.Count > 0)
                    content.Controls[0].Dispose();
                grid = null;
                if (!module.HasValue)
                    await Home();
                else if (module.Value == Module.Reports)
                    Reports();
                else
                    await Records(module.Value, chosenFilter);
            });
        }

        private FlowLayoutPanel Header(string title)
        {
            var header = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 70,
                WrapContents = false
            };
            var back = Theme.Button("Back", true);
            back.Width = 85;
            back.Margin = new Padding(0, 8, 16, 0);
            back.Click += async (s, e) =>
            {
                var target = trail.Count > 0 ? trail.Pop() : Tuple.Create((Module? )null, "All");
                await Navigate(target.Item1, target.Item2, false);
            };
            var label = Theme.Label(title, true);
            label.Width = 700;
            header.Controls.Add(back);
            header.Controls.Add(label);
            return header;
        }

        private async Task Home()
        {
            var cards = await Task.Run(() => ClinicStore.Dashboard(actor));
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 20, 0, 0),
                WrapContents = true
            };
            foreach (var card in cards)
            {
                var b = Theme.Button(card.Count + "\n" + card.Title, true);
                b.Size = new Size(240, 125);
                b.Margin = new Padding(0, 0, 16, 16);
                b.Click += async (s, e) => await Navigate(card.Module, card.Filter);
                panel.Controls.Add(b);
            }

            content.Controls.Add(panel);
            content.Controls.Add(Header("Welcome, " + actor.DisplayName));
        }

        private async Task Records(Module module, string initialFilter)
        {
            var spec = Modules.Get(module, actor);
            grid = Theme.Grid();
            var tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 62,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 0, 0, 12)
            };
            search = new TextBox
            {
                Width = 240,
                Font = Theme.Body,
                MaxLength = 100,
                AccessibleName = "Search " + spec.Title,
                Margin = new Padding(0, 8, 10, 0)
            };
            filter = new ComboBox
            {
                Width = 155,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Theme.Body,
                Margin = new Padding(0, 8, 10, 0)
            };
            filter.Items.AddRange(spec.Filters);
            filter.SelectedItem = initialFilter;
            archived = new CheckBox
            {
                Text = "Archived",
                Width = 100,
                Height = 40,
                Visible = (actor.Role == UserRole.HospitalAdmin || actor.Role == UserRole.SystemAdmin) && new[]
                {
                    Module.Staff,
                    Module.Patients,
                    Module.Addresses,
                    Module.Requests,
                    Module.Tasks
                }.Contains(module)
            };
            var find = Theme.Button("Search", true);
            find.Width = 95;
            find.Click += async (s, e) => await Run(async () =>
            {
                page = 0;
                await LoadRows(module);
            });
            var create = Theme.Button("Create");
            create.Width = 95;
            create.Visible = spec.CanCreate(actor);
            create.Click += async (s, e) => await Run(async () =>
            {
                if (await Editors.Open(this, actor, module, null))
                    await LoadRows(module);
            });
            var refresh = Theme.Button("Refresh", true);
            refresh.Width = 95;
            refresh.Click += async (s, e) => await Run(() => LoadRows(module));
            tools.Controls.Add(search);
            tools.Controls.Add(filter);
            tools.Controls.Add(find);
            tools.Controls.Add(create);
            tools.Controls.Add(refresh);
            tools.Controls.Add(archived);
            search.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await Run(async () =>
                    {
                        page = 0;
                        await LoadRows(module);
                    });
                }
            };
            filter.SelectedIndexChanged += async (s, e) => await Run(async () =>
            {
                page = 0;
                await LoadRows(module);
            });
            archived.CheckedChanged += async (s, e) => await Run(async () =>
            {
                page = 0;
                await LoadRows(module);
            });
            var foot = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48
            };
            previous = Theme.Button("Previous", true);
            next = Theme.Button("Next", true);
            previous.Width = next.Width = 100;
            pagination = Theme.Label("");
            pagination.Width = 380;
            previous.Click += async (s, e) => await Run(async () =>
            {
                if (page > 0)
                    page--;
                await LoadRows(module);
            });
            next.Click += async (s, e) => await Run(async () =>
            {
                if ((page + 1) * 50 < total)
                    page++;
                await LoadRows(module);
            });
            foot.Controls.Add(previous);
            foot.Controls.Add(next);
            foot.Controls.Add(pagination);
            grid.CellClick += async (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && grid.Columns[e.ColumnIndex].Name == "Actions")
                    await Actions(module, e.RowIndex);
            };
            grid.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex < 0)
                    return;
                await Run(async () =>
                {
                    var row = await CurrentRow(module, e.RowIndex);
                    if (await Editors.Open(this, actor, module, row))
                        await LoadRows(module);
                });
            };
            content.Controls.Add(grid);
            content.Controls.Add(foot);
            content.Controls.Add(tools);
            content.Controls.Add(Header(spec.Title));
            await LoadRows(module);
        }

        private async Task LoadRows(Module module)
        {
            string query = search.Text, chosen = (string)filter.SelectedItem ?? "All";
            bool showArchive = archived.Checked;
            grid.DataSource = null;
            var result = await Task.Run(() => ClinicStore.List(actor, module, query, chosen, showArchive, page));
            if (IsDisposed)
                return;
            total = result.Total;
            currentFilter = chosen;
            if (page > 0 && result.Rows.Rows.Count == 0)
            {
                page--;
                await LoadRows(module);
                return;
            }

            Theme.Bind(grid, result.Rows, Modules.Get(module, actor).Columns);
            grid.Columns.Add(new DataGridViewButtonColumn { Name = "Actions", HeaderText = "", Text = "Open…", UseColumnTextForButtonValue = true, Width = 85, MinimumWidth = 85, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, FlatStyle = FlatStyle.Flat });
            previous.Enabled = page > 0;
            next.Enabled = (page + 1) * 50 < total;
            pagination.Text = total == 0 ? "No records match this view." : (page * 50 + 1) + "–" + Math.Min((page + 1) * 50, total) + " of " + total + " records";
        }

        private Task<DataRow> CurrentRow(Module module, int index)
        {
            var row = ((DataRowView)grid.Rows[index].DataBoundItem).Row;
            int id = Db.Id(row, "RecordId");
            return Task.Run(() => ClinicStore.Get(actor, module, id));
        }

        private async Task Actions(Module module, int index)
        {
            if (busy)
                return;
            DataRow row = null;
            await Run(async () => row = await CurrentRow(module, index));
            if (row == null || IsDisposed)
                return;
            var menu = new ContextMenuStrip();
            bool old = (bool)row["Archived"];
            Action<string, Func<Task>> add = (label, action) => menu.Items.Add(label, null, async (s, e) => await Run(async () =>
            {
                await action();
                if (!IsDisposed)
                    await LoadRows(module);
            }));
            add("View details", () =>
            {
                Editors.Detail(this, module, row);
                return Task.CompletedTask;
            });
            if (!old && Editors.CanEdit(actor, module) && module != Module.Requests && module != Module.History)
                add("Edit", async () =>
                {
                    await Editors.Open(this, actor, module, row);
                });
            if (!old && (module == Module.Patients || module == Module.History) && (actor.Role == UserRole.Doctor || actor.Role == UserRole.Receptionist))
                add("Patient history", async () => Editors.History(this, await Task.Run(() => ClinicStore.History(actor, Db.Id(row, "RecordId")))));
            if (!old && module == Module.Patients && actor.Role == UserRole.Receptionist)
            {
                add("Open patient file", () =>
                {
                    Editors.TextAction(this, "Open patient file", "Initial file notes (optional)", value => ClinicStore.OpenPatientFile(actor, row, value));
                    return Task.CompletedTask;
                });
                if (Db.Text(row, "patientStatus") != "PendingDeletion")
                    add("Request patient archive", () =>
                    {
                        Editors.TextAction(this, "Request patient archive", "Reason", value => ClinicStore.RequestPatientArchive(actor, row, value), ClinicStore.ValidateArchiveReason);
                        return Task.CompletedTask;
                    });
            }

            if (!old && module == Module.Requests && actor.Role == UserRole.HospitalAdmin && Db.Text(row, "requestStatus") == "Pending")
            {
                add("Approve archive", () =>
                {
                    Editors.TextAction(this, "Approve patient archive", "Decision note (optional)", value => ClinicStore.ReviewPatientRequest(actor, row, true, value), value => ClinicStore.ValidateDecisionNote(true, value), 900);
                    return Task.CompletedTask;
                });
                add("Reject archive", () =>
                {
                    Editors.TextAction(this, "Reject patient archive", "Reason for rejection", value => ClinicStore.ReviewPatientRequest(actor, row, false, value), value => ClinicStore.ValidateDecisionNote(false, value), 900);
                    return Task.CompletedTask;
                });
            }

            if (!old && module == Module.Appointments)
            {
                string status = Db.Text(row, "appointmentStatus");
                if (status == "Booked" && (actor.Role == UserRole.Doctor || actor.Role == UserRole.Receptionist))
                    add("Check patient in", () => Task.Run(() => ClinicStore.ChangeAppointmentState(actor, row, "CheckedIn")));
                if (status == "CheckedIn" && actor.Role == UserRole.Doctor)
                    add("Start consultation", () => Task.Run(() => ClinicStore.ChangeAppointmentState(actor, row, "InProgress")));
                if (status == "InProgress" && actor.Role == UserRole.Doctor)
                    add("Record consultation", async () =>
                    {
                        await Editors.Open(this, actor, Module.Consultations, null);
                    });
                if ((status == "Booked" || status == "CheckedIn") && actor.Role == UserRole.Receptionist)
                    add("Cancel appointment", async () =>
                    {
                        if (Editors.Confirm(this, "Cancel appointment", "Cancel the visit for " + Db.Text(row, "Patient") + "?"))
                            await Task.Run(() => ClinicStore.ChangeAppointmentState(actor, row, "Cancelled"));
                    });
            }

            if (module == Module.Staff && actor.Role == UserRole.SystemAdmin)
            {
                if (row["AccountId"] != DBNull.Value)
                {
                    bool disabled = Db.Text(row, "AccountStatus") == "Disabled";
                    add(disabled ? "Enable sign-in" : "Disable sign-in", async () =>
                    {
                        if (Editors.Confirm(this, "Account access", "Change sign-in access for " + Db.Text(row, "Name") + " on both applications?"))
                            await Task.Run(() => ClinicStore.SetAccountAccess(actor, row, disabled));
                    });
                    add("Unlock sign-in", async () =>
                    {
                        if (Editors.Confirm(this, "Unlock sign-in", "Clear the current password lockout for this account?"))
                            await Task.Run(() => ClinicStore.UnlockAccount(actor, row));
                    });
                }
            }

            bool archiveRight = module == Module.Staff && actor.Role == UserRole.SystemAdmin || actor.Role == UserRole.HospitalAdmin && new[]
            {
                Module.Addresses,
                Module.Patients,
                Module.Tasks,
                Module.Requests
            }.Contains(module);
            if (archiveRight && (old || module != Module.Patients))
                add(old ? "Restore record" : "Archive record", async () =>
                {
                    if (Editors.Confirm(this, old ? "Restore record" : "Archive record", old ? "Restore this record? Cancelled appointments remain cancelled." : "Archive this record?"))
                        await Task.Run(() => ClinicStore.Archive(actor, module, row, old));
                });
            menu.Closed += (s, e) => menu.Dispose();
            menu.Show(Cursor.Position);
        }

        private void Reports()
        {
            var tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 90,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 0, 0, 12)
            };
            var report = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 340,
                Font = Theme.Body
            };
            report.Items.AddRange(ClinicStore.ReportNames);
            report.SelectedIndex = 0;
            var start = new DateTimePicker
            {
                Width = 145,
                Format = DateTimePickerFormat.Short,
                Value = SchedulingPolicy.ClinicNow.Date.AddMonths(-1)
            };
            var end = new DateTimePicker
            {
                Width = 145,
                Format = DateTimePickerFormat.Short,
                Value = SchedulingPolicy.ClinicNow.Date
            };
            var view = Theme.Button("View report");
            view.Width = 130;
            tools.Controls.Add(report);
            tools.Controls.Add(start);
            tools.Controls.Add(end);
            tools.Controls.Add(view);
            var note = Theme.Label("Date range applies to appointment-based reports. Other reports show all recorded activity.");
            note.Width = 850;
            note.Height = 32;
            note.AutoEllipsis = true;
            tools.SizeChanged += (s, e) => note.Width = Math.Max(240, tools.ClientSize.Width - 12);
            tools.Controls.Add(note);
            grid = Theme.Grid();
            view.Click += async (s, e) => await Run(async () =>
            {
                string name = (string)report.SelectedItem;
                DateTime from = start.Value.Date, to = end.Value.Date;
                if (from > to)
                {
                    feedback.ForeColor = Theme.Danger;
                    feedback.Text = "The start date must be before the end date.";
                    start.Focus();
                    return;
                }
                grid.DataSource = null;
                var table = await Task.Run(() => ClinicStore.Report(actor, name, from, to));
                Theme.Bind(grid, table);
            });
            content.Controls.Add(grid);
            content.Controls.Add(tools);
            content.Controls.Add(Header("Reports"));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                session.Dispose();
                maintenance.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
