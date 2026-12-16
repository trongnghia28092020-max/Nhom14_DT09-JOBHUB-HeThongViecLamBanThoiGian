using JobHub.Application.Features.Interviews.Models;
using JobHub.Application.Features.Interviews.ScheduleInterview;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Interviews;

[Authorize(Policy = "EmployerOnly")]
[Route("api/v1/employer/applications/{applicationId:guid}/interviews")]
public sealed class ScheduleInterviewController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost]
    [ProducesResponseType(typeof(InterviewScheduleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Schedule(
        [FromRoute] Guid applicationId,
        [FromBody] ScheduleInterviewRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ScheduleInterviewCommand(
            applicationId,
            request.StartTime,
            request.DurationMins,
            request.Mode,
            request.LocationOrLink,
            request.InterviewerContact);
        var result = await Sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
