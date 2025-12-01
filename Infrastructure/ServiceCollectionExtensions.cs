using Microsoft.Extensions.DependencyInjection;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Services;
using OvrikaStokTakip.Validation;

namespace OvrikaStokTakip.Infrastructure
{
    /// <summary>
    /// Extension methods for service collection configuration
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers all services for the application
        /// </summary>
        public static IServiceCollection AddOvrikaServices(this IServiceCollection services)
        {
            // Logging
            services.AddSingleton<ILoggerService, LoggerService>();

            // Repositories
            services.AddScoped<IStokKartiRepository, StokKartiRepository>();
            services.AddScoped<IStokHareketRepository, StokHareketRepository>();
            services.AddScoped<IBayiStokRepository, BayiStokRepository>();
            services.AddScoped<IKullaniciRepository, KullaniciRepository>();
            services.AddScoped<IBayiRepository, BayiRepository>();
            services.AddScoped<IIrsaliyeRepository, IrsaliyeRepository>();

            // Unit of Work
            services.AddScoped<DAL.IUnitOfWork, DAL.UnitOfWork>();

            // Business Logic Services
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IStokGirisService, StokGirisService>();
            services.AddScoped<IIrsaliyeService, IrsaliyeService>();
            services.AddScoped<IPdfIrsaliyeService, PdfIrsaliyeService>();
            services.AddScoped<StokAlimService>();

            // Validation
            services.AddSingleton<IStokKartiValidator, StokKartiValidator>();

            return services;
        }
    }
}

