using JobHub.Application.Features.Jobs.Models;
using JobHub.Application.Features.Jobs.ReviewJob;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Jobs;

[Authorize(Policy = "AdminOnly")]
[Route("api/v1/admin/jobs")]
public sealed class ReviewJobController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPatch("{jobId:guid}/review")]
    [ProducesResponseType(typeof(JobMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<JobMutationResponse>> Review(
        [FromRoute] Guid jobId,
        [FromBody] ReviewJobRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReviewJobCommand(jobId, request.Action, request.RejectReason);
        return Ok(await Sender.Send(command, cancellationToken));
    }
}
