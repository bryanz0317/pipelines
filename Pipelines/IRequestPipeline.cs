using System;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// Handler specific pipeline
    /// </summary>
    /// <typeparam name="THandler"></typeparam>
    /// <typeparam name="TRequest"></typeparam>
    /// <typeparam name="TResponse"></typeparam>
    public interface IRequestPipeline<THandler, TRequest, TResponse>
        where THandler : IRequestHandler<TRequest, TResponse>
        where TRequest : class
        where TResponse : class
    {
        Task<TResponse> Execute(TRequest request, THandler handler, Func<TRequest, Task<TResponse>> next);
    }

    /// <summary>
    /// A global pipeline that can be executed for all requests. It operates on object values and
    /// must forward the call to the provided next delegate which also operates on objects.
    /// </summary>
    public interface IRequestPipeline
    {
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, Task<TResponse>> next)
            where TRequest : class
            where TResponse : class;
    }
}