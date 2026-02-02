using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    public interface IBehavior<THandler>
    {
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }

    public interface IBehavior
    {
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }

    public interface IBehavior<THandler, TRequest, TResponse>
        where THandler : IHandler<TRequest, TResponse>
    {
        Task<TResponse> Execute(TRequest request, THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }
}