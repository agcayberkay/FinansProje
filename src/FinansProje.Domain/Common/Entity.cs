namespace FinansProje.Domain.Common;

/// <summary>
/// Tüm entity'lerin ortak tabanı. Id veritabanı tarafından (identity) üretilir.
/// </summary>
public abstract class Entity
{
    public long Id { get; protected set; }
}
