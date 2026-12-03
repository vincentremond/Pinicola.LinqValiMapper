using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Pinicola.LinqValiMapper.DependencyInjection;

public static class ValiMapperServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddValiMappersFromAssemblyContaining<T>(
            ServiceLifetime lifetime = ServiceLifetime.Scoped,
            bool includeInternalTypes = false
        ) =>
            services.AddValiMappersFromAssembly(typeof(T).Assembly, lifetime, includeInternalTypes);

        public IServiceCollection AddValiMappersFromAssemblyContaining(
            Type markerType,
            ServiceLifetime lifetime = ServiceLifetime.Scoped,
            bool includeInternalTypes = false
        ) =>
            services.AddValiMappersFromAssembly(markerType.Assembly, lifetime, includeInternalTypes);

        public IServiceCollection AddValiMappersFromAssemblies(
            IEnumerable<Assembly> assemblies,
            ServiceLifetime lifetime = ServiceLifetime.Scoped,
            bool includeInternalTypes = false
        )
        {
            foreach (var assembly in assemblies.Distinct())
            {
                services.AddValiMappersFromAssembly(assembly, lifetime, includeInternalTypes);
            }

            return services;
        }

        public IServiceCollection AddValiMappersFromAssembly(
            Assembly assembly,
            ServiceLifetime lifetime = ServiceLifetime.Scoped,
            bool includeInternalTypes = false
        )
        {
            services.TryAdd(new ServiceDescriptor(
                typeof(IValiMapperStrategyResolver<,,>),
                typeof(ValiMapperStrategyResolver<,,>),
                lifetime
            ));

            services.TryAdd(new ServiceDescriptor(
                typeof(IValiMapperDispatcher),
                typeof(ValiMapperDispatcher),
                lifetime
            ));

            var candidateTypes = includeInternalTypes
                ? assembly.GetTypes()
                : assembly.GetExportedTypes();

            foreach (var implementationType in candidateTypes)
            {
                if (!implementationType.IsClass || implementationType.IsAbstract || implementationType.IsGenericTypeDefinition)
                {
                    continue;
                }

                var registeredAny = false;
                foreach (var iface in implementationType.GetInterfaces())
                {
                    if (!iface.IsGenericType)
                    {
                        continue;
                    }

                    var genericDef = iface.GetGenericTypeDefinition();
                    if (genericDef == typeof(IValiMapper<,>) || genericDef == typeof(IValiMapperStrategy<,,>))
                    {
                        services.TryAddEnumerable(ServiceDescriptor.Describe(iface, implementationType, lifetime));
                        registeredAny = true;
                    }
                }

                if (registeredAny)
                {
                    services.TryAdd(ServiceDescriptor.Describe(implementationType, implementationType, lifetime));
                }
            }

            return services;
        }
    }
}
