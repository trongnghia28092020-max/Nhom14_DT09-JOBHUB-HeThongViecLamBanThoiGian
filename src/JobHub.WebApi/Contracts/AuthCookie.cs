namespace JobHub.WebApi.Contracts;

public static class AuthCookie
{
    public const string RefreshTokenName = "jobhub_refresh";
    public const string RefreshTokenPath = "/api/v1/auth/refresh";
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    public static CookieOptions CreateRefreshTokenOptions() =>
        new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenPath,
            MaxAge = RefreshTokenLifetime
        };
}
