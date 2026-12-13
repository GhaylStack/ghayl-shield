using Microsoft.AspNetCore.Identity;

namespace GhaylShield.Modules.Identity.Domain;

[GhaylShield.Framework.Core.StoredName("FshRoleClaim")]
public class GhaylRoleClaim : IdentityRoleClaim<string>
{
    public string? CreatedBy { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}