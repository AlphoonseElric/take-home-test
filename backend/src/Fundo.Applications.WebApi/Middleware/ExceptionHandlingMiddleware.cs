using Fundo.Application.Common.Exceptions;
using Fundo.Applications.WebApi.Models;
using Fundo.Domain.Common;
using ValidationException = FluentValidation.ValidationException;

namespace Fundo.Applications.WebApi.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await HandleAsync(context, exception);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var (statusCode, code) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "VALIDATION_ERROR"),
            NotFoundException => (StatusCodes.Status404NotFound, "NOT_FOUND"),
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "AUTHENTICATION_FAILED"),
            ConcurrencyConflictException => (StatusCodes.Status409Conflict, "CONCURRENCY_CONFLICT"),
            DomainException => (StatusCodes.Status400BadRequest, "BUSINESS_RULE_VIOLATION"),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR"),
        };

        var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.ContextItemKey, out var id)
            ? id?.ToString()
            : context.TraceIdentifier;

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception processing {Method} {Path} [{CorrelationId}]",
                context.Request.Method,
                context.Request.Path,
                correlationId);
        }
        else
        {
            _logger.LogWarning(
                "Handled exception ({StatusCode}) processing {Method} {Path}: {Message} [{CorrelationId}]",
                statusCode,
                context.Request.Method,
                context.Request.Path,
                exception.Message,
                correlationId);
        }

        var message = statusCode == StatusCodes.Status500InternalServerError && !_environment.IsDevelopment()
            ? "An unexpected error occurred. Please contact support with the correlation id."
            : exception.Message;

        Dictionary<string, string[]>? errors = null;
        if (exception is ValidationException validationException)
        {
            errors = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }

        var apiResponse = ApiResponse.Error(code, message, correlationId, errors);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(apiResponse);
    }
}
