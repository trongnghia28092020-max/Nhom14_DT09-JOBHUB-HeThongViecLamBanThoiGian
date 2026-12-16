using JobHub.Application.Common.Exceptions;
using JobHub.Application.Features.Auth.Models;
using JobHub.Application.Features.Auth.RefreshToken;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Auth;

[AllowAnonymous]
[Route("api/v1/auth")]
public sealed class RefreshTokenController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthenticationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(AuthCookie.RefreshTokenName, out var refreshToken)
            || string.IsNullOrWhiteSpace(refreshToken))
        {
            Response.Cookies.Delete(
                AuthCookie.RefreshTokenName,
                AuthCookie.CreateRefreshTokenOptions());
            throw new UnauthorizedException("A valid refresh token is required.");
        }

        AuthenticationResponse result;
        try
        {
            result = await Sender.Send(new RefreshTokenCommand(refreshToken), cancellationToken);
        }
        catch (UnauthorizedException)
        {
            Response.Cookies.Delete(
                AuthCookie.RefreshTokenName,
                AuthCookie.CreateRefreshTokenOptions());
            throw;
        }

        Response.Headers.CacheControl = "no-store";
        Response.Cookies.Append(
            AuthCookie.RefreshTokenName,
            result.RefreshToken,
            AuthCookie.CreateRefreshTokenOptions());

        return Ok(result);
    }
}
