using JobHub.Application.Common.Exceptions;
using JobHub.Application.Features.Auth.Login;
using JobHub.Application.Features.Auth.Models;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JobHub.WebApi.Controllers.Auth;

[AllowAnonymous]
[EnableRateLimiting("AuthStrictPolicy")]
[Route("api/v1/auth")]
public sealed class LoginController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthenticationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(command, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        Response.Cookies.Append(
            AuthCookie.RefreshTokenName,
            result.RefreshToken,
            AuthCookie.CreateRefreshTokenOptions());

        return Ok(result);
    }
}
