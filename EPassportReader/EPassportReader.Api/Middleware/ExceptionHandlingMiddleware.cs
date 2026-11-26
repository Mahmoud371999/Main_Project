using EPassportReader.Application.DTOs;
using EPassportReader.Domain.Exceptions;

namespace EPassportReader.Api.Middleware;


public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected; there is no one to write a response to.
        }
        catch (EPassportReaderException ex)
        {
            await WriteErrorAsync(context, MapStatusCode(ex), ex.ErrorCode, ex.Message, ex);
        }
        catch (Exception ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "UNKNOWN_ERROR",
                "An unexpected error occurred.", ex);
        }
    }

    private static int MapStatusCode(EPassportReaderException ex) => ex switch
    {
        InvalidMrzException => StatusCodes.Status400BadRequest,
        InvalidReaderSettingsException => StatusCodes.Status400BadRequest,
        ReaderBusyException => StatusCodes.Status409Conflict,
        ReaderNotConnectedException => StatusCodes.Status503ServiceUnavailable,
        PassportNotDetectedException => StatusCodes.Status404NotFound,
        PhotoNotAvailableException => StatusCodes.Status404NotFound,
        PassportDataNotAvailableException => StatusCodes.Status404NotFound,
        OcrReadException => StatusCodes.Status422UnprocessableEntity,
        SmartCardOperationException => StatusCodes.Status500InternalServerError,
        _ => StatusCodes.Status500InternalServerError
    };

    private async Task WriteErrorAsync(HttpContext context, int statusCode, string code, string message, Exception ex)
    {
        _logger.LogError(ex, "Request failed with error code {ErrorCode}", code);

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var errorResponse = ApiResponse<object>.Fail(new ApiErrorDto { Code = code, Message = message });

        await context.Response.WriteAsJsonAsync(errorResponse);
    }
}
