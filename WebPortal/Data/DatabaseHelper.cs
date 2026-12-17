using System.Configuration;

namespace clinic_management_web.Data
{
    public static class DatabaseHelper
    {
        public static string ConnectionString
        {
            get
            {
                return ConfigurationManager.ConnectionStrings["ClinicManagementDB"].ConnectionString;
            }
        }
    }
}
