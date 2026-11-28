using FinansProje.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using FinansProje.Application.Accounts;
using FinansProje.Application.Common;
using FinansProje.Application.Customers;
using Microsoft.AspNetCore.Mvc;

namespace FinansProje.Api.Controllers;

/// <summary>Müşteri yönetimi. Silme yoktur; müşteri pasife alınır.</summary>
[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerService _customers;
    private readonly IAccountService _accounts;

    public CustomersController(ICustomerService customers, IAccountService accounts)
    {
        _customers = customers;
        _accounts = accounts;
    }

    /// <summary>Yeni müşteri oluşturur.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await _customers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    /// <summary>Müşterileri sayfalı listeler (pageSize en fazla 100).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<CustomerResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken) =>
        Ok(await _customers.ListAsync(new PageRequest(page, pageSize), cancellationToken));

    /// <summary>Müşteri detayı.</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken) =>
        Ok(await _customers.GetByIdAsync(id, cancellationToken));

    /// <summary>Müşteri bilgilerini günceller (TCKN değiştirilemez).</summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, UpdateCustomerRequest request, CancellationToken cancellationToken) =>
        Ok(await _customers.UpdateAsync(id, request, cancellationToken));

    /// <summary>Müşteriyi aktif/pasif yapar.</summary>
    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(long id, UpdateStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await _customers.SetStatusAsync(id, request, cancellationToken));

    /// <summary>Müşteriye yeni hesap açar (TRY).</summary>
    [HttpPost("{id:long}/accounts")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> OpenAccount(long id, CancellationToken cancellationToken)
    {
        var account = await _accounts.OpenAsync(id, cancellationToken);
        return CreatedAtAction(nameof(AccountsController.GetByNumber), "Accounts",
            new { accountNumber = account.AccountNumber }, account);
    }

    /// <summary>Müşterinin hesapları.</summary>
    [HttpGet("{id:long}/accounts")]
    [ProducesResponseType<IReadOnlyList<AccountResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListAccounts(long id, CancellationToken cancellationToken) =>
        Ok(await _accounts.ListByCustomerAsync(id, cancellationToken));
}
