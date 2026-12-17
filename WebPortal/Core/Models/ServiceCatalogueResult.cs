using System.Collections.Generic;

namespace clinic_management_web.Core.Models
{
    public sealed class ServiceCatalogueResult
    {
        public ServiceCatalogueResult()
        {
            Services = new List<ClinicService>();
        }

        public IList<ClinicService> Services { get; set; }
        public bool IsFallback { get; set; }
    }
}
