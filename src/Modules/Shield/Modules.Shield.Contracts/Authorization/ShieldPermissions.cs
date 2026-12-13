using GhaylShield.Framework.Shared.Constants;

namespace GhaylShield.Modules.Shield.Contracts.Authorization;

public static class ShieldPermissions
{
    private const string Resource = "Shield.Records";
    public const string View = "Permissions." + Resource + ".View";
    public const string Manage = "Permissions." + Resource + ".Manage";
    public static IReadOnlyList<GhaylPermission> All { get; } =
    [
        new("View Shield records", ActionConstants.View, Resource),
        new("Manage Shield records", "Manage", Resource)
    ];
}
