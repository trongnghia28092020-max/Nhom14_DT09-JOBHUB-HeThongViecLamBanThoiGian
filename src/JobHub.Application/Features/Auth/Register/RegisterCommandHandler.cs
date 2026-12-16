using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Auth.Models;
using MediatR;

namespace JobHub.Application.Features.Auth.Register;

public sealed class RegisterCommandHandler(IIdentityService identityService)
    : IRequestHandler<RegisterCommand, RegisterResponse>
{
    public async Task<RegisterResponse> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var result = await identityService.RegisterAsync(
            new IdentityRegistration(
                request.Email.Trim(),
                request.Password,
                request.FullName.Trim(),
                request.PhoneNumber.Trim(),
                request.AccountType.ToString(),
                request.CompanyName?.Trim(),
                request.TaxCode?.Trim()),
            cancellationToken);

        if (!result.Succeeded)
        {
            throw new ConflictException(string.Join("; ", result.Errors));
        }

        if (result.UserId is not { } userId)
        {
            throw new InvalidOperationException("Identity registration succeeded without returning a user ID.");
        }

        return new RegisterResponse(userId, request.Email.Trim(), request.AccountType.ToString());
    }
}
