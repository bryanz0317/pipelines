using Microsoft.Extensions.DependencyInjection;
using System;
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

            Func<TRequest, CancellationToken, Task<TResponse>> handleDelegate = handler.Handle;

            IBehavior<THandler>[] handlerBehavior = _serviceProvider.GetServices<IBehavior<THandler>>().ToArray();
            if (handlerBehavior.Any())
            {
                handleDelegate = handlerBehavior
                    .Reverse()
                    .Aggregate(handleDelegate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            IHandlerPipeline<THandler, TRequest, TResponse>[] handlerPipelines = _serviceProvider.GetServices<IHandlerPipeline<THandler, TRequest, TResponse>>().ToArray();
            if (handlerPipelines.Any())
            {
                handleDelegate = handlerPipelines
                    .Reverse()
                    .Aggregate(handleDelegate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            IGlobalPipeline[] globalPipelines = _serviceProvider.GetServices<IGlobalPipeline>().ToArray();
            if (globalPipelines.Any())
            {
                handleDelegate = globalPipelines
                    .Reverse()
                    .Aggregate(handleDelegate, (next, gp) => (r, ct) => gp.Execute(r, next, ct));
            }

            return await handleDelegate(request, cancellationToken).ConfigureAwait(false);
        }
    }
}