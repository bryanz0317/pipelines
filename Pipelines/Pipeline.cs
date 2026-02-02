using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    public class Pipeline : IPipeline
    {
        private readonly IServiceProvider _serviceProvider;

        public Pipeline(
            IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        public async Task<TResponse> Execute<THandler, TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, TResponse>
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();

            Func<TRequest, CancellationToken, Task<TResponse>> handleDelegate = WrapPipeline<THandler, TRequest, TResponse>(handler, request, cancellationToken);

            return await handleDelegate(request, cancellationToken).ConfigureAwait(false);
        }

        private Func<TRequest, CancellationToken, Task<TResponse>> WrapPipeline<THandler, TRequest, TResponse>(THandler handler, TRequest request, CancellationToken cancellationToken = default)
            where THandler : IHandler<TRequest, TResponse>
        {
            Func<TRequest, CancellationToken, Task<TResponse>> handleDelegate = handler.Handle;

            IEnumerable<IBehavior<THandler>> handlerBehavior = _serviceProvider.GetServices<IBehavior<THandler>>();
            if (handlerBehavior.Any())
            {
                handleDelegate = handlerBehavior
                    .Reverse()
                    .Aggregate(handleDelegate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            IEnumerable<IBehavior> globalPipelines = _serviceProvider.GetServices<IBehavior>();
            if (globalPipelines.Any())
            {
                handleDelegate = globalPipelines
                    .Reverse()
                    .Aggregate(handleDelegate, (next, gp) => (r, ct) => gp.Execute(r, next, ct));
            }

            return handleDelegate;
        }
    }
}