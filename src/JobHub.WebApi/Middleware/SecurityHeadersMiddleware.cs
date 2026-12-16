namespace JobHub.WebApi.Middleware;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers["Content-Security-Policy"] =
            "default-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; "
            + "object-src 'none'; connect-src 'self'; img-src 'self' data:; "
            + "style-src 'self'; script-src 'self';";

        await next(context);
    }
}
