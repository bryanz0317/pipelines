using System.Threading.Tasks;

namespace Pipelines
{
    public interface IPipeline
    {
        Task<TResponse> Send<THandler, TRequest, TResponse>(TRequest request)
            where THandler : IRequestHandler<TRequest, TResponse>
            where TRequest : class
            where TResponse : class;
    }
}