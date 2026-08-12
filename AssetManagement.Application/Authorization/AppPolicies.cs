namespace AssetManagement.Application.Authorization;

public static class AppPolicies
{
    public const string AssetsRead =
        "Assets.Read";

    public const string AssetsManage =
        "Assets.Manage";

    public const string AssetsDelete =
        "Assets.Delete";

    public const string AssetsAudit =
        "Assets.Audit";

    public const string HybridAuthenticated =
    "HybridAuthenticated";
}