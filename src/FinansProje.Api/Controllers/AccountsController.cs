using FinansProje.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using FinansProje.Application.Accounts;
using FinansProje.Application.Common;
using FinansProje.Application.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace FinansProje.Api.Controllers;

/// <summary>Hesap işlemleri. Hesaplara iç PK ile değil, hesap numarasıyla erişilir.</summary>
[ApiController]
[Route("api/accounts")]
[Produces("application/json")]
public sealed class AccountsController : ControllerBase
{
    private readonly IAccountService _accounts;
    private readonly ITransactionService _transactions;

    public AccountsController(IAccountService accounts, ITransactionService transactions)
    {
        _accounts = accounts;
        _transactions = transactions;
    }

    /// <summary>Hesap bazlı işlem geçmişi (gelen + giden). Filtreler GET /api/transactions ile aynıdır.</summary>
    [HttpGet("{accountNumber}/transactions")]
    [ProducesResponseType<PagedResult<TransactionListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> History(
        string accountNumber, [FromQuery] TransactionHistoryRequest request, CancellationToken cancellationToken) =>
        Ok(await _transactions.ListAsync(request with { AccountNumber = accountNumber }, cancellationToken));

    /// <summary>Hesap detayı ve güncel bakiye.</summary>
    [HttpGet("{accountNumber}")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByNumber(string accountNumber, CancellationToken cancellationToken) =>
        Ok(await _accounts.GetByNumberAsync(accountNumber, cancellationToken));

    /// <summary>Hesabı aktif/pasif yapar. Pasif hesapta para hareketi yapılamaz.</summary>
    [HttpPatch("{accountNumber}/status")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(string accountNumber, UpdateStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await _accounts.SetStatusAsync(accountNumber, request, cancellationToken));
}
