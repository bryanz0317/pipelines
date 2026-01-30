using Pipelines;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Extension methods to register pipeline components and handlers into an <see cref="IServiceCollection"/>.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Scans the configured assemblies for request handlers and registers them and any configured pipelines.
        /// </summary>
        /// <param name="services">The service collection to add registrations to.</param>
        /// <param name="configure">Callback to configure <see cref="RegistrationOptions"/> (assemblies, pipelines).</param>
        /// <returns>The original <paramref name="services"/> instance for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="configure"/> is null.</exception>
        public static IServiceCollection AddPipelines(this IServiceCollection services, Action<RegistrationOptions> configure)
        {
            if (services is null) throw new ArgumentNullException(nameof(services));
            if (configure is null) throw new ArgumentNullException(nameof(configure));

            var options = new RegistrationOptions();
            configure.Invoke(options);

            foreach (Assembly assembly in options.Assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                }

                foreach (Type type in types)
                {
                    if (type is null) continue;
                    if (type.IsAbstract || type.IsInterface) continue;

                    IEnumerable<Type> handlerIfaces = type.GetInterfaces()
                        .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IUseCase<,>));

                    foreach (Type iface in handlerIfaces)
                    {
                        services.AddTransient(iface, type);
                    }

                    services.AddTransient(type);
                }
            }

            foreach (ServiceDescriptor behaviorDescriptor in options.HandlerBehaviorDescriptors)
            {
                services.Add(behaviorDescriptor);
            }

            foreach (ServiceDescriptor pipelineDescriptor in options.HandlerPipelineDescriptors)
            {
                services.Add(pipelineDescriptor);
            }

            foreach (ServiceDescriptor globalPipelineDescriptor in options.GlobalPipelineDescriptors)
            {
                services.Add(globalPipelineDescriptor);
            }

            services.AddSingleton<IPipeline, Pipeline>();

            return services;
        }
    }
}