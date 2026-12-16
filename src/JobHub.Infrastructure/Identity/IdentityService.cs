using System.Security.Cryptography;
using System.Text;
using JobHub.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using JobHub.Infrastructure.Persistence;

namespace JobHub.Infrastructure.Identity;

internal sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    JwtAccessTokenGenerator tokenGenerator,
    TimeProvider timeProvider) : IIdentityService
{
    private static readonly HashSet<string> RegistrableRoles =
        new(StringComparer.OrdinalIgnoreCase) { "Student", "Employer" };

    public async Task<IdentityOperationResult> RegisterAsync(
        IdentityRegistration registration,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);
        cancellationToken.ThrowIfCancellationRequested();

        var role = registration.Role.Trim();
        if (!RegistrableRoles.Contains(role))
        {
            return IdentityOperationResult.Failure(["Registration is allowed only for Student or Employer accounts."]);
        }

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = registration.Email.Trim(),
            Email = registration.Email.Trim(),
            EmailConfirmed = false,
            FullName = registration.FullName.Trim(),
            PhoneNumber = registration.PhoneNumber.Trim(),
            CompanyName = role.Equals("Employer", StringComparison.OrdinalIgnoreCase)
                ? registration.CompanyName?.Trim()
                : null,
            TaxCode = role.Equals("Employer", StringComparison.OrdinalIgnoreCase)
                ? registration.TaxCode?.Trim()
                : null
        };

        var createResult = await userManager.CreateAsync(user, registration.Password);
        if (!createResult.Succeeded)
        {
            return IdentityOperationResult.Failure(createResult.Errors.Select(error => error.Description));
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            var deleteResult = await userManager.DeleteAsync(user);
            var errors = roleResult.Errors.Select(error => error.Description).ToList();
            if (!deleteResult.Succeeded)
            {
                errors.Add("The newly created user could not be removed after role assignment failed.");
            }

            return IdentityOperationResult.Failure(errors);
        }

        return IdentityOperationResult.Success(user.Id);
    }

    public async Task<IdentityOperationResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return IdentityOperationResult.Failure(["Invalid email or password."]);
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return IdentityOperationResult.Failure(["Invalid email or password, or the account is temporarily locked."]);
        }

        var session = await CreateSessionAsync(user, cancellationToken);
        return IdentityOperationResult.Success(user.Id, session);
    }

    public async Task<IdentityOperationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return IdentityOperationResult.Failure(["The refresh token is invalid or expired."]);
        }

        var now = timeProvider.GetUtcNow();
        var tokenHash = HashToken(refreshToken);
        var storedToken = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            return IdentityOperationResult.Failure(["The refresh token is invalid or expired."]);
        }

        if (storedToken.RevokedAt is not null)
        {
            await RevokeActiveTokensAsync(storedToken.UserId, now, cancellationToken);
            return IdentityOperationResult.Failure(["The refresh token has already been used. Sign in again."]);
        }

        if (!storedToken.IsActive(now))
        {
            storedToken.Revoke(now);
            await dbContext.SaveChangesAsync(cancellationToken);
            return IdentityOperationResult.Failure(["The refresh token is invalid or expired."]);
        }

        var user = await userManager.FindByIdAsync(storedToken.UserId.ToString());
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            storedToken.Revoke(now);
            await dbContext.SaveChangesAsync(cancellationToken);
            return IdentityOperationResult.Failure(["The account is unavailable. Sign in again."]);
        }

        var rawRefreshToken = CreateRefreshToken();
        var replacementHash = HashToken(rawRefreshToken);
        storedToken.Revoke(now, replacementHash);
        dbContext.RefreshTokens.Add(new RefreshToken(
            user.Id,
            replacementHash,
            now,
            now.AddDays(7)));
        await dbContext.SaveChangesAsync(cancellationToken);

        var session = await CreateSessionAsync(user, cancellationToken, rawRefreshToken, saveRefreshToken: false);
        return IdentityOperationResult.Success(user.Id, session);
    }

    public async Task RevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var storedToken = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                token => token.TokenHash == HashToken(refreshToken),
                cancellationToken);
        if (storedToken is null || storedToken.RevokedAt is not null)
        {
            return;
        }

        storedToken.Revoke(timeProvider.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IdentitySession> CreateSessionAsync(
        ApplicationUser user,
        CancellationToken cancellationToken,
        string? existingRefreshToken = null,
        bool saveRefreshToken = true)
    {
        var rawRefreshToken = existingRefreshToken ?? CreateRefreshToken();
        if (saveRefreshToken)
        {
            var now = timeProvider.GetUtcNow();
            dbContext.RefreshTokens.Add(new RefreshToken(
                user.Id,
                HashToken(rawRefreshToken),
                now,
                now.AddDays(7)));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessTokenExpiresAt) = tokenGenerator.Generate(user, roles);
        return new IdentitySession(
            user.Id,
            user.Email ?? string.Empty,
            roles.ToArray(),
            accessToken,
            accessTokenExpiresAt,
            rawRefreshToken);
    }

    private async Task RevokeActiveTokensAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var activeTokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null && token.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke(now);
        }

        if (activeTokens.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static string CreateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
