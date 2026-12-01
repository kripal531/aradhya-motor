using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AradhyaMotor.Api.Infrastructure;

/// <summary>Thrown by services; converted to a ProblemDetails response with the given status code.</summary>
public class AppException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static AppException NotFound(string what = "Resource") => new(StatusCodes.Status404NotFound, $"{what} not found.");
    public static AppException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    public static AppException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}

/// <summary>
/// Centralised exception handling. Every error leaves the API as RFC 7807 ProblemDetails JSON,
/// and unexpected exceptions never leak stack traces or internal messages.
/// </summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        int status;
        string title;
        if (ex is AppException app)
        {
            status = app.StatusCode;
            title = app.Message;
        }
        else if (ex is BadHttpRequestException bad)
        {
            status = bad.StatusCode;
            title = "Invalid request.";
        }
        else
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", http.Request.Method, http.Request.Path);
            status = StatusCodes.Status500InternalServerError;
            title = "Something went wrong. Please try again.";
        }

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = new ProblemDetails { Status = status, Title = title }
        });
    }
}
