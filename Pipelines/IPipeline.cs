using System.Threading;
using System.Threading.Tasks;

namespace Pipelines
{
    public interface IPipeline
    {
        Task<TResponse> Execute<THandler, TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
            where THandler : class, IUseCase<TRequest, TResponse>
            where TRequest : class
            where TResponse : class;
    }
}