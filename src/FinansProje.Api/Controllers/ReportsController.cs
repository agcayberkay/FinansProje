using FinansProje.Application.Reports;
using Microsoft.AspNetCore.Mvc;

namespace FinansProje.Api.Controllers;

/// <summary>
/// Raporlar. Tüm hesaplama veritabanında yapılır. Gün/hafta/ay sınırları Türkiye saatine göredir.
/// accountNumber verilirse rapor o hesabın bakış açısıyla hesaplanır.
/// </summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Toplam giriş/çıkış, transfer hacmi ve başarılı/başarısız istatistikleri.</summary>
    [HttpGet("summary")]
    [ProducesResponseType<SummaryReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Summary([FromQuery] ReportRequest request, CancellationToken cancellationToken) =>
        Ok(await _reports.GetSummaryAsync(request, cancellationToken));

    /// <summary>Günlük / haftalık / aylık işlem raporu (period=daily|weekly|monthly). Boş dönemler 0 ile döner.</summary>
    [HttpGet("periodic")]
    [ProducesResponseType<PeriodReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Periodic([FromQuery] ReportRequest request, CancellationToken cancellationToken) =>
        Ok(await _reports.GetPeriodicAsync(request, cancellationToken));

    /// <summary>Hesap bazlı finansal hareket raporu: aralıktaki en hareketli 50 hesap (giriş, çıkış, net).</summary>
    [HttpGet("accounts")]
    [ProducesResponseType<IReadOnlyList<AccountMovementItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Accounts([FromQuery] ReportRequest request, CancellationToken cancellationToken) =>
        Ok(await _reports.GetAccountMovementsAsync(request, cancellationToken));
}
