namespace ERP.Modules.Finance.Domain.Bank;

public interface IBankStatementRepository
{
    Task<BankStatement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankStatement?> GetByImportSourceHashAsync(
        Guid companyId, Guid bankAccountId, string importSourceHash, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithLineHashAsync(Guid companyId, Guid bankAccountId, string lineHash, CancellationToken cancellationToken = default);

    void Add(BankStatement bankStatement);

    void Update(BankStatement bankStatement);
}
