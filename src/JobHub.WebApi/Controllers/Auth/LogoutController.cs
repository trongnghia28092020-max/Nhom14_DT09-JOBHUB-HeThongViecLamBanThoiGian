using JobHub.Application.Features.Auth.Logout;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Auth;

[AllowAnonymous]
[Route("api/v1/auth/refresh")]
public sealed class LogoutController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(AuthCookie.RefreshTokenName, out var refreshToken)
            && !string.IsNullOrWhiteSpace(refreshToken))
        {
            await Sender.Send(new LogoutCommand(refreshToken), cancellationToken);
        }

        Response.Headers.CacheControl = "no-store";
        Response.Cookies.Delete(
            AuthCookie.RefreshTokenName,
            AuthCookie.CreateRefreshTokenOptions());
        return NoContent();
    }
}
