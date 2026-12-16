using JobHub.Application.Common.Models;
using JobHub.Application.Features.Applications.GetJobApplications;
using JobHub.Application.Features.Applications.Models;
using JobHub.WebApi.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Applications;

[Authorize(Policy = "EmployerOnly")]
[Route("api/v1/employer/jobs")]
public sealed class GetJobApplicationsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("{jobId:guid}/applications")]
    [ProducesResponseType(typeof(PagedResponse<ApplicationSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<ApplicationSummaryDto>>> Get(
        [FromRoute] Guid jobId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetJobApplicationsQuery(jobId, page, pageSize);
        return Ok(await Sender.Send(query, cancellationToken));
    }
}
