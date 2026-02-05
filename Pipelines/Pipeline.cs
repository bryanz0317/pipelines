using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Implements the pipeline pattern for executing handlers with optional behaviors.
    /// </summary>
    public class Pipeline : IPipeline
    {
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Initializes a new instance of the Pipeline class.
        /// </summary>
        /// <param name="serviceProvider">The service provider for resolving handlers and behaviors.</param>
        /// <exception cref="ArgumentNullException">Thrown when serviceProvider is null.</exception>
        public Pipeline(
            IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        /// <summary>
        /// Executes a handler with a request and returns a response.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;TRequest, TResponse&gt;.</typeparam>
        /// <typeparam name="TRequest">The request type.</typeparam>
        /// <typeparam name="TResponse">The response type.</typeparam>
        /// <param name="request">The request to handle.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from the handler.</returns>
        public async Task<TResponse> Execute<THandler, TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, TResponse>
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();

            Func<TRequest, CancellationToken, Task<TResponse>> handleDelegate = handler.Handle;
            handleDelegate = AggregateScopedBehavior(handler, handleDelegate);
            handleDelegate = AggregateGlobalBehavior(handleDelegate);

            return await handleDelegate(request, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Executes a handler without a request and returns a response.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;TResponse&gt;.</typeparam>
        /// <typeparam name="TResponse">The response type.</typeparam>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from the handler.</returns>
        public async Task<TResponse> Execute<THandler, TResponse>(CancellationToken cancellationToken = default) where THandler : IHandler<TResponse>
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();

            Func<object, CancellationToken, Task<TResponse>> handleDelegate = (r, c) => handler.Handle(c);
            handleDelegate = AggregateScopedBehavior(handler, handleDelegate);
            handleDelegate = AggregateGlobalBehavior(handleDelegate);

            return await handleDelegate(new object(), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Executes a handler with a request and returns an empty result.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;TRequest, EmptyResult&gt;.</typeparam>
        /// <typeparam name="TRequest">The request type.</typeparam>
        /// <param name="request">The request to handle.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>A completed task.</returns>
        public async Task Execute<THandler, TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, EmptyResult>
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();

            Func<TRequest, CancellationToken, Task<EmptyResult>> handleDelegate = handler.Handle;
            handleDelegate = AggregateScopedBehavior(handler, handleDelegate);
            handleDelegate = AggregateGlobalBehavior(handleDelegate);

            await handleDelegate(request, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Executes a handler without a request and returns an empty result.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;EmptyResult&gt;.</typeparam>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>A completed task.</returns>
        public async Task Execute<THandler>(CancellationToken cancellationToken = default) where THandler : IHandler<EmptyResult>
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();

            Func<object, CancellationToken, Task<EmptyResult>> handleDelegate = (r, c) => handler.Handle(c);
            handleDelegate = AggregateScopedBehavior(handler, handleDelegate);
            handleDelegate = AggregateGlobalBehavior(handleDelegate);

            await handleDelegate(new object(), cancellationToken).ConfigureAwait(false);
        }

        private Func<object, CancellationToken, Task<TResponse>> AggregateGlobalBehavior<TResponse>(Func<object, CancellationToken, Task<TResponse>> handleDelegate)
        {
            IEnumerable<IBehavior> globalBehavior = _serviceProvider.GetServices<IBehavior>();
            if (globalBehavior.Any())
            {
                handleDelegate = globalBehavior
                    .Reverse()
                    .Aggregate(handleDelegate, (next, gp) => (r, ct) => gp.Execute(r, next, ct));
            }

            return handleDelegate;
        }

        private Func<TRequest, CancellationToken, Task<TResponse>> AggregateGlobalBehavior<TRequest, TResponse>(Func<TRequest, CancellationToken, Task<TResponse>> handleDelegate)
        {
            IEnumerable<IBehavior> globalBehavior = _serviceProvider.GetServices<IBehavior>();
            if (globalBehavior.Any())
            {
                handleDelegate = globalBehavior
                    .Reverse()
                    .Aggregate(handleDelegate, (next, gp) => (r, ct) => gp.Execute(r, next, ct));
            }

            return handleDelegate;
        }

        private Func<object, CancellationToken, Task<TResponse>> AggregateScopedBehavior<THandler, TResponse>(THandler handler, Func<object, CancellationToken, Task<TResponse>> handleDelegate) where THandler : IHandler<TResponse>
        {
            IEnumerable<IBehavior<THandler>> handlerBehavior = _serviceProvider.GetServices<IBehavior<THandler>>();
            if (handlerBehavior.Any())
            {
                handleDelegate = handlerBehavior
                    .Reverse()
                    .Aggregate(handleDelegate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            return handleDelegate;
        }

        private Func<TRequest, CancellationToken, Task<TResponse>> AggregateScopedBehavior<THandler, TRequest, TResponse>(THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> handleDelegate) where THandler : IHandler<TRequest, TResponse>
        {
            IEnumerable<IBehavior<THandler>> handlerBehavior = _serviceProvider.GetServices<IBehavior<THandler>>();
            if (handlerBehavior.Any())
            {
                handleDelegate = handlerBehavior
                    .Reverse()
                    .Aggregate(handleDelegate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            return handleDelegate;
        }
    }
}