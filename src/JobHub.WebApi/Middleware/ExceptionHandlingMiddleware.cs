using System.Data.Common;
using System.Text.Json;
using FluentValidation;
using JobHub.Application.Common.Exceptions;
using JobHub.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobHub.WebApi.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            var problem = CreateProblem(exception, context);
            LogFailure(exception, context, problem.Status ?? StatusCodes.Status500InternalServerError);

            context.Response.Clear();
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await JsonSerializer.SerializeAsync(
                context.Response.Body,
                problem,
                JsonSerializerOptions.Web,
                context.RequestAborted);
        }
    }

    private static ProblemDetails CreateProblem(Exception exception, HttpContext context)
    {
        ProblemDetails problem = exception switch
        {
            ValidationException validationException => CreateValidationProblem(validationException),
            NotFoundException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource not found",
                Detail = exception.Message
            },
            ConflictException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = exception.Message
            },
            UnauthorizedException => new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = exception.Message
            },
            UnprocessableEntityException or DomainException => new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Unprocessable entity",
                Detail = exception.Message
            },
            DbUpdateConcurrencyException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Concurrent update",
                Detail = "The resource was changed by another request. Reload it and try again."
            },
            _ when GetSqlState(exception) is "23505" or "23503" or "40001" =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflict",
                    Detail = "The request conflicts with the current resource state."
                },
            _ when GetSqlState(exception) == "23514" =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable entity",
                    Detail = "The request violates a business constraint."
                },
            ArgumentException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid request",
                Detail = exception.Message
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred",
                Detail = "The server could not complete the request."
            }
        };

        problem.Type ??= $"https://httpstatuses.com/{problem.Status}";
        problem.Extensions["traceId"] = context.TraceIdentifier;
        return problem;
    }

    private static ValidationProblemDetails CreateValidationProblem(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(failure => string.IsNullOrWhiteSpace(failure.PropertyName) ? "request" : failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Type = "https://httpstatuses.com/400"
        };
    }

    private static string? GetSqlState(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
        {
            if (current is DbException databaseException)
            {
                return databaseException.SqlState;
            }
        }

        return null;
    }

    private void LogFailure(Exception exception, HttpContext context, int statusCode)
    {
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                "Unhandled request failure. ErrorType={ErrorType} TraceId={TraceId}",
                exception.GetType().Name,
                context.TraceIdentifier);
            return;
        }

        logger.LogInformation(
            "Request rejected. StatusCode={StatusCode} ErrorType={ErrorType} TraceId={TraceId}",
            statusCode,
            exception.GetType().Name,
            context.TraceIdentifier);
    }
}
