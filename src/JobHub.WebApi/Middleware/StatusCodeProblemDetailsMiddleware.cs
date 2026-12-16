using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Middleware;

public sealed class StatusCodeProblemDetailsMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        var response = context.Response;
        if (response.StatusCode < StatusCodes.Status400BadRequest
            || response.HasStarted
            || response.ContentLength is not null
            || !string.IsNullOrEmpty(response.ContentType))
        {
            return;
        }

        var statusCode = response.StatusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = statusCode switch
            {
                StatusCodes.Status401Unauthorized => "Unauthorized",
                StatusCodes.Status403Forbidden => "Forbidden",
                StatusCodes.Status404NotFound => "Resource not found",
                StatusCodes.Status405MethodNotAllowed => "Method not allowed",
                StatusCodes.Status429TooManyRequests => "Too many requests",
                _ => "Request failed"
            },
            Type = $"https://httpstatuses.com/{statusCode}"
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(
            response.Body,
            problem,
            JsonSerializerOptions.Web,
            context.RequestAborted);
    }
}
