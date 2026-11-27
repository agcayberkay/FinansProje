using FinansProje.Application.Common;
using FinansProje.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FinansProje.Api.ExceptionHandling;

/// <summary>
/// Tüm hataları tek yerde, standart ProblemDetails (RFC 7807) formatına çevirir.
/// Controller'larda try/catch tekrarı olmaz; beklenmeyen hatalarda iç detay istemciye sızmaz.
/// </summary>
internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException ex => ValidationProblem(ex),
            NotFoundException ex => Problem(StatusCodes.Status404NotFound, "Kayıt bulunamadı", ex.Message, "NOT_FOUND"),
            ConflictException ex => Problem(StatusCodes.Status409Conflict, "Çakışma", ex.Message, ex.Code),
            DuplicateKeyException ex => Problem(StatusCodes.Status409Conflict, "Çakışma", ex.Message, "DUPLICATE_KEY"),
            ConcurrencyConflictException ex => Problem(StatusCodes.Status409Conflict, "Eşzamanlılık çakışması", ex.Message, "CONCURRENCY_CONFLICT"),
            DomainException ex => Problem(StatusCodes.Status422UnprocessableEntity, "İş kuralı ihlali", ex.Message, ex.Code),
            _ => null
        };

        if (problem is null)
        {
            _logger.LogError(exception, "Beklenmeyen hata: {Path}", httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "Sunucu hatası",
                "Beklenmeyen bir hata oluştu.", "INTERNAL_ERROR");
        }

        httpContext.Response.StatusCode = problem.Status!.Value;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails Problem(int status, string title, string detail, string code) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
        Extensions = { ["code"] = code }
    };

    private static ProblemDetails ValidationProblem(ValidationException ex)
    {
        var errors = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Doğrulama hatası",
            Extensions = { ["code"] = "VALIDATION_ERROR" }
        };
    }
}
