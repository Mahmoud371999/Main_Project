namespace EPassportReader.Application.DTOs;

/// <summary>Envelope wrapping every API response so success and error shapes are consistent across endpoints.</summary>
public class ApiResponse<T>
{
    /// <summary>True if the request succeeded; false if <see cref="Error"/> is populated.</summary>
    public required bool Success { get; init; }

    public T? Data { get; init; }

    public ApiErrorDto? Error { get; init; }

    public static ApiResponse<T> Ok(T data) => new() { Success = true, Data = data, Error = null };

    public static ApiResponse<T> Fail(ApiErrorDto error) => new() { Success = false, Data = default, Error = error };
}

/// <summary>A stable, API-facing error code plus a human-readable message. See <see cref="EPassportReader.Domain.Exceptions"/> for the codes this can carry.</summary>
public class ApiErrorDto
{
    public required string Code { get; init; }

    public required string Message { get; init; }
}
