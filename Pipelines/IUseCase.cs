using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Use case to handle a request and provide a response
    /// </summary>
    /// <typeparam name="TRequest"></typeparam>
    /// <typeparam name="TResponse"></typeparam>
    public interface IUseCase<TRequest, TResponse>
        where TRequest : class
        where TResponse : class
    {
        Task<TResponse> Execute(TRequest request, CancellationToken cancellationToken = default);
    }
}