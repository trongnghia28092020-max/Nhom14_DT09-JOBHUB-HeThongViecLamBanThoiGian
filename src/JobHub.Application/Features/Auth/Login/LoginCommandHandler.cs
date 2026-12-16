using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Auth.Models;
using MediatR;

namespace JobHub.Application.Features.Auth.Login;

public sealed class LoginCommandHandler(IIdentityService identityService)
    : IRequestHandler<LoginCommand, AuthenticationResponse>
{
    public async Task<AuthenticationResponse> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var result = await identityService.LoginAsync(
            request.Email.Trim(),
            request.Password,
            cancellationToken);

        if (!result.Succeeded)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        return ToResponse(result.Session);
    }

    internal static AuthenticationResponse ToResponse(IdentitySession? session)
    {
        if (session is null)
        {
            throw new InvalidOperationException("Identity operation succeeded without returning a session.");
        }

        return new AuthenticationResponse(
            session.UserId,
            session.Email,
            session.Roles,
            session.AccessToken,
            session.AccessTokenExpiresAt,
            session.RefreshToken);
    }
}
