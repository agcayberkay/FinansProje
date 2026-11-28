using FinansProje.Domain.Accounts;
using FinansProje.Domain.Common;

namespace FinansProje.UnitTests.Domain;

public class AccountTests
{
    [Fact]
    public void Open_StartsActiveWithZeroBalanceInTry()
    {
        var account = Account.Open(5, "1234567890123456", TestData.Now);

        Assert.Equal(0m, account.Balance);
        Assert.Equal(AccountStatus.Active, account.Status);
        Assert.Equal("TRY", account.Currency);
    }

    [Fact]
    public void Credit_IncreasesBalance()
    {
        var account = TestData.Account(1, balance: 100m);

        account.Credit(50.25m, TestData.Now);

        Assert.Equal(150.25m, account.Balance);
    }

    [Fact]
    public void Debit_DecreasesBalance()
    {
        var account = TestData.Account(1, balance: 100m);

        account.Debit(40m, TestData.Now);

        Assert.Equal(60m, account.Balance);
    }

    [Fact]
    public void Debit_EntireBalance_LeavesZero()
    {
        var account = TestData.Account(1, balance: 100m);

        account.Debit(100m, TestData.Now);

        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Debit_MoreThanBalance_ThrowsAndKeepsBalance()
    {
        var account = TestData.Account(1, balance: 100m);

        var ex = Assert.Throws<DomainException>(() => account.Debit(100.01m, TestData.Now));

        Assert.Equal(DomainErrors.InsufficientBalance, ex.Code);
        Assert.Equal(100m, account.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.234)] // 2'den fazla ondalık
    public void Credit_InvalidAmount_Throws(decimal amount)
    {
        var account = TestData.Account(1);

        var ex = Assert.Throws<DomainException>(() => account.Credit(amount, TestData.Now));

        Assert.Equal(DomainErrors.InvalidAmount, ex.Code);
    }

    [Fact]
    public void PassiveAccount_RejectsCreditAndDebit()
    {
        var account = TestData.Account(1, balance: 100m, active: false);

        Assert.Equal(DomainErrors.AccountNotActive,
            Assert.Throws<DomainException>(() => account.Credit(10m, TestData.Now)).Code);
        Assert.Equal(DomainErrors.AccountNotActive,
            Assert.Throws<DomainException>(() => account.Debit(10m, TestData.Now)).Code);
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void Decimal_HasNoFloatingPointError()
    {
        // double'da 0.1 + 0.2 = 0.30000000000000004 olurdu.
        var account = TestData.Account(1);

        account.Credit(0.1m, TestData.Now);
        account.Credit(0.2m, TestData.Now);

        Assert.Equal(0.3m, account.Balance);
    }
}
