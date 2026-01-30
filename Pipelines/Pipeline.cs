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
        private readonly IGlobalPipeline[] _globalPipelines;
        private readonly IServiceProvider _serviceProvider;

        public Pipeline(
            IServiceProvider serviceProvider,
            IEnumerable<IGlobalPipeline> globalPipelines)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _globalPipelines = globalPipelines?.ToArray() ?? throw new ArgumentNullException(nameof(globalPipelines));
        }

        public async Task<TResponse> Execute<THandler, TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : class, IUseCase<TRequest, TResponse>
            where TRequest : class
            where TResponse : class
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();
            Func<TRequest, CancellationToken, Task<TResponse>> delgate = handler.Execute;

            IBehavior<THandler>[] handlerBehavior = _serviceProvider.GetServices<IBehavior<THandler>>().ToArray();
            if (handlerBehavior.Any())
            {
                delgate = handlerBehavior
                    .Reverse()
                    .Aggregate(delgate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            IUseCasePipeline<THandler, TRequest, TResponse>[] handlerPipelines = _serviceProvider.GetServices<IUseCasePipeline<THandler, TRequest, TResponse>>().ToArray();
            if (handlerPipelines.Any())
            {
                delgate = handlerPipelines
                    .Reverse()
                    .Aggregate(delgate, (next, pipeline) => (r, ct) => pipeline.Execute(r, handler, next, ct));
            }

            if (_globalPipelines.Any())
            {
                delgate = _globalPipelines
                    .Reverse()
                    .Aggregate(delgate, (next, gp) => (r, ct) => gp.Execute(r, next, ct));
            }

            return await delgate(request, cancellationToken).ConfigureAwait(false);
        }
    }
}