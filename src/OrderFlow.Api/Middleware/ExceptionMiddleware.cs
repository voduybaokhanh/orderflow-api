namespace OrderFlow.Api.Middleware;

// Một chỗ duy nhất đổi exception thành response: client chỉ thấy mã lỗi + message an toàn,
// stack trace chỉ nằm trong log.
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> log)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (AppException ex)
        {
            log.LogWarning("request.rejected code={Code} status={Status} path={Path} traceId={TraceId} reason={Reason}",
                ex.Code, ex.StatusCode, ctx.Request.Path, ctx.TraceIdentifier, ex.Message);
            await Write(ctx, ex.StatusCode, ex.Code, ex.Message);
        }
        catch (Exception ex) when (!ctx.RequestAborted.IsCancellationRequested)
        {
            log.LogError(ex, "request.failed path={Path} method={Method} traceId={TraceId}",
                ctx.Request.Path, ctx.Request.Method, ctx.TraceIdentifier);
            await Write(ctx, StatusCodes.Status500InternalServerError, "internal_error",
                "Unexpected error. Quote the traceId when reporting.");
        }
    }

    private static Task Write(HttpContext ctx, int status, string code, string detail)
    {
        ctx.Response.StatusCode = status;
        return Results.Problem(
            statusCode: status, title: code, detail: detail,
            extensions: new Dictionary<string, object?> { ["traceId"] = ctx.TraceIdentifier }
        ).ExecuteAsync(ctx);
    }
}
