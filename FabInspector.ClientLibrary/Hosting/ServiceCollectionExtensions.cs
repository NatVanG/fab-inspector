using System.Net.Http;
using FabInspector.Fabric;
using Ric.Core;
using Microsoft.Extensions.DependencyInjection;

namespace FabInspector.ClientLibrary.Hosting
{
    /// <summary>
    /// DI bootstrap for FabInspector core services. Hosts (CLI, WinForm, Web) call
    /// <see cref="AddFabInspectorCore"/> on their <see cref="IServiceCollection"/> and
    /// then resolve per-run services through an <see cref="IServiceScope"/>.
    /// </summary>
    /// <remarks>
    /// Operator registrations remain the responsibility of each host.
    /// </remarks>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the process-wide collaborators that every inspection host needs.
        /// Registers shared services and a transient inspection engine.
        /// </summary>
        public static IServiceCollection AddFabInspectorCore(this IServiceCollection services)
        {
            // HttpClient is thread-safe and intended to be reused process-wide. Registering
            // it as a singleton matches the existing FabInspector pattern (one shared
            // HttpClient on Main) and avoids socket-exhaustion from per-call construction.
            services.AddSingleton(_ => FabricHttpSecurity.CreateHttpClient());
            services.AddSingleton<IFabricFileSystemFactory, FabricFileSystemFactory>();
            services.AddTransient<InspectionEngine>();

            return services;
        }
    }
}
