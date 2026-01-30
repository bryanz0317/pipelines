using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    /// <summary>
    /// A global pipeline that can be executed for all requests. It operates on object values and
    /// must forward the call to the provided next delegate which also operates on objects.
    /// </summary>
    public interface IGlobalPipeline
    {
        Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            where TRequest : class
            where TResponse : class;
    }
}