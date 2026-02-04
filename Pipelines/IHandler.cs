using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Use case to handle a request and provide a response
    /// </summary>
    /// <typeparam name="TRequest"></typeparam>
    /// <typeparam name="TResponse"></typeparam>
    public interface IHandler<TRequest, TResponse>
    {
        Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken = default);
    }

    public interface IHandler<TResponse>
    {
        Task<TResponse> Handle(CancellationToken cancellationToken = default);
    }
}