using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Defines the contract for executing handlers through a pipeline with optional behaviors.
    /// </summary>
    public interface IPipeline
    {
        /// <summary>
        /// Executes a handler with a request and returns a response.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;TRequest, TResponse&gt;.</typeparam>
        /// <typeparam name="TRequest">The request type.</typeparam>
        /// <typeparam name="TResponse">The response type.</typeparam>
        /// <param name="request">The request to handle.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from the handler.</returns>
        Task<TResponse> Execute<THandler, TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, TResponse>;

        /// <summary>
        /// Executes a handler without a request and returns a response.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;TResponse&gt;.</typeparam>
        /// <typeparam name="TResponse">The response type.</typeparam>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from the handler.</returns>
        Task<TResponse> Execute<THandler, TResponse>(CancellationToken cancellationToken = default)
            where THandler : IHandler<TResponse>;

        /// <summary>
        /// Executes a handler with a request and returns an empty result.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;TRequest, EmptyResult&gt;.</typeparam>
        /// <typeparam name="TRequest">The request type.</typeparam>
        /// <param name="request">The request to handle.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>A completed task.</returns>
        Task Execute<THandler, TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, EmptyResult>;

        /// <summary>
        /// Executes a handler without a request and returns an empty result.
        /// </summary>
        /// <typeparam name="THandler">The handler type implementing IHandler&lt;EmptyResult&gt;.</typeparam>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>A completed task.</returns>
        Task Execute<THandler>(CancellationToken cancellationToken = default)
            where THandler : IHandler<EmptyResult>;
    }
}