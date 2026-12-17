using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using clinic_management_web;
using clinic_management_web.Accounts;

namespace ReservoirHillsClinic
{
    public static class Editors
    {
        private static string S(DataRow row, string key)
        {
            return Db.Text(row, key);
        }

        private static int? I(DataRow row, string key)
        {
            return row == null || row[key] == DBNull.Value ? (int? )null : Convert.ToInt32(row[key]);
        }

        private static DateTime? D(DataRow row, string key)
        {
            return row == null || row[key] == DBNull.Value ? (DateTime? )null : Convert.ToDateTime(row[key]);
        }

        private static int Selected(ComboBox box, string label)
        {
            if (box.SelectedValue == null || box.SelectedValue == DBNull.Value || box.SelectedValue is DataRowView || Convert.ToInt32(box.SelectedValue) <= 0)
                throw new ClinicProblem("Choose the " + label + ".");
            return Convert.ToInt32(box.SelectedValue);
        }

        public static bool CanEdit(CurrentUser actor, Module module)
        {
            return module == Module.Staff && actor.Role == UserRole.SystemAdmin || module == Module.Administrators && actor.Role == UserRole.SystemAdmin || module == Module.Doctors && (actor.Role == UserRole.Doctor || actor.Role == UserRole.HospitalAdmin) || module == Module.Receptionists && actor.Role == UserRole.HospitalAdmin || module == Module.Patients && actor.Role == UserRole.Receptionist || module == Module.PatientFiles && actor.Role == UserRole.Receptionist || module == Module.Addresses && (actor.Role == UserRole.HospitalAdmin || actor.Role == UserRole.Receptionist) || module == Module.Tasks || module == Module.Appointments && actor.Role == UserRole.Receptionist || (module == Module.Consultations || module == Module.Prescriptions) && actor.Role == UserRole.Doctor;
        }

        public static async Task<bool> Open(IWin32Window owner, CurrentUser actor, Module module, DataRow row)
        {
            if (row != null && !CanEdit(actor, module))
            {
                Detail(owner, module, row);
                return false;
            }

            if (row != null && (bool)row["Archived"])
            {
                Detail(owner, module, row);
                return false;
            }

            var title = row == null ? "Create " + Singular(module) : "Edit " + Singular(module);
            using (var dialog = new InputDialog(title))
            {
                switch (module)
                {
                    case Module.Staff:
                    case Module.Patients:
                        Person(dialog, actor, module, row);
                        break;
                    case Module.Appointments:
                        await Appointment(dialog, actor, row);
                        break;
                    case Module.Consultations:
                        await Consultation(dialog, actor, row);
                        break;
                    case Module.Prescriptions:
                        await Prescription(dialog, actor, row);
                        break;
                    case Module.Tasks:
                        await TaskEditor(dialog, actor, row);
                        break;
                    case Module.PatientFiles:
                        dialog.Note("Patient: " + S(row, "Name") + " · " + S(row, "fileNumber"));
                        var notes = dialog.TextField("File notes", S(row, "fileNotes"), 100000, multi: true);
                        dialog.OnSave(() =>
                        {
                            string value = notes.Text;
                            return () => ClinicStore.SaveFileNotes(actor, row, value);
                        });
                        break;
                    case Module.Doctors:
                        dialog.Note(S(row, "Name") + " · Full-day clinic hours");
                        var special = dialog.TextField("Specialisation", S(row, "specialization"), 120);
                        special.ReadOnly = actor.Role == UserRole.Doctor;
                        var availability = dialog.Select("Availability", new[] { "Available", "Unavailable", "OnLeave" }, S(row, "availabilityStatus"));
                        dialog.OnSave(() =>
                        {
                            string sp = special.Text, av = (string)availability.SelectedItem;
                            ClinicStore.ValidateDoctor(sp, av);
                            return () => ClinicStore.SaveDoctor(actor, row, sp, av);
                        });
                        break;
                    case Module.Receptionists:
                        dialog.Note(S(row, "Name"));
                        var shift = dialog.TextField("Shift", S(row, "shiftName"), 40);
                        dialog.OnSave(() =>
                        {
                            string value = shift.Text;
                            ClinicStore.ValidateReceptionist(value);
                            return () => ClinicStore.SaveReceptionist(actor, row, value);
                        });
                        break;
                    case Module.Administrators:
                        dialog.Note(S(row, "Name"));
                        var type = dialog.Select("Administrator type", new[] { "SystemAdmin", "HospitalAdmin" }, S(row, "adminType"));
                        dialog.OnSave(() =>
                        {
                            string value = (string)type.SelectedItem;
                            ClinicStore.ValidateAdministrator(value);
                            return () => ClinicStore.SaveAdministrator(actor, row, value);
                        });
                        break;
                    case Module.Addresses:
                        var street = dialog.TextField("Street address", S(row, "streetAddress"), 200);
                        var suburb = dialog.TextField("Suburb (optional)", S(row, "suburb"), 100);
                        var city = dialog.TextField("City", S(row, "city"), 100);
                        var province = dialog.TextField("Province", S(row, "province"), 100);
                        var postal = dialog.TextField("Postal code (optional)", S(row, "postalCode"), 20, "digits");
                        var linked = dialog.Check("Apply this change to everyone using this address");
                        linked.Visible = row != null;
                        dialog.OnSave(() =>
                        {
                            var value = new AddressInput
                            {
                                Street = street.Text,
                                Suburb = suburb.Text,
                                City = city.Text,
                                Province = province.Text,
                                Postal = postal.Text,
                                ConfirmLinkedChange = linked.Checked
                            };
                            ClinicStore.ValidateAddress(value);
                            return () => ClinicStore.SaveAddress(actor, value, row);
                        });
                        break;
                    default:
                        throw new ClinicProblem("Choose an available editing action.");
                }

                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        private static string Singular(Module module)
        {
            switch (module)
            {
                case Module.Staff:
                    return "staff member";
                case Module.PatientFiles:
                    return "patient file";
                case Module.Addresses:
                    return "address";
                default:
                    return module.ToString().TrimEnd('s').ToLowerInvariant();
            }
        }

        private static void Person(InputDialog dialog, CurrentUser actor, Module module, DataRow row)
        {
            bool staff = module == Module.Staff;
            dialog.Note(staff ? "An email address is required for account activation." : "Enter at least a cellphone number or email address.");
            var identity = dialog.TextField("South African ID number", S(row, "idNumber"), 13, "digits");
            identity.ReadOnly = row != null;
            var useExisting = Theme.Button("Find existing person", true);
            useExisting.Visible = row == null;
            dialog.Add(useExisting);
            var first = dialog.TextField("First name", S(row, "firstName"), 100, "name");
            var last = dialog.TextField("Surname", S(row, "lastName"), 100, "name");
            var birth = dialog.TextField("Date of birth (yyyy-mm-dd)", D(row, "dateOfBirth")?.ToString("yyyy-MM-dd"), 10, "date");
            var gender = dialog.TextField("Gender", S(row, "gender"), 20);
            gender.ReadOnly = true;
            identity.TextChanged += (s, e) =>
            {
                if (SouthAfricanIdentityValidator.IsValid(identity.Text))
                {
                    birth.Text = SouthAfricanIdentityValidator.GetDateOfBirth(identity.Text)?.ToString("yyyy-MM-dd");
                    gender.Text = SouthAfricanIdentityValidator.GetGender(identity.Text);
                }
            };
            dialog.Note("Birth date and gender come from the ID. Correct the birth century if needed.");
            ComboBox race = null, role = null, status = null;
            if (!staff)
                race = dialog.Select("Race (optional)", new[] { "Prefer not to say", "Black", "Coloured", "Indian or Asian", "White", "Other" }, string.IsNullOrEmpty(S(row, "race")) ? "Prefer not to say" : S(row, "race"));
            else
            {
                role = dialog.Select("Staff role", new[] { "Doctor", "Receptionist", "HospitalAdmin", "SystemAdmin" }, S(row, "staffRole"));
                status = dialog.Select("Staff status", new[] { "Active", "Inactive", "Suspended" }, S(row, "staffStatus"));
            }

            var email = dialog.TextField(staff ? "Email address" : "Email address (optional)", S(row, "Email"), 254);
            var phone = dialog.TextField("Cellphone (optional)", S(row, "Phone"), 16, "phone");
            var phoneNotice = Theme.Label("Phone verification is currently not supported.");
            phoneNotice.ForeColor = Theme.Muted;
            dialog.Add(phoneNotice);
            var send = Theme.Button("Send code", true);
            send.Enabled = false;
            dialog.Add(send);
            phoneNotice.Visible = send.Visible = phone.Text.Length > 0;
            phone.TextChanged += (s, e) => phoneNotice.Visible = send.Visible = phone.Text.Length > 0;
            dialog.Note("Address is optional. If entered, include street, city and province.");
            var street = dialog.TextField("Street address", S(row, "streetAddress"), 200);
            var suburb = dialog.TextField("Suburb", S(row, "suburb"), 100);
            var city = dialog.TextField("City", S(row, "city"), 100);
            var province = dialog.TextField("Province", S(row, "province"), 100);
            var postal = dialog.TextField("Postal code", S(row, "postalCode"), 20, "digits");
            dialog.ValidateInput(identity, () => InputRules.Identity(identity.Text));
            dialog.ValidateInput(first, () => ClinicStore.Name(first.Text, "first name"));
            dialog.ValidateInput(last, () => ClinicStore.Name(last.Text, "surname"));
            dialog.ValidateInput(birth, () => SouthAfricanIdentityValidator.ConfirmDateOfBirth(identity.Text, birth.Text));
            dialog.ValidateInput(email, () => InputRules.Contact(email.Text, "Email", staff));
            dialog.ValidateInput(phone, () => InputRules.Contact(phone.Text, "Phone"));
            dialog.ValidateInput(street, () => AccountProfileStore.ValidateAddress(street.Text, suburb.Text, city.Text, province.Text, postal.Text));
            DataRow existing = null;
            useExisting.Click += async (s, e) =>
            {
                if (!dialog.CheckInput(identity, () => InputRules.Identity(identity.Text)))
                    return;
                useExisting.Enabled = false;
                try
                {
                    string entered = identity.Text;
                    var result = await dialog.Read(() => ClinicStore.FindPerson(actor, entered));
                    if (result == null || !result.Succeeded)
                        return;
                    var found = result.Value;
                    if (found == null)
                    {
                        dialog.ShowError("No existing person was found for this ID.", identity);
                        return;
                    }

                    if (found[staff ? "ExistingStaffId" : "ExistingPatientId"] != DBNull.Value)
                    {
                        dialog.ShowError("This profile already exists. Open or restore it in the list.", identity);
                        return;
                    }
                    if (!Confirm(dialog, "Use existing person", "Link this profile to " + S(found, "Name") + "? Their existing sign-in will be retained."))
                        return;
                    existing = found;
                    identity.ReadOnly = true;
                    first.Text = S(found, "firstName");
                    last.Text = S(found, "lastName");
                    birth.Text = D(found, "dateOfBirth")?.ToString("yyyy-MM-dd");
                    gender.Text = S(found, "gender");
                    email.Text = S(found, "Email");
                    phone.Text = S(found, "Phone");
                    street.Text = S(found, "streetAddress");
                    suburb.Text = S(found, "suburb");
                    city.Text = S(found, "city");
                    province.Text = S(found, "province");
                    postal.Text = S(found, "postalCode");
                    dialog.Note("Existing person selected: " + S(found, "Name"));
                }
                catch (Exception ex)
                {
                    dialog.ShowError(Failure.Message(ex), identity);
                }
                finally
                {
                    if (!dialog.IsDisposed)
                        useExisting.Enabled = true;
                }
            };
            dialog.OnSave(() =>
            {
                var input = new PersonInput
                {
                    Identity = identity.Text,
                    FirstName = first.Text,
                    LastName = last.Text,
                    BirthDate = birth.Text,
                    Phone = phone.Text,
                    Email = email.Text,
                    Race = race == null || (string)race.SelectedItem == "Prefer not to say" ? null : (string)race.SelectedItem,
                    StaffRole = role == null ? null : (string)role.SelectedItem,
                    StaffStatus = status == null ? null : (string)status.SelectedItem,
                    Street = street.Text,
                    Suburb = suburb.Text,
                    City = city.Text,
                    Province = province.Text,
                    Postal = postal.Text,
                    ExistingPersonId = existing == null ? (long? )null : Convert.ToInt64(existing["PersonId"]),
                    ExistingRevision = existing == null ? null : Db.Version(existing, "PersonRevision")
                };
                ClinicStore.ValidatePerson(input, staff);
                return () =>
                {
                    if (staff)
                        ClinicStore.SaveStaff(actor, input, row);
                    else
                        ClinicStore.SavePatient(actor, input, row);
                };
            });
        }

        private static DataTable WithExisting(DataTable table, int? id, string label)
        {
            if (id.HasValue && !table.Rows.Cast<DataRow>().Any(r => Convert.ToInt32(r["Id"]) == id.Value))
                table.Rows.Add(id.Value, label);
            return table;
        }

        private static async Task Appointment(InputDialog dialog, CurrentUser actor, DataRow row)
        {
            var choices = await Task.Run(() => new[] { ClinicStore.Choices(actor, "Patients"), ClinicStore.Choices(actor, "Doctors") });
            var patient = dialog.Lookup("Patient", WithExisting(choices[0], I(row, "patientID"), S(row, "Patient")), I(row, "patientID"));
            dialog.ValidateInput(patient, () => Selected(patient, "patient"));
            patient.Enabled = row == null;
            var doctor = dialog.Lookup("Doctor", WithExisting(choices[1], I(row, "doctorStaffID"), S(row, "Doctor")), I(row, "doctorStaffID"));
            dialog.ValidateInput(doctor, () => Selected(doctor, "doctor"));
            var date = dialog.Date("Appointment date", D(row, "appointmentDate") ?? SchedulingPolicy.ClinicNow.Date);
            var time = dialog.Select("Available time (60-minute visit)", new string[0]);
            var refresh = Theme.Button("Find available times", true);
            dialog.Add(refresh);
            var hint = Theme.Label("Choose a patient, doctor and date, then find available times.");
            hint.Height = 44;
            dialog.Add(hint);
            bool booked = row == null || S(row, "appointmentStatus") == "Booked";
            doctor.Enabled = date.Enabled = time.Enabled = refresh.Enabled = booked;
            if (!booked)
            {
                time.Items.Add(((TimeSpan)row["appointmentTime"]).ToString(@"hh\:mm"));
                time.SelectedIndex = 0;
                hint.Text = "Only the visit reason can be changed after check-in.";
            }

            Action invalidate = () =>
            {
                if (booked)
                {
                    time.Items.Clear();
                    hint.Text = "Find available times for the selected details.";
                }
            };
            patient.SelectedIndexChanged += (s, e) => invalidate();
            doctor.SelectedIndexChanged += (s, e) => invalidate();
            date.ValueChanged += (s, e) => invalidate();
            refresh.Click += async (s, e) =>
            {
                refresh.Enabled = false;
                try
                {
                    int p = Selected(patient, "patient"), d = Selected(doctor, "doctor");
                    DateTime day = date.Value.Date;
                    if (day < SchedulingPolicy.ClinicNow.Date || day > SchedulingPolicy.ClinicNow.Date.AddYears(1))
                    {
                        dialog.ShowError("Choose a date from today to one year ahead.", date);
                        return;
                    }
                    var result = await dialog.Read(() => ClinicStore.AvailableTimes(actor, p, d, day, I(row, "RecordId") ?? 0));
                    if (result == null || !result.Succeeded)
                        return;
                    var available = result.Value;
                    time.Items.Clear();
                    foreach (var slot in available)
                        time.Items.Add(slot.ToString(@"hh\:mm"));
                    if (row != null)
                        time.SelectedItem = ((TimeSpan)row["appointmentTime"]).ToString(@"hh\:mm");
                    hint.ForeColor = Theme.Muted;
                    hint.Text = available.Count == 0 ? "No times are available on this date." : "Choose an available start time.";
                }
                catch (Exception ex)
                {
                    dialog.ShowError(Failure.Message(ex));
                }
                finally
                {
                    if (!dialog.IsDisposed)
                        refresh.Enabled = true;
                }
            };
            var reason = dialog.TextField("Visit reason", S(row, "reason"), 500, multi: true);
            Guid request = Guid.NewGuid();
            dialog.OnSave(() =>
            {
                if (time.SelectedItem == null)
                    throw new ClinicProblem("Find and choose an available appointment time.");
                var input = new AppointmentInput
                {
                    PatientId = Selected(patient, "patient"),
                    DoctorId = Selected(doctor, "doctor"),
                    Date = date.Value.Date,
                    Time = TimeSpan.Parse((string)time.SelectedItem),
                    Reason = reason.Text,
                    RequestId = request
                };
                ClinicStore.ValidateAppointment(input);
                return () => ClinicStore.SaveAppointment(actor, input, row);
            });
        }

        private static async Task Consultation(InputDialog dialog, CurrentUser actor, DataRow row)
        {
            var table = await Task.Run(() => ClinicStore.Choices(actor, "ConsultationAppointments"));
            var appointment = dialog.Lookup("Assigned visit", WithExisting(table, I(row, "appointmentID"), S(row, "Patient") + " · " + D(row, "appointmentDate")?.ToString("dd MMM yyyy")), I(row, "appointmentID"));
            dialog.ValidateInput(appointment, () => Selected(appointment, "visit"));
            appointment.Enabled = row == null;
            dialog.Note("Saving a new consultation completes the visit.");
            var desc = dialog.TextField("Consultation description", S(row, "consultationDescription"), 1000, multi: true);
            var symptoms = dialog.TextField("Symptoms", S(row, "symptoms"), 100000, multi: true);
            var diagnosis = dialog.TextField("Diagnosis", S(row, "diagnosis"), 100000, multi: true);
            var notes = dialog.TextField("Notes (optional)", S(row, "consultationNotes"), 100000, multi: true);
            dialog.OnSave(() =>
            {
                var input = new ConsultationInput
                {
                    AppointmentId = Selected(appointment, "visit"),
                    Description = desc.Text,
                    Symptoms = symptoms.Text,
                    Diagnosis = diagnosis.Text,
                    Notes = notes.Text
                };
                ClinicStore.ValidateConsultation(input);
                return () => ClinicStore.SaveConsultation(actor, input, row);
            });
        }

        private static async Task Prescription(InputDialog dialog, CurrentUser actor, DataRow row)
        {
            var table = await Task.Run(() => ClinicStore.Choices(actor, "Consultations"));
            var parent = dialog.Lookup("Completed consultation", WithExisting(table, I(row, "consultationID"), S(row, "Patient")), I(row, "consultationID"));
            dialog.ValidateInput(parent, () => Selected(parent, "consultation"));
            parent.Enabled = row == null;
            var medication = dialog.TextField("Medication", S(row, "medicationName"), 200);
            var dose = dialog.TextField("Dosage", S(row, "dosage"), 120);
            var instructions = dialog.TextField("Instructions", S(row, "instructions"), 100000, multi: true);
            var start = dialog.Date("Start date", D(row, "startDate"));
            var end = dialog.Date("End date (optional)", D(row, "endDate"), true);
            dialog.OnSave(() =>
            {
                var input = new PrescriptionInput
                {
                    ConsultationId = Selected(parent, "consultation"),
                    Medication = medication.Text,
                    Dosage = dose.Text,
                    Instructions = instructions.Text,
                    Start = start.Value.Date,
                    End = end.Checked ? end.Value.Date : (DateTime? )null
                };
                ClinicStore.ValidatePrescription(input);
                return () => ClinicStore.SavePrescription(actor, input, row);
            });
        }

        private static async Task TaskEditor(InputDialog dialog, CurrentUser actor, DataRow row)
        {
            bool manager = actor.Role == UserRole.HospitalAdmin;
            var choices = manager ? await Task.Run(() => ClinicStore.Choices(actor, "Staff")) : new DataTable();
            if (!manager)
            {
                choices.Columns.Add("Id", typeof(int));
                choices.Columns.Add("Label", typeof(string));
            }

            var assigned = dialog.Lookup("Assign to", WithExisting(choices, I(row, "assignedToStaffID"), S(row, "AssignedTo")), I(row, "assignedToStaffID"));
            dialog.ValidateInput(assigned, () => Selected(assigned, "staff member"));
            var title = dialog.TextField("Task title", S(row, "taskTitle"), 200);
            var description = dialog.TextField("Description", S(row, "taskDescription"), 100000, multi: true);
            var due = dialog.Date("Due date (optional)", D(row, "dueDate"), true);
            string before = row == null ? "Pending" : S(row, "taskStatus");
            var states = before == "Pending" ? (manager && row != null ? new[]
            {
                "Pending",
                "InProgress",
                "Cancelled"
            }

            : row == null ? new[]
            {
                "Pending"
            }

            : new[]
            {
                "Pending",
                "InProgress"
            }

            ) : before == "InProgress" ? (manager ? new[]
            {
                "InProgress",
                "Completed",
                "Cancelled"
            }

            : new[]
            {
                "InProgress",
                "Completed"
            }

            ) : new[]
            {
                before
            };
            var status = dialog.Select("Task status", states, before);
            bool details = manager && before != "Completed" && before != "Cancelled";
            assigned.Enabled = due.Enabled = details;
            title.ReadOnly = description.ReadOnly = !details;
            dialog.OnSave(() =>
            {
                var input = new TaskInput
                {
                    Assignee = Selected(assigned, "staff member"),
                    Title = title.Text,
                    Description = description.Text,
                    Status = (string)status.SelectedItem,
                    Due = due.Checked ? due.Value.Date : (DateTime? )null
                };
                ClinicStore.ValidateTask(input);
                bool dueChanged = row == null || !Equals(input.Due.HasValue ? (object)input.Due.Value.Date : DBNull.Value, row["dueDate"]);
                if (dueChanged && input.Due.HasValue && input.Due.Value.Date < SchedulingPolicy.ClinicNow.Date
                    && (input.Status == "Pending" || input.Status == "InProgress"))
                    throw new ClinicProblem("Choose today or a future task due date.");
                return () => ClinicStore.SaveTask(actor, input, row);
            });
        }

        public static bool Confirm(IWin32Window owner, string title, string message)
        {
            using (var dialog = new InputDialog(title, "Confirm"))
            {
                dialog.Size = new Size(650, 430);
                dialog.Note(message);
                var confirm = dialog.Check("I confirm this action");
                dialog.OnSave(() =>
                {
                    if (!confirm.Checked)
                        throw new ClinicProblem("Confirm this action to continue.");
                    return () =>
                    {
                    };
                });
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        public static bool TextAction(IWin32Window owner, string title, string label, Action<string> save, Action<string> validate = null, int maxLength = 1000)
        {
            using (var dialog = new InputDialog(title))
            {
                var input = dialog.TextField(label, "", maxLength, multi: true);
                if (validate != null)
                    dialog.ValidateInput(input, () => validate(input.Text));
                dialog.OnSave(() =>
                {
                    string value = input.Text;
                    return () => save(value);
                });
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        public static void Detail(IWin32Window owner, Module module, DataRow row)
        {
            using (var dialog = new InputDialog("Record details", "Close"))
            {
                var columns = module == Module.Consultations ? new[]
                {
                    "Patient",
                    "consultationDate",
                    "consultationDescription",
                    "symptoms",
                    "diagnosis",
                    "consultationNotes",
                    "consultationStatus"
                }

                : module == Module.Prescriptions ? new[]
                {
                    "Patient",
                    "medicationName",
                    "dosage",
                    "instructions",
                    "startDate",
                    "endDate"
                }

                : module == Module.PatientFiles ? new[]
                {
                    "Name",
                    "fileNumber",
                    "fileNotes",
                    "CreatedBy"
                }

                : module == Module.Requests ? new[]
                {
                    "Patient",
                    "requestReason",
                    "requestStatus",
                    "RequestedBy",
                    "ReviewedBy",
                    "adminDecisionNote"
                }

                : row.Table.Columns.Cast<DataColumn>().Select(c => c.ColumnName).Where(c => c != "Archived" && !c.EndsWith("ID", StringComparison.OrdinalIgnoreCase) && !c.Contains("Revision") && !c.Contains("Verified") && !c.Contains("RequestId") && c != "PersonId" && c != "RecordId" && c != "idNumber").ToArray();
                foreach (string column in columns)
                {
                    string value = row[column] is DateTime ? ((DateTime)row[column]).ToString("dd MMM yyyy") : S(row, column);
                    var field = dialog.TextField(Theme.Friendly(column), value, 100000, multi: value.Length > 80);
                    field.ReadOnly = true;
                }

                dialog.OnSave(() => () =>
                {
                });
                dialog.ShowDialog(owner);
            }
        }

        public static void History(IWin32Window owner, HistoryResult result)
        {
            using (var form = new Form
            {
                Text = "Patient history · " + S(result.Patient, "Name"),
                Size = new Size(1100, 720),
                MinimumSize = new Size(800, 520),
                StartPosition = FormStartPosition.CenterParent,
                Font = Theme.Body,
                BackColor = Theme.Canvas
            }

            )
            {
                var tabs = new TabControl
                {
                    Dock = DockStyle.Fill
                };
                foreach (var item in new[]
                {
                    Tuple.Create("Appointments", result.Appointments),
                    Tuple.Create("Consultations", result.Consultations),
                    Tuple.Create("Prescriptions", result.Prescriptions)
                }

                )
                {
                    if (item.Item2.Columns.Count == 0)
                        continue;
                    var tab = new TabPage(item.Item1);
                    var grid = Theme.Grid();
                    Theme.Bind(grid, item.Item2);
                    tab.Controls.Add(grid);
                    tabs.TabPages.Add(tab);
                    grid.CellDoubleClick += (s, e) =>
                    {
                        if (e.RowIndex < 0)
                            return;
                        using (var detail = new InputDialog("History details", "Close"))
                        {
                            foreach (DataColumn column in item.Item2.Columns)
                            {
                                var box = detail.TextField(column.ColumnName, Convert.ToString(item.Item2.Rows[e.RowIndex][column]), 100000, multi: true);
                                box.ReadOnly = true;
                            }

                            detail.OnSave(() => () =>
                            {
                            });
                            detail.ShowDialog(form);
                        }
                    };
                }

                var header = Theme.Label(S(result.Patient, "patientNumber") + " · " + S(result.Patient, "Name"));
                header.Dock = DockStyle.Top;
                header.Height = 52;
                var summary = Theme.Label(result.Summary);
                summary.Dock = DockStyle.Top;
                summary.Height = 54;
                var close = Theme.Button("Close", true);
                var footer = new Panel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(16), BackColor = Color.White };
                close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                footer.Controls.Add(close);
                footer.SizeChanged += (s, e) => close.Location = new Point(footer.ClientSize.Width - close.Width - 16, 14);
                close.Click += (s, e) => form.Close();
                form.CancelButton = close;
                form.Controls.Add(tabs);
                form.Controls.Add(summary);
                form.Controls.Add(header);
                form.Controls.Add(footer);
                form.ShowDialog(owner);
            }
        }
    }
}
