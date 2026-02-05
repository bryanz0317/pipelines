using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    public interface IPipeline
    {
        Task<TResponse> Execute<THandler, TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, TResponse>;

        Task<TResponse> Execute<THandler, TResponse>(CancellationToken cancellationToken = default)
            where THandler : IHandler<TResponse>;

        Task Execute<THandler, TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, EmptyResult>;

        Task Execute<THandler>(CancellationToken cancellationToken = default)
            where THandler : IHandler<EmptyResult>;
    }
}