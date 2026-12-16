using JobHub.Application.Features.Applications.Models;
using JobHub.Application.Features.Applications.TransitionApplicationStatus;
using JobHub.WebApi.Common;
using JobHub.WebApi.Contracts.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHub.WebApi.Controllers.Applications;

[Authorize(Policy = "EmployerOnly")]
[Route("api/v1/employer/applications")]
public sealed class TransitionApplicationStatusController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPatch("{applicationId:guid}/status")]
    [ProducesResponseType(typeof(ApplicationMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApplicationMutationResponse>> Transition(
        [FromRoute] Guid applicationId,
        [FromBody] TransitionStatusRequest request,
        CancellationToken cancellationToken)
    {
        var command = new TransitionStatusCommand(applicationId, request.TargetStatus, request.Note);
        return Ok(await Sender.Send(command, cancellationToken));
    }
}
