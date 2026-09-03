namespace ERP.Modules.RuleEngine.Domain.RuleDefinitions;

/// <summary>
/// Closed, fixed set of comparison operators evaluated via a plain switch statement
/// (security-standard.md, OWASP: no dynamic expression evaluation, no scripting, no eval-like mechanism).
/// </summary>
public enum RuleOperator
{
    Equals = 1,
    NotEquals = 2,
    GreaterThan = 3,
    GreaterThanOrEqual = 4,
    LessThan = 5,
    LessThanOrEqual = 6,
    Contains = 7,
    In = 8
}
