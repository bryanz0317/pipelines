using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Pipelines
{
    public class Pipeline : IPipeline
    {
        private readonly IRequestPipeline[] _globalPipelines;
        private readonly IServiceProvider _serviceProvider;

        public Pipeline(
            IServiceProvider serviceProvider,
            IEnumerable<IRequestPipeline> globalPipelines)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _globalPipelines = globalPipelines?.ToArray() ?? throw new ArgumentNullException(nameof(globalPipelines));
        }

        public async Task<TResponse> Send<THandler, TRequest, TResponse>(TRequest request)
            where THandler : IRequestHandler<TRequest, TResponse>
            where TRequest : class
            where TResponse : class
        {
            THandler handler = _serviceProvider.GetRequiredService<THandler>();
            Func<TRequest, Task<TResponse>> delgate = handler.Execute;

            IRequestPipeline<THandler, TRequest, TResponse>[] handlerPipelines = _serviceProvider.GetServices<IRequestPipeline<THandler, TRequest, TResponse>>().ToArray();
            if (handlerPipelines.Any())
            {
                delgate = handlerPipelines
                    .Reverse()
                    .Aggregate(delgate, (next, pipeline) => r => pipeline.Execute(r, handler, next));
            }

            if (_globalPipelines.Any())
            {
                delgate = _globalPipelines
                    .Reverse()
                    .Aggregate(delgate, (next, gp) => r => gp.Execute(r, next));
            }

            return await delgate(request).ConfigureAwait(false);
        }
    }
}