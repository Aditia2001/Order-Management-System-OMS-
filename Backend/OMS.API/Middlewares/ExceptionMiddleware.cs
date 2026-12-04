using Microsoft.EntityFrameworkCore;
using OMS.API.Exceptions;
using OMS.API.Helpers;

namespace OMS.API.Middlewares;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;

    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger)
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
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception)
    {
        int statusCode;
        string message;
        object? errors = null;

        switch (exception)
        {
            case ApiException apiException:

                statusCode = apiException.StatusCode;
                message = apiException.Message;
                errors = apiException.Errors;

                break;

            case DbUpdateConcurrencyException:

                statusCode = StatusCodes.Status409Conflict;
                message = "Data has been modified by another request. Please refresh and try again.";

                break;

            default:

                statusCode = StatusCodes.Status500InternalServerError;
                message = "An unexpected error occurred.";

                break;
        }

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "Unexpected error on {Method} {Path}",
                context.Request.Method,
                context.Request.Path
            );
        }
        else
        {
            _logger.LogWarning(
                "Request failed with status {StatusCode}: {Message}",
                statusCode,
                message
            );
        }

        var response = ApiResponse<object>.Fail(
            message,
            errors,
            context.TraceIdentifier
        );

        context.Response.Clear();

        context.Response.StatusCode = statusCode;

        context.Response.Headers["X-Correlation-ID"] =
            context.TraceIdentifier;

        await context.Response.WriteAsJsonAsync(response);
    }
}