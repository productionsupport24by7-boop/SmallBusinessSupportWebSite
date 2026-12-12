using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using SupportOps.API.Middleware;

namespace SupportOps.Tests;

public sealed class Sprint1MiddlewareTests
{
    [Fact]
    public async Task CorrelationMiddleware_UsesAndReturnsCorrelationId()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "test-correlation-id";
        var middleware = new CorrelationIdMiddleware(
            httpContext =>
            {
                httpContext.Response.StatusCode = StatusCodes.Status204NoContent;
                return Task.CompletedTask;
            },
            NullLogger<CorrelationIdMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(
            "test-correlation-id",
            context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
        Assert.Equal("test-correlation-id", context.TraceIdentifier);
    }

    [Fact]
    public async Task ExceptionMiddleware_ReturnsProblemDetailsForArgumentException()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();

        var environment = new TestHostEnvironment();
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new ArgumentException("Invalid test value."),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            environment);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Contains("application/problem+json", context.Response.ContentType);
        Assert.Contains("Invalid test value.", body);
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "SupportOps.Tests";
        public string WebRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
        public string ContentRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
