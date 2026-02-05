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
        /// <summary>
        /// Initializes a new instance of the RegistrationOptions class.
        /// </summary>
        public RegistrationOptions()
        {
        }

        internal List<Assembly> Assemblies { get; } = new List<Assembly>();

        internal List<ServiceDescriptor> BehaviorDescriptors { get; } = new List<ServiceDescriptor>();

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

        /// <summary>
        /// Registers a global pipeline implementation that will be resolved as <see cref="IBehavior"/>.
        /// </summary>
        /// <typeparam name="TBehavior">Concrete behavior type implementing <see cref="IBehavior"/>.</typeparam>
        /// <returns>The same <see cref="RegistrationOptions"/> instance for fluent configuration.</returns>
        public RegistrationOptions AddBehavior<TBehavior>()
            where TBehavior : class, IBehavior
        {
            BehaviorDescriptors.Add(ServiceDescriptor.Transient(typeof(IBehavior), typeof(TBehavior)));
            return this;
        }

        /// <summary>
        /// Registers an open generic behavior type.
        /// </summary>
        /// <param name="behavior">The open generic behavior type implementing <see cref="IBehavior{THandler}"/>.</param>
        /// <returns>The same <see cref="RegistrationOptions"/> instance for fluent configuration.</returns>
        public RegistrationOptions AddOpenBehavior(System.Type behavior)
        {
            BehaviorDescriptors.Add(ServiceDescriptor.Transient(typeof(IBehavior<>), behavior));
            return this;
        }
    }
}