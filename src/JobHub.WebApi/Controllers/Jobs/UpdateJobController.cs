using JobHub.Application.Features.Jobs.Models;
using JobHub.Application.Features.Jobs.UpdateJob;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Jobs;

[Authorize(Policy = "EmployerOnly")]
[Route("api/v1/employer/jobs")]
public sealed class UpdateJobController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPut("{jobId:guid}")]
    [ProducesResponseType(typeof(JobMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobMutationResponse>> Update(
        [FromRoute] Guid jobId,
        [FromBody] UpdateJobRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateJobCommand(
            jobId,
            request.Title,
            request.Description,
            request.ShiftType,
            request.SalaryMin,
            request.SalaryMax,
            request.WorkLocation,
            request.Headcount,
            request.ExpireDate,
            request.SubmitForReview);

        return Ok(await Sender.Send(command, cancellationToken));
    }
}
