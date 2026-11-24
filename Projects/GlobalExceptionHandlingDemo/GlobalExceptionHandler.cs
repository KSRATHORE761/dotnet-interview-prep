using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        // 1. Log diagnostic details on the server (includes stack trace & message)
        logger.LogError(
            exception,
            "Unhandled exception while processing request {TraceIdentifier}",
            context.TraceIdentifier);

        // Do not attempt to write a response if headers have already been sent           
        if (context.Response.HasStarted)
        {
            return false;
        }
        var status = StatusCodes.Status500InternalServerError;
        var title = "An unexpected error occurred";

        context.Response.StatusCode = status;

        // 2. Build clean ProblemDetails response for the client
        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Instance = context.Request.Path
        };
        // Include traceId so support/developers can match client requests to server logs
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        var written = await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = problemDetails
            }
        );
        if (!written)
        {
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        }

        return true; // true = handled, stop looking for other handlers
    }
}