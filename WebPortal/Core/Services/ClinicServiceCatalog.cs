using System;
using System.Collections.Generic;
using clinic_management_web.Core.Interfaces;
using clinic_management_web.Core.Models;
using clinic_management_web.Data.Database;
using clinic_management_web.Data.Repositories;

namespace clinic_management_web.Core.Services
{
    public sealed class ClinicServiceCatalog : IClinicServiceCatalog
    {
        private readonly ClinicServiceRepository repository;
        public ClinicServiceCatalog() : this(new ClinicServiceRepository(new ClinicSqlConnectionFactory()))
        {
        }

        public ClinicServiceCatalog(ClinicServiceRepository repository)
        {
            if (repository == null)
            {
                throw new ArgumentNullException("repository");
            }

            this.repository = repository;
        }

        public ServiceCatalogueResult GetPublicServices()
        {
            try
            {
                var services = repository.GetActiveServices();
                return new ServiceCatalogueResult
                {
                    Services = services ?? new List<ClinicService>(),
                    IsFallback = false
                };
            }
            catch (Exception exception)
            {
                ErrorLogger.Log(exception, "Loading public clinic services");
            }

            return new ServiceCatalogueResult
            {
                Services = new List<ClinicService>(),
                IsFallback = true
            };
        }
    }
}
