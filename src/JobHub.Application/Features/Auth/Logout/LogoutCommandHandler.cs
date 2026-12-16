using JobHub.Application.Common.Interfaces;
using MediatR;

namespace JobHub.Application.Features.Auth.Logout;

public sealed class LogoutCommandHandler(IIdentityService identityService)
    : IRequestHandler<LogoutCommand, Unit>
{
    public async Task<Unit> Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        await identityService.RevokeRefreshTokenAsync(request.RefreshToken, cancellationToken);
        return Unit.Value;
    }
}
