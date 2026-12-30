using ezybuy.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace EzyBuy.Tests.Middleware;

public class ExceptionMiddlewareTests
{
    private static async Task<(int Status, string Body)> Run(RequestDelegate next)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await new ExceptionMiddleware(next, NullLogger<ExceptionMiddleware>.Instance).InvokeAsync(context);

        context.Response.Body.Position = 0;
        return (context.Response.StatusCode, await new StreamReader(context.Response.Body).ReadToEndAsync());
    }

    [Fact]
    public async Task ReturnsA500_WithoutLeakingTheError()
    {
        var (status, body) = await Run(_ => throw new InvalidOperationException("secret detail"));

        Assert.Equal(500, status);
        Assert.Contains("Internal server error", body);
        Assert.DoesNotContain("secret detail", body);
    }

    [Fact]
    public async Task LeavesSuccessfulResponsesAlone()
    {
        var (status, body) = await Run(context => context.Response.WriteAsync("fine"));

        Assert.Equal(200, status);
        Assert.Equal("fine", body);
    }
}
