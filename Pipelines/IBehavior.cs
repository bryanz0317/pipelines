using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    public interface IBehavior<THandler> : IHandlerBehavior
    {
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            where TRequest : class
            where TResponse : class;
    }

    public interface IHandlerBehavior
    {
    }
}