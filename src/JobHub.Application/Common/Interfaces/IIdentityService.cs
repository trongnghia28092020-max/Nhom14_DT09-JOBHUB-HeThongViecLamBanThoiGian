namespace JobHub.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<IdentityOperationResult> RegisterAsync(
        IdentityRegistration registration,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken);

    Task RevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken);
}
