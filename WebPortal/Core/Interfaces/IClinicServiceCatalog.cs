using clinic_management_web.Core.Models;

namespace clinic_management_web.Core.Interfaces
{
    public interface IClinicServiceCatalog
    {
        ServiceCatalogueResult GetPublicServices();
    }
}
