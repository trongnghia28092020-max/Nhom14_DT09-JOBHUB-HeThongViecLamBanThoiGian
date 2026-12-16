using MediatR;
using Microsoft.Extensions.Logging;

namespace JobHub.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        logger.LogDebug("Handling MediatR request {RequestType}", typeof(TRequest).Name);
        var response = await next(cancellationToken);
        logger.LogDebug("Handled MediatR request {RequestType}", typeof(TRequest).Name);
        return response;
    }
}
