using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Defines a behavior that can be applied to a specific handler to modify or intercept its execution.
    /// </summary>
    /// <typeparam name="THandler">The handler type this behavior applies to.</typeparam>
    public interface IBehavior<THandler>
    {
        /// <summary>
        /// Executes the behavior, wrapping the handler execution.
        /// </summary>
        /// <typeparam name="TRequest">The type of the request.</typeparam>
        /// <typeparam name="TResponse">The type of the response.</typeparam>
        /// <param name="request">The request being processed.</param>
        /// <param name="handler">The handler instance.</param>
        /// <param name="next">The next delegate in the behavior chain.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from the handler.</returns>
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Defines a global behavior that can be applied to all handlers in the pipeline.
    /// </summary>
    public interface IBehavior
    {
        /// <summary>
        /// Executes the global behavior, wrapping the handler execution.
        /// </summary>
        /// <typeparam name="TRequest">The type of the request.</typeparam>
        /// <typeparam name="TResponse">The type of the response.</typeparam>
        /// <param name="request">The request being processed.</param>
        /// <param name="next">The next delegate in the behavior chain.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from the handler.</returns>
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }
}