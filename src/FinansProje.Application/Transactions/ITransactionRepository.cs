using FinansProje.Application.Common;
using FinansProje.Domain.Transactions;

namespace FinansProje.Application.Transactions;

public interface ITransactionRepository
{
    void Add(FinancialTransaction transaction);

    /// <summary>Okuma amaçlı; doğrudan DTO'ya projeksiyon (hesap numaraları ve ledger kayıtlarıyla).</summary>
    Task<TransactionResponse?> GetDetailsAsync(Guid transactionNo, CancellationToken cancellationToken);

    /// <summary>Filtreli, sıralı ve sayfalı işlem geçmişi (DTO projeksiyonu).</summary>
    Task<PagedResult<TransactionListItem>> ListAsync(TransactionFilter filter, PageRequest page, CancellationToken cancellationToken);

    Task<TransactionResponse?> GetDetailsByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);
}
