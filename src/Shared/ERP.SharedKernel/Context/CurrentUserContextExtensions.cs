using ERP.SharedKernel.Exceptions;

namespace ERP.SharedKernel.Context;

/// <summary>
/// Common guard-clause helpers for <see cref="ICurrentUserContext"/> shared across all modules,
/// so the Company-context check and its error code are defined once instead of re-implemented per handler/controller.
/// </summary>
public static class CurrentUserContextExtensions
{
    public const string CompanyContextRequiredErrorCode = "COMPANY_CONTEXT_REQUIRED";

    /// <summary>
    /// Returns the current Company scope, or throws a <see cref="DomainException"/>
    /// with <see cref="CompanyContextRequiredErrorCode"/> when no Company is in scope.
    /// </summary>
    public static Guid RequireCompanyId(this ICurrentUserContext currentUser, string message = "A Company context is required.")
        => currentUser.CompanyId ?? throw new DomainException(CompanyContextRequiredErrorCode, message);
}
