using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Auth.Login;
using JobHub.Application.Features.Auth.Models;
using MediatR;

namespace JobHub.Application.Features.Auth.RefreshToken;

public sealed class RefreshTokenCommandHandler(IIdentityService identityService)
    : IRequestHandler<RefreshTokenCommand, AuthenticationResponse>
{
    public async Task<AuthenticationResponse> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var result = await identityService.RefreshAsync(request.RefreshToken, cancellationToken);
        if (!result.Succeeded)
        {
            throw new UnauthorizedException("The refresh token is invalid or expired.");
        }

        return LoginCommandHandler.ToResponse(result.Session);
    }
}
