using System;

namespace clinic_management_web
{
    public enum WebsitePermission
    {
        OwnProfile,
        OwnAppointments,
        AppointmentSchedule,
        AssignedAppointments,
        PatientLookup,
        AssignedClinicalHistory,
        AssignedTasks,
        OperationalReports,
        StaffDirectory,
        ManagedTasks,
        PatientRequestSummaries,
        AccountOverview,
        SecurityOverview,
        SystemStatus
    }

    public static class WebsitePermissions
    {
        public static bool Allows(CurrentUser user, WebsitePermission permission)
        {
            int id;
            if (user == null || !int.TryParse(user.Id, out id) || id <= 0 || !Enum.IsDefined(typeof(UserRole), user.Role))
                return false;
            switch (permission)
            {
                case WebsitePermission.OwnProfile:
                    return true;
                case WebsitePermission.OwnAppointments:
                    return user.Role == UserRole.Patient;
                case WebsitePermission.AppointmentSchedule:
                    return user.Role == UserRole.Receptionist || user.Role == UserRole.HospitalAdmin;
                case WebsitePermission.AssignedAppointments:
                case WebsitePermission.AssignedClinicalHistory:
                    return user.Role == UserRole.Doctor;
                case WebsitePermission.PatientLookup:
                    return user.Role == UserRole.Receptionist;
                case WebsitePermission.AssignedTasks:
                    return user.Role == UserRole.Doctor || user.Role == UserRole.Receptionist;
                case WebsitePermission.OperationalReports:
                case WebsitePermission.StaffDirectory:
                case WebsitePermission.ManagedTasks:
                case WebsitePermission.PatientRequestSummaries:
                    return user.Role == UserRole.HospitalAdmin;
                case WebsitePermission.AccountOverview:
                case WebsitePermission.SecurityOverview:
                case WebsitePermission.SystemStatus:
                    return user.Role == UserRole.SystemAdmin;
                default:
                    return false;
            }
        }

        public static void Demand(CurrentUser user, WebsitePermission permission)
        {
            if (!Allows(user, permission))
                throw new UnauthorizedAccessException("This operation is not available for your website role.");
        }

        public static bool Owns(CurrentUser user, int patientId)
        {
            return Allows(user, WebsitePermission.OwnAppointments) && user.Id == patientId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
