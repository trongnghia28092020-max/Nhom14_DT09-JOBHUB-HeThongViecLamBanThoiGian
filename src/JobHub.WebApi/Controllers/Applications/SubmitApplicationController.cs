using JobHub.Application.Features.Applications.Models;
using JobHub.Application.Features.Applications.SubmitApplication;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Applications;

[Authorize(Policy = "StudentOnly")]
[Route("api/v1/jobs")]
public sealed class SubmitApplicationController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("{jobId:guid}/apply")]
    [ProducesResponseType(typeof(ApplicationMutationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Submit(
        [FromRoute] Guid jobId,
        [FromBody] SubmitApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SubmitApplicationCommand(
            jobId,
            request.CvUrl,
            request.AvailableShifts,
            request.IntroductionMessage);
        var result = await Sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
