using Domain.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Common.Behaviors
{
    /// <summary>
    /// سلوك التسجيل - Logging Behavior Pipeline
    /// </summary>
    public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
        private readonly ICurrentUserService _currentUserService;

        public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger, ICurrentUserService currentUserService)
        {
            _logger = logger;
            _currentUserService = currentUserService;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var requestName = typeof(TRequest).Name;
            var userId = _currentUserService.UserId?.ToString() ?? "Anonymous";
            var labId = _currentUserService.LabId?.ToString() ?? "N/A";

            _logger.LogInformation("DentalLab SaaS - Request: {RequestName} | User: {UserId} | Lab: {LabId}", 
                requestName, userId, labId);

            var response = await next();

            _logger.LogInformation("DentalLab SaaS - Completed: {RequestName}", requestName);
            return response;
        }
    }
}