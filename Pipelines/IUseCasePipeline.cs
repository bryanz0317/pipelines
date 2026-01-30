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
    public interface IUseCasePipeline<THandler, TRequest, TResponse>
        where THandler : IUseCase<TRequest, TResponse>
        where TRequest : class
        where TResponse : class
    {
        Task<TResponse> Execute(TRequest request, THandler handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default);
    }
}