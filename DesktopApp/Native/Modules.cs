using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using clinic_management_web;

namespace ReservoirHillsClinic
{
    public enum Module
    {
        Staff,
        Administrators,
        Doctors,
        Receptionists,
        Addresses,
        Patients,
        PatientFiles,
        Appointments,
        Consultations,
        Prescriptions,
        Requests,
        Tasks,
        History,
        Reports
    }

    public sealed class ModuleInfo
    {
        public Module Module;
        public string Title, Query, Key;
        public string[] Columns;
        public string[] Filters = new[]
        {
            "All"
        };
        public string Order = "RecordId DESC";
        public bool CanCreate(CurrentUser user)
        {
            return Module == Module.Staff && user.Role == UserRole.SystemAdmin || user.Role == UserRole.Receptionist && (Module == Module.Patients || Module == Module.Appointments || Module == Module.Addresses) || user.Role == UserRole.HospitalAdmin && (Module == Module.Tasks || Module == Module.Addresses) || user.Role == UserRole.Doctor && (Module == Module.Consultations || Module == Module.Prescriptions);
        }
    }

    public static class Modules
    {
        public static readonly string AssignedPatient = @"EXISTS(SELECT 1 FROM dbo.Appointment scope WHERE scope.patientID=pt.patientID
AND scope.doctorStaffID=@Actor AND scope.isDeleted=0 AND scope.appointmentStatus IN('Booked','CheckedIn','InProgress','Completed'))";
        public static readonly string PersonColumns = @"pn.PersonId,pn.firstName,pn.lastName,pn.firstName+' '+pn.lastName AS Name,
pn.gender,pn.dateOfBirth,pn.idNumber,pn.addressID,pn.RowVersion AS PersonRevision,
em.NormalizedValue AS Email,ph.NormalizedValue AS Phone,em.VerifiedAtUtc AS EmailVerified,
ad.streetAddress,ad.suburb,ad.city,ad.province,ad.postalCode";
        public static readonly string PersonJoins = @" LEFT JOIN dbo.PersonContact em ON em.PersonId=pn.PersonId AND em.IdentifierType='Email'
LEFT JOIN dbo.PersonContact ph ON ph.PersonId=pn.PersonId AND ph.IdentifierType='Phone'
LEFT JOIN dbo.Address ad ON ad.addressID=pn.addressID AND ad.isDeleted=0 ";
        public static bool CanRead(CurrentUser actor, Module module)
        {
            if (actor == null || actor.Role == UserRole.Patient)
                return false;
            switch (actor.Role)
            {
                case UserRole.SystemAdmin:
                    return module == Module.Staff || module == Module.Administrators;
                case UserRole.HospitalAdmin:
                    return new[]
                    {
                        Module.Staff,
                        Module.Doctors,
                        Module.Receptionists,
                        Module.Addresses,
                        Module.Patients,
                        Module.Tasks,
                        Module.Requests,
                        Module.Appointments,
                        Module.Reports
                    }.Contains(module);
                case UserRole.Receptionist:
                    return new[]
                    {
                        Module.Patients,
                        Module.PatientFiles,
                        Module.Appointments,
                        Module.Addresses,
                        Module.Doctors,
                        Module.Requests,
                        Module.Tasks,
                        Module.History
                    }.Contains(module);
                case UserRole.Doctor:
                    return new[]
                    {
                        Module.Appointments,
                        Module.Consultations,
                        Module.Prescriptions,
                        Module.Patients,
                        Module.PatientFiles,
                        Module.History,
                        Module.Doctors,
                        Module.Tasks
                    }.Contains(module);
                default:
                    return false;
            }
        }

        public static ModuleInfo Get(Module module, CurrentUser actor)
        {
            if (!CanRead(actor, module))
                throw new UnauthorizedAccessException();
            var info = new ModuleInfo
            {
                Module = module
            };
            switch (module)
            {
                case Module.Staff:
                case Module.Administrators:
                case Module.Doctors:
                case Module.Receptionists:
                    info.Key = "staffID";
                    info.Title = module == Module.Staff ? "Staff" : module == Module.Administrators ? "Administrators" : module == Module.Doctors ? (actor.Role == UserRole.Doctor ? "My availability" : "Doctors") : "Receptionists";
                    string subtype = module == Module.Doctors ? "JOIN dbo.Doctor subtype ON subtype.staffID=s.staffID" : module == Module.Receptionists ? "JOIN dbo.Receptionist subtype ON subtype.staffID=s.staffID" : module == Module.Administrators ? "JOIN dbo.Administrator subtype ON subtype.staffID=s.staffID" : "";
                    string extra = module == Module.Doctors ? ",subtype.specialization,subtype.availabilityStatus,subtype.shiftName" : module == Module.Receptionists ? ",subtype.shiftName" : module == Module.Administrators ? ",subtype.adminType" : "";
                    info.Query = @"SELECT s.staffID AS RecordId,s.staffID,s.staffNumber,s.staffRole,s.staffStatus,s.isDeleted AS Archived,
ac.AccountId,COALESCE(ac.AccountStatus,'Not enrolled') AS AccountStatus," + PersonColumns + extra + @"
FROM dbo.Staff s JOIN dbo.Person pn ON pn.PersonId=s.PersonId " + subtype + PersonJoins + @"
LEFT JOIN dbo.Account ac ON ac.PersonId=pn.PersonId WHERE pn.isDeleted=0" + (module == Module.Doctors ? " AND subtype.isDeleted=0 AND s.staffRole='Doctor'" : module == Module.Receptionists ? " AND subtype.isDeleted=0 AND s.staffRole='Receptionist'" : module == Module.Administrators ? " AND subtype.isDeleted=0 AND s.staffRole IN('SystemAdmin','HospitalAdmin')" : "") + (module == Module.Doctors && actor.Role == UserRole.Doctor ? " AND s.staffID=@Actor" : "");
                    info.Columns = module == Module.Doctors ? new[]
                    {
                        "staffNumber",
                        "Name",
                        "specialization",
                        "availabilityStatus",
                        "shiftName"
                    }

                    : module == Module.Receptionists ? new[]
                    {
                        "staffNumber",
                        "Name",
                        "Email",
                        "Phone",
                        "shiftName"
                    }

                    : module == Module.Administrators ? new[]
                    {
                        "staffNumber",
                        "Name",
                        "adminType",
                        "staffStatus"
                    }

                    : new[]
                    {
                        "staffNumber",
                        "Name",
                        "staffRole",
                        "staffStatus",
                        "AccountStatus",
                        "Email",
                        "Phone"
                    };
                    info.Filters = module == Module.Doctors ? new[]
                    {
                        "All",
                        "Available",
                        "Unavailable",
                        "OnLeave"
                    }

                    : new[]
                    {
                        "All",
                        "Active",
                        "Inactive",
                        "Suspended",
                        "Pending activation",
                        "Disabled sign-in"
                    };
                    break;
                case Module.Patients:
                case Module.History:
                    info.Title = module == Module.History ? "Patient history" : "Patients";
                    info.Key = "patientID";
                    info.Query = @"SELECT pt.patientID AS RecordId,pt.patientID,pt.patientNumber,pt.race,pt.patientStatus,
pt.isDeleted AS Archived,pt.createdByStaffID,ac.AccountId,COALESCE(ac.AccountStatus,'No online access') AS AccountStatus," + PersonColumns + @"
FROM dbo.Patient pt JOIN dbo.Person pn ON pn.PersonId=pt.PersonId " + PersonJoins + @"
LEFT JOIN dbo.Account ac ON ac.PersonId=pn.PersonId WHERE pn.isDeleted=0" + (actor.Role == UserRole.Doctor ? " AND " + AssignedPatient : "");
                    info.Columns = new[]
                    {
                        "patientNumber",
                        "Name",
                        "dateOfBirth",
                        "gender",
                        "race",
                        "Phone",
                        "Email",
                        "patientStatus"
                    };
                    info.Filters = new[]
                    {
                        "All",
                        "Active",
                        "Inactive",
                        "PendingDeletion"
                    };
                    break;
                case Module.PatientFiles:
                    info.Title = "Patient files";
                    info.Key = "patientFileID";
                    info.Query = @"SELECT pf.patientFileID AS RecordId,pf.patientFileID,pf.patientID,pf.fileNumber,pf.fileNotes,pf.isDeleted AS Archived,
pt.patientNumber,pn.firstName+' '+pn.lastName AS Name,pt.patientStatus,cp.firstName+' '+cp.lastName AS CreatedBy
FROM dbo.PatientFile pf JOIN dbo.Patient pt ON pt.patientID=pf.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId
JOIN dbo.Staff cs ON cs.staffID=pf.createdByStaffID JOIN dbo.Person cp ON cp.PersonId=cs.PersonId
WHERE pn.isDeleted=0 AND pt.isDeleted=0" + (actor.Role == UserRole.Doctor ? " AND " + AssignedPatient : "");
                    info.Columns = new[]
                    {
                        "fileNumber",
                        "patientNumber",
                        "Name",
                        "patientStatus",
                        "CreatedBy"
                    };
                    break;
                case Module.Appointments:
                    info.Title = actor.Role == UserRole.Doctor ? "My appointments" : "Appointments";
                    info.Key = "appointmentID";
                    info.Query = @"SELECT ap.appointmentID AS RecordId,ap.*,ap.isDeleted AS Archived,
pt.patientNumber,pp.firstName+' '+pp.lastName AS Patient,dp.firstName+' '+dp.lastName AS Doctor,
DATEADD(MINUTE,60,CAST(ap.appointmentTime AS DATETIME)) AS EndsAt,
COALESCE(bp.firstName+' '+bp.lastName,'Patient') AS BookedBy
FROM dbo.Appointment ap JOIN dbo.Patient pt ON pt.patientID=ap.patientID JOIN dbo.Person pp ON pp.PersonId=pt.PersonId
JOIN dbo.Staff ds ON ds.staffID=ap.doctorStaffID JOIN dbo.Person dp ON dp.PersonId=ds.PersonId
LEFT JOIN dbo.Staff bs ON bs.staffID=ap.bookedByStaffID LEFT JOIN dbo.Person bp ON bp.PersonId=bs.PersonId
WHERE 1=1" + (actor.Role == UserRole.Doctor ? " AND ap.doctorStaffID=@Actor" : "");
                    info.Columns = new[]
                    {
                        "appointmentID",
                        "appointmentDate",
                        "appointmentTime",
                        "patientNumber",
                        "Patient",
                        "Doctor",
                        "appointmentStatus",
                        "reason",
                        "bookingChannel"
                    };
                    info.Filters = new[]
                    {
                        "All",
                        "Today",
                        "Upcoming",
                        "Booked",
                        "CheckedIn",
                        "InProgress",
                        "Completed",
                        "Missed",
                        "Cancelled",
                        "Website"
                    };
                    info.Order = "appointmentDate DESC,appointmentTime DESC,RecordId DESC";
                    break;
                case Module.Consultations:
                case Module.Prescriptions:
                    info.Key = module == Module.Consultations ? "consultationID" : "prescriptionID";
                    info.Title = module == Module.Consultations ? "My consultations" : "My prescriptions";
                    info.Query = module == Module.Consultations ? @"SELECT c.consultationID AS RecordId,c.*,c.isDeleted AS Archived,pt.patientNumber,
pn.firstName+' '+pn.lastName AS Patient,ap.appointmentDate,ap.appointmentTime,ap.websiteRevision AS AppointmentRevision
FROM dbo.Consultation c JOIN dbo.Appointment ap ON ap.appointmentID=c.appointmentID AND ap.patientID=c.patientID AND ap.doctorStaffID=c.doctorStaffID
JOIN dbo.Patient pt ON pt.patientID=c.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId
WHERE c.doctorStaffID=@Actor" : @"SELECT pr.prescriptionID AS RecordId,pr.*,pr.isDeleted AS Archived,pt.patientNumber,pn.firstName+' '+pn.lastName AS Patient
FROM dbo.Prescription pr JOIN dbo.Consultation c ON c.consultationID=pr.consultationID AND c.patientID=pr.patientID AND c.doctorStaffID=pr.doctorStaffID
JOIN dbo.Patient pt ON pt.patientID=pr.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId WHERE pr.doctorStaffID=@Actor AND c.isDeleted=0";
                    info.Columns = module == Module.Consultations ? new[]
                    {
                        "consultationDate",
                        "patientNumber",
                        "Patient",
                        "consultationDescription",
                        "diagnosis",
                        "consultationStatus"
                    }

                    : new[]
                    {
                        "patientNumber",
                        "Patient",
                        "medicationName",
                        "dosage",
                        "startDate",
                        "endDate"
                    };
                    break;
                case Module.Requests:
                    info.Key = "requestID";
                    info.Title = "Patient requests";
                    info.Query = @"SELECT r.requestID AS RecordId,r.*,r.isDeleted AS Archived,pt.patientNumber,pn.firstName+' '+pn.lastName AS Patient,
rp.firstName+' '+rp.lastName AS RequestedBy,ap.firstName+' '+ap.lastName AS ReviewedBy
FROM dbo.PatientActionRequest r JOIN dbo.Patient pt ON pt.patientID=r.patientID JOIN dbo.Person pn ON pn.PersonId=pt.PersonId
JOIN dbo.Staff rs ON rs.staffID=r.requestedByStaffID JOIN dbo.Person rp ON rp.PersonId=rs.PersonId
LEFT JOIN dbo.Staff admins ON admins.staffID=r.reviewedByAdminStaffID LEFT JOIN dbo.Person ap ON ap.PersonId=admins.PersonId
WHERE 1=1" + (actor.Role == UserRole.Receptionist ? " AND r.requestedByStaffID=@Actor" : "");
                    info.Columns = new[]
                    {
                        "patientNumber",
                        "Patient",
                        "requestReason",
                        "requestStatus",
                        "RequestedBy",
                        "ReviewedBy"
                    };
                    info.Filters = new[]
                    {
                        "All",
                        "Pending",
                        "Approved",
                        "Rejected"
                    };
                    break;
                case Module.Tasks:
                    info.Key = "taskID";
                    info.Title = actor.Role == UserRole.HospitalAdmin ? "Staff tasks" : "My tasks";
                    info.Query = @"SELECT t.taskID AS RecordId,t.*,t.isDeleted AS Archived,assignee.firstName+' '+assignee.lastName AS AssignedTo,
manager.firstName+' '+manager.lastName AS AssignedBy
FROM dbo.StaffTask t JOIN dbo.Staff s ON s.staffID=t.assignedToStaffID JOIN dbo.Person assignee ON assignee.PersonId=s.PersonId
JOIN dbo.Staff m ON m.staffID=t.assignedByStaffID JOIN dbo.Person manager ON manager.PersonId=m.PersonId
WHERE 1=1" + (actor.Role != UserRole.HospitalAdmin ? " AND t.assignedToStaffID=@Actor" : "");
                    info.Columns = new[]
                    {
                        "taskTitle",
                        "AssignedTo",
                        "AssignedBy",
                        "taskStatus",
                        "dueDate"
                    };
                    info.Filters = new[]
                    {
                        "All",
                        "Open",
                        "Pending",
                        "InProgress",
                        "Completed",
                        "Cancelled"
                    };
                    break;
                case Module.Addresses:
                    info.Title = "Addresses";
                    info.Key = "addressID";
                    info.Query = @"SELECT addressID AS RecordId,streetAddress,suburb,city,province,postalCode,isDeleted AS Archived FROM dbo.Address";
                    info.Columns = new[]
                    {
                        "streetAddress",
                        "suburb",
                        "city",
                        "province",
                        "postalCode"
                    };
                    break;
                default:
                    throw new ClinicProblem("Choose an available record page.");
            }

            return info;
        }
    }

    public sealed class PageResult
    {
        public DataTable Rows;
        public int Total;
    }

    public static partial class ClinicStore
    {
        public static PageResult List(CurrentUser actor, Module module, string search, string filter, bool archived, int page = 0)
        {
            var spec = Modules.Get(module, actor);
            if (archived && actor.Role != UserRole.HospitalAdmin && actor.Role != UserRole.SystemAdmin)
                throw new UnauthorizedAccessException();
            if (archived && !(module == Module.Staff || module == Module.Patients || module == Module.Addresses || module == Module.Requests || module == Module.Tasks))
                throw new UnauthorizedAccessException();
            if (!spec.Filters.Contains(filter ?? "All"))
                throw new ClinicProblem("Choose an available filter.");
            string where = " WHERE Archived=@Archived";
            var parameters = new List<object>
            {
                "@Actor",
                int.Parse(actor.Id),
                "@Archived",
                archived,
                "@Skip",
                Math.Max(0, page) * 50
            };
            if (!string.IsNullOrWhiteSpace(search))
            {
                if (search.Length > 100)
                    throw new ClinicProblem("Use up to 100 search characters.");
                where += " AND (" + string.Join(" OR ", spec.Columns.Select(column => "CONVERT(NVARCHAR(MAX),[" + column + "]) LIKE @Search")) + ")";
                parameters.Add("@Search");
                parameters.Add("%" + search.Trim() + "%");
            }

            where += Filter(module, filter);
            using (var c = Db.Open())
            using (var tx = c.BeginTransaction())
            {
                Db.Guard(c, tx, actor);
                var count = Convert.ToInt32(Db.Scalar(c, tx, "SELECT COUNT(*) FROM (" + spec.Query + ") records " + where, parameters.ToArray()));
                var rows = Db.Table(c, tx, "SELECT * FROM (" + spec.Query + ") records " + where + " ORDER BY " + spec.Order + " OFFSET @Skip ROWS FETCH NEXT 50 ROWS ONLY", parameters.ToArray());
                tx.Commit();
                return new PageResult
                {
                    Rows = rows,
                    Total = count
                };
            }
        }

        private static string Filter(Module module, string filter)
        {
            if (string.IsNullOrEmpty(filter) || filter == "All")
                return "";
            if (module == Module.Appointments)
            {
                if (filter == "Today")
                    return " AND appointmentDate=CONVERT(DATE,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'South Africa Standard Time')";
                if (filter == "Upcoming")
                    return " AND appointmentStatus IN('Booked','CheckedIn','InProgress') AND DATEADD(SECOND,DATEDIFF(SECOND,CONVERT(TIME,'00:00'),appointmentTime),CONVERT(DATETIME2,appointmentDate))>CONVERT(DATETIME2,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'South Africa Standard Time')";
                if (filter == "Website")
                    return " AND bookingChannel='Website'";
                return " AND appointmentStatus='" + filter + "'";
            }

            if (module == Module.Staff || module == Module.Administrators || module == Module.Receptionists)
            {
                if (filter == "Pending activation")
                    return " AND AccountStatus='PendingActivation'";
                if (filter == "Disabled sign-in")
                    return " AND AccountStatus='Disabled'";
                return " AND staffStatus='" + filter + "'";
            }

            if (module == Module.Doctors)
                return " AND availabilityStatus='" + filter + "'";
            if (module == Module.Patients || module == Module.History)
                return " AND patientStatus='" + filter + "'";
            if (module == Module.Requests)
                return " AND requestStatus='" + filter + "'";
            if (module == Module.Tasks)
                return filter == "Open" ? " AND taskStatus IN('Pending','InProgress')" : " AND taskStatus='" + filter + "'";
            return "";
        }

        internal static DataRow Record(SqlConnection c, SqlTransaction tx, CurrentUser actor, Module module, int id)
        {
            var spec = Modules.Get(module, actor);
            var table = Db.Table(c, tx, "SELECT * FROM (" + spec.Query + ") records WHERE RecordId=@Id", "@Actor", int.Parse(actor.Id), "@Id", id);
            if (table.Rows.Count != 1)
                throw new ClinicProblem("This record is unavailable for your role.");
            return table.Rows[0];
        }

        public static DataRow Get(CurrentUser actor, Module module, int id)
        {
            using (var c = Db.Open())
            using (var tx = c.BeginTransaction())
            {
                Db.Guard(c, tx, actor);
                var row = Record(c, tx, actor, module, id);
                tx.Commit();
                return row;
            }
        }

        internal static void Expect(DataRow current, DataRow original, params string[] fields)
        {
            if (original == null)
                throw new ClinicProblem("Reopen this record before saving.");
            foreach (string field in fields)
            {
                var first = current[field];
                var second = original[field];
                bool equal = first is byte[] && second is byte[] ? ((byte[])first).SequenceEqual((byte[])second) : Equals(first, second);
                if (!equal)
                    throw new ClinicProblem("This record changed. Refresh before saving again.");
            }
        }
    }
}
