namespace SharedNote.Application.Common;

public sealed class ApiResponse<T>
{
    public T Data { get; init; } = default!;

    public string Message { get; init; } = string.Empty;

    public static ApiResponse<T> Success(
        T data,
        string message)
    {
        return new ApiResponse<T>
        {
            Data = data,
            Message = message
        };
    }
}