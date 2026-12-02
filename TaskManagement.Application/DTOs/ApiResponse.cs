namespace TaskManagement.Application.DTOs;

public sealed record ApiResponse<T>(bool Success, string Message, T? Data)
{
    public static ApiResponse<T> Ok(T? data, string message = "Operation successful") => new(true, message, data);
    public static ApiResponse<T> Fail(string message, T? data = default) => new(false, message, data);
}
