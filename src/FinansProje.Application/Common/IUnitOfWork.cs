namespace FinansProje.Application.Common;

/// <summary>
/// Repository'lerde yapılan değişiklikleri kaydeder ve gerektiğinde açık bir DB transaction'ı yönetir.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// İşlemi tek bir DB transaction'ı içinde çalıştırır: başarılıysa COMMIT, hata olursa ROLLBACK.
    /// Kilit (SELECT ... FOR UPDATE) alan işlemler bunun içinde çalışmalıdır; kilitler COMMIT/ROLLBACK ile bırakılır.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
}
