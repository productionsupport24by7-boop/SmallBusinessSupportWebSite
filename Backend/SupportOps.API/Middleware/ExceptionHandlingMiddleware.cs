using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text.Json;

namespace SupportOps.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ArgumentException exception)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.BadRequest,
                "Invalid request",
                exception.Message,
                exception);
        }
        catch (KeyNotFoundException exception)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.NotFound,
                "Resource not found",
                "The requested resource was not found.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.Forbidden,
                "Forbidden",
                "You are not authorized to perform this action.",
                exception);
        }
        catch (Exception exception)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred",
                "The request could not be completed.",
                exception);
        }
    }

    private async Task WriteProblemAsync(
        HttpContext context,
        HttpStatusCode statusCode,
        string title,
        string detail,
        Exception exception)
    {
        _logger.LogError(
            exception,
            "Request failed with status {StatusCode}",
            (int)statusCode);

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = _environment.IsDevelopment() &&
                     statusCode == HttpStatusCode.InternalServerError
                ? exception.Message
                : detail,
            Instance = context.Request.Path
        };

        problem.Extensions["correlationId"] =
            context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();

        context.Response.StatusCode = problem.Status.Value;
        context.Response.ContentType = "application/problem+json";
        var responseBody = JsonSerializer.Serialize(problem, JsonSerializerOptions.Web);
        await context.Response.WriteAsync(responseBody, context.RequestAborted);
    }
}
