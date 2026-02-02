using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Handler specific pipeline
    /// </summary>
    /// <typeparam name="THandler"></typeparam>
    /// <typeparam name="TRequest"></typeparam>
    /// <typeparam name="TResponse"></typeparam>
    public interface IHandlerPipeline<THandler, TRequest, TResponse>
        where THandler : IHandler<TRequest, TResponse>
    {
        Task<TResponse> Execute(TRequest request, THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }
}