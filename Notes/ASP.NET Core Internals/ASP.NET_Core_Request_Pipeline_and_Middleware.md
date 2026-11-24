# Request Pipeline and Middleware in ASP.NET Core

## Remember This

**Analogy:** Think of airport security. You pass through passport control, then the bag scan, then the gate. The response travels back through earlier middleware as the pipeline unwinds. If a middleware rejects the request or returns a response without calling the next middleware, later components do not run.

**One-line answer:** The ASP.NET Core request pipeline is a sequence of middleware registered in a specific order. Middleware can process the request before calling the next component and process the response afterward. A component can also short-circuit the pipeline.

## 1. What Happens When a Request Arrives?

1. A client sends an HTTP request.
2. Kestrel receives the request, possibly behind a reverse proxy or load balancer.
3. The request passes through middleware in registration order.
4. Routing selects an endpoint when routing middleware is configured.
5. Authentication, authorization, and other middleware run in the configured order.
6. The selected endpoint executes if the pipeline reaches it.
7. The response unwinds through the middleware in reverse order.

Middleware can run code **before** and **after** calling the next middleware. If a component does not call `next`, later middleware and the endpoint do not run.

## 2. `Use`, `Run`, `Map`, `MapWhen`, and `UseWhen`

- `app.Use(...)`: can do work and call the next middleware.
- `app.Run(...)`: adds terminal middleware; it does not call the next component.
- `app.Map(...)`: creates a branch based on a path prefix.
- `app.MapWhen(...)`: creates a branch when a predicate is true.
- `app.UseWhen(...)`: creates a conditional branch that can rejoin the main pipeline if the branch continues.

### Example

```csharp
app.Use(async (context, next) =>
{
    var startedAt = Stopwatch.GetTimestamp();

    await next(context);

    var elapsed = Stopwatch.GetElapsedTime(startedAt);
    Console.WriteLine(
        $"{context.Request.Method} {context.Request.Path} took {elapsed.TotalMilliseconds} ms");
});

app.Map("/admin", adminApp =>
{
    adminApp.Run(async context =>
    {
        await context.Response.WriteAsync("Admin branch");
    });
});
```

The timing middleware runs before and after the downstream pipeline. The `/admin` branch ends the request in this example.

**Version note:** `Stopwatch.GetElapsedTime()` is available from .NET 7 onward. For older targets such as ASP.NET Core 3.1, use `Stopwatch` with `Stop()` and `Elapsed`, or calculate elapsed time using timestamp values.

## 3. Creating Custom Middleware

Custom middleware is useful for cross-cutting concerns such as request logging, correlation IDs, timing, and selected request checks.

```csharp
public sealed class RequestIdMiddleware
{
    private readonly RequestDelegate _next;

    public RequestIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = Guid.NewGuid().ToString("N");

        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Request-Id"] = requestId;
            return Task.CompletedTask;
        });

        await _next(context);
    }
}
```

Register it in `Program.cs`:

```csharp
app.UseMiddleware<RequestIdMiddleware>();
```

`OnStarting` sets the header just before the response headers are sent. In a production application, consider reusing a trusted trace or correlation ID instead of generating an unrelated ID for every request. Do not expose sensitive information in response headers.

## 4. Scoped Dependencies in Middleware

Conventional middleware registered with `app.UseMiddleware<T>()` is normally created once for the application's lifetime. Avoid injecting scoped services into its constructor.

Inject a scoped service into `InvokeAsync` instead:

```csharp
public sealed class AuditMiddleware
{
    private readonly RequestDelegate _next;

    public AuditMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        IAuditService auditService)
    {
        await auditService.RecordRequestAsync(
            context.Request.Path,
            context.RequestAborted);

        await _next(context);
    }
}
```

The framework resolves the method-injected service from the current request scope.

**Important qualification:** Middleware implementing `IMiddleware` is activated through DI. Constructor injection can be used when the middleware is registered with an appropriate lifetime, such as scoped.

## 5. Middleware Ordering

There is no single ordering that fits every application. A common arrangement is:

```csharp
app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("FrontendPolicy");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok("Healthy"));
```

The example assumes the relevant services and policies have been configured. The parameterless `UseExceptionHandler()` requires appropriate exception-handler configuration for the target ASP.NET Core version.

Static files, response compression, rate limiting, antiforgery, output caching, and other middleware may also be required. Their placement depends on the application's requirements and framework version.

### Ordering principles

- **Exception handling:** Place it early enough to catch exceptions from downstream middleware and endpoint execution.
- **Authentication before authorization:** Authentication establishes the user identity; authorization evaluates access.
- **CORS:** Place it so CORS policies apply to endpoints and preflight requests.
- **Routing:** Middleware that needs endpoint metadata should run after `UseRouting()` when routing is configured explicitly.
- **Framework-specific ordering:** Follow the documented ordering for your target .NET version and the middleware you use.

## 6. Middleware and Endpoint Execution

Middleware surrounds the request pipeline. An endpoint is the selected destination that handles the request, such as a controller action or Minimal API handler.

Middleware can execute before and after endpoint execution if it calls the next component and the downstream pipeline returns. If middleware short-circuits, the endpoint may never execute.

### Exception-handling behavior

Exception-handling middleware can catch exceptions thrown by downstream middleware or endpoints. It generally cannot catch exceptions thrown earlier in the pipeline before it runs.

Once the response has started, the server may have already sent headers or body content. Exception handling may then be unable to replace the response with a new error response.

## 7. Common Mistakes

- Forgetting to call `next`, unintentionally preventing later middleware from running.
- Calling `next` more than once.
- Writing to the response after it has started.
- Registering authentication after authorization.
- Placing exception handling too late.
- Injecting scoped services into a conventional middleware constructor.
- Logging sensitive headers, access tokens, or personal data.
- Assuming every request reaches an endpoint; middleware can short-circuit.
- Assuming all middleware should be registered in one universal order without considering framework version and application requirements.

## 8. Try It (15 Minutes)

1. Add the timing middleware and call an endpoint. Check the console output.
2. Temporarily remove the `await next(...)` call. Observe that downstream middleware and the endpoint no longer execute.
3. Add a secured endpoint and compare correct authentication/authorization ordering with an incorrect ordering. Observe how the authenticated user and authorization decision differ.
4. Add a custom middleware that sets a response header and verify it in the browser's network tools or an HTTP client.

## 9. Interview Questions

### Q1. What is middleware?

A component in the HTTP request pipeline. It can inspect or modify the request, call the next component, and inspect or modify the response as control returns.

### Q2. Why does middleware order matter?

Middleware runs in registration order on the way in and in reverse order as the response unwinds. For example, authentication should run before authorization, and exception handling should be early enough to cover downstream components.

### Q3. What is the difference between `Use`, `Run`, and `Map`?

`Use` can call the next middleware, `Run` adds terminal middleware, and `Map` branches the pipeline based on a path prefix.

### Q4. What is short-circuiting?

A middleware returns a response without calling the next component. Static-file middleware can short-circuit when it serves a matching file.

### Q5. How do you use scoped services in middleware?

For conventional middleware, inject the scoped service into `InvokeAsync`. With `IMiddleware`, constructor injection can be used when the middleware's DI lifetime is configured appropriately.

### Q6. What is the difference between middleware and MVC filters?

Middleware runs in the HTTP pipeline and is not specific to MVC. MVC filters run inside the MVC action-invocation pipeline and can access MVC-specific context such as action arguments and model state.

### Q7. Can middleware execute after the endpoint?

Yes. Middleware that calls the next component can run additional code after the downstream pipeline—including the endpoint—returns.

### Q8. Can exception middleware catch every exception?

No. It can handle exceptions from downstream components, but it cannot catch exceptions that occur before it runs. If the response has already started, it may be too late to replace it with an error response.

### Q9. Why should conventional middleware avoid constructor-injected scoped services?

Conventional middleware is normally created once for the application's lifetime, while a scoped service is tied to a scope such as an HTTP request. Inject scoped services into `InvokeAsync`, or use `IMiddleware` with an appropriate DI lifetime.

### Q10. What is the purpose of `HttpContext.RequestAborted`?

It is a cancellation token that signals when the client connection has been aborted or the request is being cancelled. Pass it to supported asynchronous operations when appropriate.

## 10. Quick Revision

| Concept | Remember |
|---|---|
| Request pipeline | Ordered chain of middleware components |
| Inbound order | Middleware runs in registration order |
| Outbound order | Code after `next` runs as downstream processing returns |
| `Use` | Can continue to the next component |
| `Run` | Terminal middleware |
| `Map` | Branches by path prefix |
| `MapWhen` | Branches based on a predicate |
| `UseWhen` | Conditional branch that can rejoin the main pipeline |
| Short-circuit | A component returns without calling `next` |
| Authentication | Establishes the user identity |
| Authorization | Evaluates whether access is allowed |
| Conventional middleware | Usually created once; avoid constructor-injected scoped services |
| `IMiddleware` | Activated through DI; lifetime controls construction |
| Exception handler | Place early to handle downstream exceptions |
| MVC filters | Run inside the MVC action pipeline |

## Final Interview Summary

**ASP.NET Core middleware forms an ordered request pipeline. Each component can inspect or modify the request, call the next component, and process the response as the pipeline unwinds. Middleware order determines behavior, and components can short-circuit the request. Understand `Use`, `Run`, and `Map`, configure authentication and authorization correctly, and handle scoped dependencies and exceptions according to middleware lifetime and pipeline order.**
