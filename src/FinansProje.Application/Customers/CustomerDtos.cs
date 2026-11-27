using FinansProje.Domain.Customers;

namespace FinansProje.Application.Customers;

public sealed record CreateCustomerRequest(
    string FirstName, string LastName, string NationalId, string Email, string? Phone);

/// <summary>TCKN güncellenemez; bu yüzden güncelleme isteğinde yer almaz.</summary>
public sealed record UpdateCustomerRequest(
    string FirstName, string LastName, string Email, string? Phone);

public sealed record CustomerResponse(
    long Id,
    string FirstName,
    string LastName,
    string NationalIdMasked,
    string Email,
    string? Phone,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static CustomerResponse From(Customer c) => new(
        c.Id, c.FirstName, c.LastName, MaskNationalId(c.NationalId),
        c.Email, c.Phone, c.IsActive, c.CreatedAt, c.UpdatedAt);

    /// <summary>
    /// TCKN kişisel veridir (KVKK); yanıtlarda maskelenir: 10000000146 → 100******46.
    /// </summary>
    private static string MaskNationalId(string nationalId) =>
        nationalId.Length == 11 ? $"{nationalId[..3]}******{nationalId[^2..]}" : "***";
}
