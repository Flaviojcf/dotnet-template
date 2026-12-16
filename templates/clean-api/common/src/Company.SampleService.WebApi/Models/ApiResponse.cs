namespace Company.SampleService.WebApi.Models;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }

    public static ApiResponse<T> FromSuccess(T data)
    {
        return new()
        {
            Success = true,
            Data = data
        };
    }

    public static ApiResponse<T> FromFailure(string message)
    {
        return new()
        {
            Success = false,
            Message = message
        };
    }
}
