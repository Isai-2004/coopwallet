namespace CoopWallet.Api.Common;

/// <summary>Formato JSON estandarizado para todas las respuestas de la API.</summary>
public record ApiResponse<T>(bool Success, T? Data, string? Message = null, IDictionary<string, string[]>? Errors = null)
{
    public static ApiResponse<T> Ok(T data, string? message = null) => new(true, data, message);
}

public static class ApiResponse
{
    public static ApiResponse<object> Fail(string message, IDictionary<string, string[]>? errors = null) => new(false, null, message, errors);
    public static ApiResponse<object> Ok(string message) => new(true, null, message);
}
