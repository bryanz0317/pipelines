using Pipelines;
using System.Collections.Generic;
using System.Reflection;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Options used to control which assemblies are scanned and which pipelines are registered.
    /// Use fluent methods to add assemblies and pipeline descriptors before calling <see cref="ServiceCollectionExtensions.AddPipelines"/>.
    /// </summary>
    public sealed class PipelineRegistrationOptions
    {
        public PipelineRegistrationOptions()
        {
        }

        // Assemblies to scan for handlers.
        internal List<Assembly> Assemblies { get; } = new List<Assembly>();

        // Global pipelines registered as IRequestPipeline.
        internal List<ServiceDescriptor> GlobalPipelineDescriptors { get; } = new List<ServiceDescriptor>();

        // Pipelines that are specific to particular handler/request/response generic combinations.
        internal List<ServiceDescriptor> HandlerPipelineDescriptors { get; } = new List<ServiceDescriptor>();

        /// <summary>
        /// Adds one or more assemblies to the scan list.
        /// </summary>
        /// <param name="assemblies">Assemblies to scan for handlers implementations.</param>
        /// <returns>The same <see cref="PipelineRegistrationOptions"/> instance for fluent configuration.</returns>
        public PipelineRegistrationOptions AddAssemblies(params Assembly[] assemblies)
        {
            Assemblies.AddRange(assemblies);
            return this;
        }

        /// <summary>
        /// Registers a global pipeline implementation that will be resolved as <see cref="IRequestPipeline"/>.
        /// </summary>
        /// <typeparam name="TPipeline">Concrete pipeline type implementing <see cref="IRequestPipeline"/>.</typeparam>
        /// <returns>The same <see cref="PipelineRegistrationOptions"/> instance for fluent configuration.</returns>
        public PipelineRegistrationOptions AddGlobal<TPipeline>()
            where TPipeline : class, IRequestPipeline
        {
            GlobalPipelineDescriptors.Add(ServiceDescriptor.Singleton(typeof(IRequestPipeline), typeof(TPipeline)));
            return this;
        }

        /// <summary>
        /// Registers a handler-specific pipeline implementation for the given handler/request/response generic combination.
        /// The pipeline will be registered as <see cref="IRequestPipeline{THandler, TRequest, TResponse}"/>.
        /// </summary>
        /// <typeparam name="THandlerPipelineType">Concrete pipeline type implementing <see cref="IRequestPipeline{THandler, TRequest, TResponse}"/>.</typeparam>
        /// <typeparam name="THandler">Handler type implementing <see cref="IRequestHandler{TRequest, TResponse}"/>.</typeparam>
        /// <typeparam name="TRequest">Request type.</typeparam>
        /// <typeparam name="TResponse">Response type.</typeparam>
        /// <returns>The same <see cref="PipelineRegistrationOptions"/> instance for fluent configuration.</returns>
        public PipelineRegistrationOptions AddHandlerSpecific<THandlerPipelineType, THandler, TRequest, TResponse>()
            where THandlerPipelineType : class, IRequestPipeline<THandler, TRequest, TResponse>
            where THandler : IRequestHandler<TRequest, TResponse>
            where TRequest : class
            where TResponse : class
        {
            HandlerPipelineDescriptors.Add(ServiceDescriptor.Singleton(typeof(IRequestPipeline<THandler, TRequest, TResponse>), typeof(THandlerPipelineType)));
            return this;
        }
    }
}