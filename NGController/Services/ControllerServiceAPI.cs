using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;

namespace NGController.Services
{
    /// <summary>
    /// Base for controller services with a start/stop lifecycle. Register them with
    /// <see cref="ControllerServiceCollectionExtensions.AddControllerService{T}"/>; <see cref="ApplicationHostService"/>
    /// then starts them in registration order and stops them in reverse.
    /// </summary>
    public abstract class ControllerServiceAPI
    {
        public virtual Task StartService() { return Task.CompletedTask; }

        public virtual Task StopService() { return Task.CompletedTask; }

        /// <summary>Called by <see cref="NexusService"/> once the message bus is up.</summary>
        public virtual void StartNetworking() { }
    }

    public static class ControllerServiceCollectionExtensions
    {
        /// <summary>
        /// Registers <typeparamref name="T"/> as a singleton, and the same instance as a <see cref="ControllerServiceAPI"/>
        /// so it takes part in start, networking and stop.
        /// </summary>
        public static IServiceCollection AddControllerService<T>(this IServiceCollection services) where T : ControllerServiceAPI
        {
            services.AddSingleton<T>();
            services.AddSingleton<ControllerServiceAPI>(sp => sp.GetRequiredService<T>());
            return services;
        }
    }
}
