using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Truss.Application;
using Truss.Application.Pipeline;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Provides methods to register the Truss execution pipeline.
    /// Lives in the Microsoft.Extensions.DependencyInjection namespace so registration
    /// is available in the composition root without additional usings.
    /// </summary>
    public static class TrussApplicationModule
    {
        /// <summary>
        /// Registers the dispatcher, the validation pipeline and every handler and validator
        /// found in the configured assemblies.
        /// Assemblies must be registered explicitly; there is no implicit discovery.
        /// Calling it more than once is safe: nothing is registered twice.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configure">The configuration action used to expose handler assemblies.</param>
        /// <returns>The updated <see cref="IServiceCollection"/>.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no assembly is registered or when a request has more than one handler.
        /// </exception>
        public static IServiceCollection AddTruss(this IServiceCollection services, Action<TrussOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            var options = new TrussOptions();
            configure(options);

            if (options.Assemblies.Count == 0)
            {
                throw new InvalidOperationException(
                    "At least one assembly must be registered. Use options.AddAssembly<TMarker>() to expose the assemblies that contain your handlers."
                );
            }

            services.TryAddScoped<IDispatcher, Dispatcher>();
            services.TryAddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
            services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)));

            foreach (var assembly in options.Assemblies.Distinct())
            {
                foreach (var type in assembly.GetTypes().Where(IsImplementation))
                {
                    RegisterRequestHandlers(services, type);
                    RegisterMany(services, type, typeof(IDomainEventHandler<>));
                    RegisterMany(services, type, typeof(IValidator<>));
                }
            }

            return services;
        }

        private static bool IsImplementation(Type type)
        {
            return type.IsClass && !type.IsAbstract && !type.IsGenericTypeDefinition;
        }

        /// <summary>
        /// Registers the request handlers implemented by a type, refusing a second handler
        /// for a request that already has one: the dispatcher would silently pick the last.
        /// </summary>
        private static void RegisterRequestHandlers(IServiceCollection services, Type type)
        {
            foreach (var @interface in ClosedInterfaces(type, typeof(IRequestHandler<,>)))
            {
                var existing = services.FirstOrDefault(descriptor => !descriptor.IsKeyedService && descriptor.ServiceType == @interface);

                if (existing is null)
                {
                    services.AddTransient(@interface, type);
                    continue;
                }

                if (existing.ImplementationType != type)
                {
                    throw new InvalidOperationException(
                        $"Request type {@interface.GenericTypeArguments[0].Name} has more than one handler: " +
                        $"{existing.ImplementationType?.Name ?? "a factory registration"} and {type.Name}."
                    );
                }
            }
        }

        private static void RegisterMany(IServiceCollection services, Type type, Type genericInterface)
        {
            foreach (var @interface in ClosedInterfaces(type, genericInterface))
                services.TryAddEnumerable(ServiceDescriptor.Transient(@interface, type));
        }

        private static IEnumerable<Type> ClosedInterfaces(Type type, Type genericInterface)
        {
            return type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == genericInterface);
        }
    }
}
