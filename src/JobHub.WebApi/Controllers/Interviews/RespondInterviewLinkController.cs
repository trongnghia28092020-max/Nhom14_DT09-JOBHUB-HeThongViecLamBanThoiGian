using JobHub.Application.Features.Interviews.Models;
using JobHub.Application.Features.Interviews.RespondInterviewLink;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JobHub.WebApi.Controllers.Interviews;

[AllowAnonymous]
[EnableRateLimiting("InterviewTokenPolicy")]
[Route("api/v1/public/interviews/respond")]
public sealed class RespondInterviewLinkController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("{token}")]
    [ProducesResponseType(typeof(RespondInterviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RespondInterviewResponse>> Respond(
        [FromRoute] string token,
        [FromBody] RespondInterviewRequest request,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var command = new RespondInterviewLinkCommand(
            token,
            request.Decision,
            request.Reason,
            request.ProposedSlots);
        return Ok(await Sender.Send(command, cancellationToken));
    }
}
