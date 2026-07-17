using System.Text.Json.Serialization;

namespace Fundo.Applications.WebApi.Models;

public class ApiResponse<T>
{
    public string Code { get; init; } = default!;

    public string Message { get; init; } = default!;

    public T? Data { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CorrelationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string[]>? Errors { get; init; }

    public static ApiResponse<T> Ok(T data, string message = "OK", string code = "OK") =>
        new() { Code = code, Message = message, Data = data };
}

public static class ApiResponse
{
    public static ApiResponse<object?> Error(
        string code,
        string message,
        string? correlationId,
        Dictionary<string, string[]>? errors = null) =>
        new() { Code = code, Message = message, Data = null, CorrelationId = correlationId, Errors = errors };
}
