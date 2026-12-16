using JobHub.Application.Features.Interviews.Models;
using JobHub.Application.Features.Interviews.VerifyInterviewToken;
using JobHub.WebApi.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JobHub.WebApi.Controllers.Interviews;

[AllowAnonymous]
[EnableRateLimiting("InterviewTokenPolicy")]
[Route("api/v1/public/interviews/verify")]
public sealed class VerifyInterviewTokenController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("{token}")]
    [ProducesResponseType(typeof(VerifyInterviewTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<VerifyInterviewTokenResponse>> Verify(
        [FromRoute] string token,
        CancellationToken cancellationToken)
    {
        var query = new VerifyInterviewTokenQuery(token);
        Response.Headers.CacheControl = "no-store";
        return Ok(await Sender.Send(query, cancellationToken));
    }
}
