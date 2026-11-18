using Domain.Interfaces.Repositories;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Common.Behaviors
{
    /// <summary>
    /// سلوك المعاملة - Transaction Behavior Pipeline
    /// </summary>
    public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public TransactionBehavior(IUnitOfWork unitOfWork)

        {
            _unitOfWork = unitOfWork;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (typeof(TRequest).Name.EndsWith("Command"))
            {
                await _unitOfWork.BeginTransactionAsync();
                try
                {
                    var response = await next();
                    await _unitOfWork.CommitTransactionAsync();
                    return response;
                }
                catch
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    throw;
                }
            }
            return await next();
        }
    }
}