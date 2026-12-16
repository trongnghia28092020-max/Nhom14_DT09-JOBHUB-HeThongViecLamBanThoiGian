using JobHub.Application.Common.Models;
using JobHub.Application.Features.Applications.GetStudentApplications;
using JobHub.Application.Features.Applications.Models;
using JobHub.WebApi.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Applications;

[Authorize(Policy = "StudentOnly")]
[Route("api/v1/student/applications")]
public sealed class GetStudentApplicationsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<StudentApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<StudentApplicationDto>>> Get(
        [FromQuery] GetStudentApplicationsQuery query,
        CancellationToken cancellationToken) =>
        Ok(await Sender.Send(query, cancellationToken));
}
