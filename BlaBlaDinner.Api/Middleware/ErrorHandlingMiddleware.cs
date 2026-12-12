using System.Net;
using System.Text.Json;

namespace BlaBlaDinner.Api.Middleware;

public class ErrorHandlingMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {

            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var code = HttpStatusCode.InternalServerError;
        var result = JsonSerializer.Serialize(new { error = "An error occured while processing your request" });
        context.Response.ContentType = "aplication/json";
        context.Response.StatusCode = (int)code;
        return context.Response.WriteAsync(result);
    }
}
