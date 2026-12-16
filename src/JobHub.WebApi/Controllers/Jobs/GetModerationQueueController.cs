using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.GetModerationQueue;
using JobHub.Application.Features.Jobs.Models;
using JobHub.WebApi.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Jobs;

[Authorize(Policy = "AdminOnly")]
[Route("api/v1/admin/jobs")]
public sealed class GetModerationQueueController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("queue")]
    [ProducesResponseType(typeof(PagedResponse<JobSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<JobSummaryDto>>> Get(
        [FromQuery] GetModerationQueueQuery query,
        CancellationToken cancellationToken) =>
        Ok(await Sender.Send(query, cancellationToken));
}
