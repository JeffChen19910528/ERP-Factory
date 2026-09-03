namespace ERP.Modules.RuleEngine.Api.Authorization;

/// <summary>
/// Authorization policy codes used by RuleEngine Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class RuleEnginePermissions
{
    public const string RuleEngineActivate = "RuleEngine.Activate";
    public const string RuleEngineArchive = "RuleEngine.Archive";
    public const string RuleEngineCreate = "RuleEngine.Create";
    public const string RuleEngineDeactivate = "RuleEngine.Deactivate";
    public const string RuleEngineEvaluate = "RuleEngine.Evaluate";
    public const string RuleEngineRead = "RuleEngine.Read";
    public const string RuleEngineUpdate = "RuleEngine.Update";
}
