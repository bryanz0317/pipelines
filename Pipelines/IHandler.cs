using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Defines a handler that processes a request and returns a response.
    /// </summary>
    /// <typeparam name="TRequest">The type of the request.</typeparam>
    /// <typeparam name="TResponse">The type of the response.</typeparam>
    public interface IHandler<TRequest, TResponse>
    {
        /// <summary>
        /// Handles the specified request and returns a response.
        /// </summary>
        /// <param name="request">The request to handle.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from handling the request.</returns>
        Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Defines a handler that returns a response without processing a request.
    /// </summary>
    /// <typeparam name="TResponse">The type of the response.</typeparam>
    public interface IHandler<TResponse>
    {
        /// <summary>
        /// Handles execution and returns a response.
        /// </summary>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The response from handling.</returns>
        Task<TResponse> Handle(CancellationToken cancellationToken = default);
    }
}