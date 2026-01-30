using Pipelines;
using System.Collections.Generic;
using System.Reflection;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Options used to control which assemblies are scanned and which pipelines are registered.
    /// Use fluent methods to add assemblies and pipeline descriptors before calling <see cref="ServiceCollectionExtensions.AddPipelines"/>.
    /// </summary>
    public sealed class RegistrationOptions
    {
        public RegistrationOptions()
        {
        }

        internal List<Assembly> Assemblies { get; } = new List<Assembly>();

        internal List<ServiceDescriptor> GlobalPipelineDescriptors { get; } = new List<ServiceDescriptor>();

        internal List<ServiceDescriptor> HandlerBehaviorDescriptors { get; } = new List<ServiceDescriptor>();

        internal List<ServiceDescriptor> HandlerPipelineDescriptors { get; } = new List<ServiceDescriptor>();

        /// <summary>
        /// Adds one or more assemblies to the scan list.
        /// </summary>
        /// <param name="assemblies">Assemblies to scan for handlers implementations.</param>
        /// <returns>The same <see cref="RegistrationOptions"/> instance for fluent configuration.</returns>
        public RegistrationOptions AddAssemblies(params Assembly[] assemblies)
        {
            Assemblies.AddRange(assemblies);
            return this;
        }

        public RegistrationOptions AddBehavior(System.Type behavior)
        {
            HandlerBehaviorDescriptors.Add(ServiceDescriptor.Singleton(typeof(IBehavior<>), behavior));
            return this;
        }

        /// <summary>
        /// Registers a global pipeline implementation that will be resolved as <see cref="IGlobalPipeline"/>.
        /// </summary>
        /// <typeparam name="TPipeline">Concrete pipeline type implementing <see cref="IGlobalPipeline"/>.</typeparam>
        /// <returns>The same <see cref="RegistrationOptions"/> instance for fluent configuration.</returns>
        public RegistrationOptions AddGlobal<TPipeline>()
            where TPipeline : class, IGlobalPipeline
        {
            GlobalPipelineDescriptors.Add(ServiceDescriptor.Singleton(typeof(IGlobalPipeline), typeof(TPipeline)));
            return this;
        }

        /// <summary>
        /// Registers a handler-specific pipeline implementation for the given handler/request/response generic combination.
        /// The pipeline will be registered as <see cref="IUseCasePipeline{THandler, TRequest, TResponse}"/>.
        /// </summary>
        /// <typeparam name="THandlerPipelineType">Concrete pipeline type implementing <see cref="IUseCasePipeline{THandler, TRequest, TResponse}"/>.</typeparam>
        /// <typeparam name="THandler">Handler type implementing <see cref="IUseCase{TRequest, TResponse}"/>.</typeparam>
        /// <typeparam name="TRequest">Request type.</typeparam>
        /// <typeparam name="TResponse">Response type.</typeparam>
        /// <returns>The same <see cref="RegistrationOptions"/> instance for fluent configuration.</returns>
        public RegistrationOptions AddHandlerSpecific<THandlerPipelineType, THandler, TRequest, TResponse>()
            where THandlerPipelineType : class, IUseCasePipeline<THandler, TRequest, TResponse>
            where THandler : IUseCase<TRequest, TResponse>
            where TRequest : class
            where TResponse : class
        {
            HandlerPipelineDescriptors.Add(ServiceDescriptor.Singleton(typeof(IUseCasePipeline<THandler, TRequest, TResponse>), typeof(THandlerPipelineType)));
            return this;
        }
    }
}