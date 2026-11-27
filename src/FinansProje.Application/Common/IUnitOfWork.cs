namespace FinansProje.Application.Common;

/// <summary>
/// Repository'lerde yapılan değişiklikleri tek seferde (tek DB transaction'ında) kaydeder.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
