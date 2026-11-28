using FinansProje.Application.Accounts;
using FinansProje.Application.Common;
using FinansProje.Application.Customers;
using FinansProje.Application.Transactions;

namespace FinansProje.UnitTests.Application;

public class NationalIdValidatorTests
{
    [Theory]
    [InlineData("10000000146")]
    [InlineData("10000000078")]
    [InlineData("10000000214")]
    public void ValidNumbers_Pass(string value) => Assert.True(NationalIdValidator.IsValid(value));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345678901")]  // kontrol haneleri tutmuyor
    [InlineData("01234567890")]  // 0 ile başlayamaz
    [InlineData("1000000014")]   // 10 hane
    [InlineData("1000000014a")]  // rakam değil
    public void InvalidNumbers_Fail(string? value) => Assert.False(NationalIdValidator.IsValid(value));
}

public class RequestValidatorTests
{
    private readonly AccountOperationRequestValidator _operation = new();
    private readonly TransferRequestValidator _transfer = new();
    private readonly TransactionHistoryRequestValidator _history = new();

    [Theory]
    [InlineData(0.01)]
    [InlineData(100)]
    [InlineData(1_000_000)]
    public void Amount_Valid(decimal amount) =>
        Assert.True(_operation.Validate(new AccountOperationRequest("1", amount, null)).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.001)]        // 3 ondalık
    [InlineData(1_000_000.01)] // işlem limiti üstü
    public void Amount_Invalid(decimal amount) =>
        Assert.False(_operation.Validate(new AccountOperationRequest("1", amount, null)).IsValid);

    [Fact]
    public void Transfer_SameAccount_Invalid()
    {
        var result = _transfer.Validate(new TransferRequest("111", "111", 10m, null));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(TransferRequest.TargetAccountNumber));
    }

    [Theory]
    [InlineData("createdAt", "desc", true)]
    [InlineData("AMOUNT", "asc", true)]
    [InlineData("id; DROP TABLE accounts", null, false)] // beyaz liste dışı → reddedilir
    [InlineData(null, "sideways", false)]
    public void History_SortWhitelist(string? sortBy, string? direction, bool valid) =>
        Assert.Equal(valid, _history.Validate(new TransactionHistoryRequest { SortBy = sortBy, SortDirection = direction }).IsValid);

    [Fact]
    public void History_MinGreaterThanMax_Invalid() =>
        Assert.False(_history.Validate(new TransactionHistoryRequest { MinAmount = 10, MaxAmount = 5 }).IsValid);

    [Fact]
    public void History_FromAfterTo_Invalid() =>
        Assert.False(_history.Validate(new TransactionHistoryRequest
        {
            From = DateTimeOffset.Parse("2026-11-28T00:00:00+03:00"),
            To = DateTimeOffset.Parse("2026-11-27T00:00:00+03:00")
        }).IsValid);
}

public class PageRequestTests
{
    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-3, 500, 1, 100)] // pageSize üst sınırı
    [InlineData(3, 10, 3, 10)]
    public void Normalizes(int? page, int? size, int expectedPage, int expectedSize)
    {
        var request = new PageRequest(page, size);

        Assert.Equal(expectedPage, request.Page);
        Assert.Equal(expectedSize, request.PageSize);
    }

    [Fact]
    public void Skip_IsComputedFromPage() => Assert.Equal(40, new PageRequest(3, 20).Skip);
}

public class AccountNumberGeneratorTests
{
    [Fact]
    public void Generates16DigitsNotStartingWithZero()
    {
        var generator = new RandomAccountNumberGenerator();

        for (var i = 0; i < 1000; i++)
        {
            var number = generator.Generate();
            Assert.Equal(16, number.Length);
            Assert.All(number, c => Assert.True(char.IsAsciiDigit(c)));
            Assert.NotEqual('0', number[0]);
        }
    }
}
