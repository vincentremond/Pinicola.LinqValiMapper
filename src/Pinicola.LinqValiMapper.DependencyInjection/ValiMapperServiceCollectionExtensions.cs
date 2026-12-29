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

        public IServiceCollection AddValiMapperWrapper(
            Type openGenericWrapperType,
            ServiceLifetime lifetime = ServiceLifetime.Scoped
        )
        {
            ArgumentNullException.ThrowIfNull(openGenericWrapperType);

            if (!openGenericWrapperType.IsClass
                || openGenericWrapperType.IsAbstract
                || !openGenericWrapperType.IsGenericTypeDefinition
                || openGenericWrapperType.GetGenericArguments().Length != 2)
            {
                throw new ArgumentException(
                    "Wrapper type must be a non-abstract open generic class with two type parameters.",
                    nameof(openGenericWrapperType)
                );
            }

            var registeredMappers = services
                .Where(d => d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition() == typeof(IValiMapper<,>))
                .Select(d => d.ServiceType)
                .Distinct()
                .ToList();

            foreach (var serviceType in registeredMappers)
            {
                var typeArguments = serviceType.GetGenericArguments();
                Type closedWrapperType;
                try
                {
                    closedWrapperType = openGenericWrapperType.MakeGenericType(typeArguments);
                }
                catch (ArgumentException)
                {
                    continue;
                }

                var registeredAny = false;
                foreach (var iface in closedWrapperType.GetInterfaces())
                {
                    if (!iface.IsGenericType
                        || iface.GetGenericTypeDefinition() != typeof(IValiMapper<,>)
                        || iface == serviceType)
                    {
                        continue;
                    }

                    services.TryAddEnumerable(ServiceDescriptor.Describe(iface, closedWrapperType, lifetime));
                    registeredAny = true;
                }

                if (registeredAny)
                {
                    services.TryAdd(ServiceDescriptor.Describe(closedWrapperType, closedWrapperType, lifetime));
                }
            }

            return services;
        }
    }
}
