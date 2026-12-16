using JobHub.Application.Features.Interviews.Models;
using JobHub.Application.Features.Interviews.ResendInterviewLink;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Interviews;

[Authorize(Policy = "EmployerOnly")]
[Route("api/v1/employer/applications/{applicationId:guid}/interviews")]
public sealed class ResendInterviewLinkController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("resend")]
    [ProducesResponseType(typeof(InterviewScheduleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<InterviewScheduleResponse>> Resend(
        [FromRoute] Guid applicationId,
        [FromBody] ResendInterviewLinkRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ResendInterviewLinkCommand(
            applicationId,
            request.StartTime,
            request.DurationMins,
            request.Mode,
            request.LocationOrLink,
            request.InterviewerContact);
        return Ok(await Sender.Send(command, cancellationToken));
    }
}
