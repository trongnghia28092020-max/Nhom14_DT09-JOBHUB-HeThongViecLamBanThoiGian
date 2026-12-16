using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.GetEmployerJobs;
using JobHub.Application.Features.Jobs.Models;
using JobHub.WebApi.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Jobs;

[Authorize(Policy = "EmployerOnly")]
[Route("api/v1/employer/jobs")]
public sealed class GetEmployerJobsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<JobSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<JobSummaryDto>>> Get(
        [FromQuery] GetEmployerJobsQuery query,
        CancellationToken cancellationToken) =>
        Ok(await Sender.Send(query, cancellationToken));
}
