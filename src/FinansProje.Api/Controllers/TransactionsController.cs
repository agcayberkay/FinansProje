using FinansProje.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using FinansProje.Application.Common;
using FinansProje.Application.Transactions;
using FinansProje.Domain.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace FinansProje.Api.Controllers;

/// <summary>
/// Para hareketleri. Para hareketi yapan her istek <c>Idempotency-Key</c> header'ı ister:
/// aynı key ile tekrar gönderilen istek yeni işlem açmaz, ilk sonucu döner.
/// </summary>
[ApiController]
[Route("api/transactions")]
[Produces("application/json")]
public sealed class TransactionsController : ControllerBase
{
    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private const string ReplayedHeader = "Idempotent-Replayed";

    private readonly ITransactionService _transactions;

    public TransactionsController(ITransactionService transactions)
    {
        _transactions = transactions;
    }

    /// <summary>Hesaba para yatırır.</summary>
    [HttpPost("deposit")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Deposit(
        AccountOperationRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        CancellationToken cancellationToken) =>
        ToActionResult(await _transactions.DepositAsync(request, idempotencyKey, cancellationToken));

    /// <summary>Hesaptan para çeker.</summary>
    [HttpPost("withdraw")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Withdraw(
        AccountOperationRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        CancellationToken cancellationToken) =>
        ToActionResult(await _transactions.WithdrawAsync(request, idempotencyKey, cancellationToken));

    /// <summary>İki hesap arasında para transferi yapar.</summary>
    [HttpPost("transfer")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transfer(
        TransferRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        CancellationToken cancellationToken) =>
        ToActionResult(await _transactions.TransferAsync(request, idempotencyKey, cancellationToken));

    /// <summary>
    /// İşlem geçmişi: tarih aralığı, tür, durum ve tutar aralığına göre filtre; sayfalama ve sıralama.
    /// accountNumber verilirse sadece o hesabın (gelen + giden) işlemleri döner.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<TransactionListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List([FromQuery] TransactionHistoryRequest request, CancellationToken cancellationToken) =>
        Ok(await _transactions.ListAsync(request, cancellationToken));

    /// <summary>İşlem detayı (ledger kayıtlarıyla).</summary>
    [HttpGet("{transactionNo:guid}")]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByNo(Guid transactionNo, CancellationToken cancellationToken) =>
        Ok(await _transactions.GetAsync(transactionNo, cancellationToken));

    /// <summary>
    /// Completed → 201 + işlem. Failed (iş kuralı) → 422 ProblemDetails; işlem kayda geçtiği için
    /// transactionNo ve işlem gövdesi de döner.
    /// </summary>
    private IActionResult ToActionResult(TransactionResult result)
    {
        if (result.Replayed)
            Response.Headers[ReplayedHeader] = "true";

        var transaction = result.Transaction;

        if (transaction.Status == TransactionStatus.Completed)
            return CreatedAtAction(nameof(GetByNo), new { transactionNo = transaction.TransactionNo }, transaction);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = "İşlem başarısız",
            Detail = transaction.FailureReason,
            Extensions =
            {
                ["code"] = transaction.FailureCode,
                ["traceId"] = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                ["transactionNo"] = transaction.TransactionNo,
                ["transaction"] = transaction
            }
        };

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status422UnprocessableEntity,
            ContentTypes = { "application/problem+json" }
        };
    }
}
