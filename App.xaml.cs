using System.Configuration;
using System.Data;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using OvrikaStokTakip.Infrastructure;

namespace OvrikaStokTakip
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; } = null!;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Configure Dependency Injection
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddOvrikaServices();
            ServiceProvider = serviceCollection.BuildServiceProvider();

            await OvrikaStokTakip.Database.DbInitializer.InitializeAsync();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Dispose service provider if needed
            if (ServiceProvider is IDisposable disposable)
            {
                disposable.Dispose();
            }
            base.OnExit(e);
        }
    }

}
