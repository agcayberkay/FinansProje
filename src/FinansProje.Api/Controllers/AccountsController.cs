using FinansProje.Application.Accounts;
using FinansProje.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace FinansProje.Api.Controllers;

/// <summary>Hesap işlemleri. Hesaplara iç PK ile değil, hesap numarasıyla erişilir.</summary>
[ApiController]
[Route("api/accounts")]
[Produces("application/json")]
public sealed class AccountsController : ControllerBase
{
    private readonly IAccountService _accounts;

    public AccountsController(IAccountService accounts)
    {
        _accounts = accounts;
    }

    /// <summary>Hesap detayı ve güncel bakiye.</summary>
    [HttpGet("{accountNumber}")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByNumber(string accountNumber, CancellationToken cancellationToken) =>
        Ok(await _accounts.GetByNumberAsync(accountNumber, cancellationToken));

    /// <summary>Hesabı aktif/pasif yapar. Pasif hesapta para hareketi yapılamaz.</summary>
    [HttpPatch("{accountNumber}/status")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(string accountNumber, UpdateStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await _accounts.SetStatusAsync(accountNumber, request, cancellationToken));
}
