using Microsoft.AspNetCore.Identity;

namespace JobHub.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public string? CompanyName { get; set; }

    public string? TaxCode { get; set; }
}
