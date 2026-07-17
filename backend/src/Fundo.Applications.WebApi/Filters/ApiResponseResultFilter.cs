using System.Reflection;
using Fundo.Applications.WebApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Fundo.Applications.WebApi.Filters;

/// <summary>
/// Wraps every successful controller response body in the <see cref="ApiResponse{T}"/> envelope,
/// without requiring each action to build it explicitly. Runs after the action (or after
/// [ApiController]'s automatic model-validation short-circuit) but before the response is
/// written, so it sees the final ObjectResult regardless of how it was produced.
/// </summary>
public class ApiResponseResultFilter : IAsyncResultFilter
{
    private static readonly MethodInfo WrapMethod = typeof(ApiResponseResultFilter)
        .GetMethod(nameof(Wrap), BindingFlags.NonPublic | BindingFlags.Static)!;

    public Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult objectResult
            && objectResult.Value is not null
            && !IsAlreadyWrapped(objectResult.Value))
        {
            var statusCode = objectResult.StatusCode ?? StatusCodes.Status200OK;
            var (code, message) = statusCode == StatusCodes.Status201Created
                ? ("CREATED", "Created")
                : ("OK", "OK");

            var wrap = WrapMethod.MakeGenericMethod(objectResult.Value.GetType());
            objectResult.Value = wrap.Invoke(null, new object?[] { objectResult.Value, code, message });
        }

        return next();
    }

    private static bool IsAlreadyWrapped(object value) =>
        value.GetType().IsGenericType && value.GetType().GetGenericTypeDefinition() == typeof(ApiResponse<>);

    private static ApiResponse<T> Wrap<T>(T data, string code, string message) =>
        ApiResponse<T>.Ok(data, message, code);
}
