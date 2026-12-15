using LandingPages.Domain.Common.Result;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LandingPages.Application.Behaviors
{
    public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
        where TResponse : Result
    {
        private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

        public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            var requestName = typeof(TRequest).Name;

            _logger.LogInformation("Iniciando solicitud {RequestName}", requestName);

            var result = await next();

            if (result.IsFailure)
                // Un error de negocio (validación, 404, permisos) no es un fallo del sistema: Warning.
                _logger.LogWarning(
                    "Solicitud {RequestName} finalizada con error. Código: {ErrorCode}. Descripción: {ErrorDescription}",
                    requestName, result.Error.Code, result.Error.Description);
            else
                _logger.LogInformation("Solicitud {RequestName} finalizada correctamente", requestName);

            return result;
        }
    }
}
