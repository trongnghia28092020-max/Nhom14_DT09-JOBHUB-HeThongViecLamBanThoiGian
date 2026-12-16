using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.GetPublicJobs;
using JobHub.Application.Features.Jobs.Models;
using JobHub.WebApi.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Jobs;

[AllowAnonymous]
[Route("api/v1/jobs")]
public sealed class GetPublicJobsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<JobSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<JobSummaryDto>>> Get(
        [FromQuery] GetPublicJobsQuery query,
        CancellationToken cancellationToken) =>
        Ok(await Sender.Send(query, cancellationToken));
}
