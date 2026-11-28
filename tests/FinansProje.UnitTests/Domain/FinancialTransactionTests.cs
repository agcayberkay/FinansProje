using FinansProje.Domain.Common;
using FinansProje.Domain.Transactions;

namespace FinansProje.UnitTests.Domain;

public class FinancialTransactionTests
{
    [Fact]
    public void Create_StartsPendingWithUniqueTransactionNo()
    {
        var a = FinancialTransaction.CreateDeposit(1, 10m, null, "k1", TestData.Now);
        var b = FinancialTransaction.CreateDeposit(1, 10m, null, "k2", TestData.Now);

        Assert.Equal(TransactionStatus.Pending, a.Status);
        Assert.NotEqual(Guid.Empty, a.TransactionNo);
        Assert.NotEqual(a.TransactionNo, b.TransactionNo);
    }

    [Fact]
    public void Deposit_Complete_CreditsTargetAndWritesOneCreditEntry()
    {
        var target = TestData.Account(1, balance: 50m);
        var tx = FinancialTransaction.CreateDeposit(target.Id, 25m, "maaş", "k", TestData.Now);

        tx.Complete(null, target, TestData.Now);

        Assert.Equal(TransactionStatus.Completed, tx.Status);
        Assert.Equal(75m, target.Balance);
        var entry = Assert.Single(tx.Entries);
        Assert.Equal(EntryDirection.Credit, entry.Direction);
        Assert.Equal(75m, entry.BalanceAfter);
    }

    [Fact]
    public void Transfer_Complete_MovesMoneyWithDoubleEntry()
    {
        var source = TestData.Account(1, balance: 100m);
        var target = TestData.Account(2, balance: 10m);
        var tx = FinancialTransaction.CreateTransfer(source.Id, target.Id, 30m, null, "k", TestData.Now);

        tx.Complete(source, target, TestData.Now);

        Assert.Equal(70m, source.Balance);
        Assert.Equal(40m, target.Balance);
        Assert.Equal(2, tx.Entries.Count);

        // Çift taraflı kayıt: borç ve alacak toplamı eşit, para yoktan var olmuyor.
        var debit = tx.Entries.Single(e => e.Direction == EntryDirection.Debit);
        var credit = tx.Entries.Single(e => e.Direction == EntryDirection.Credit);
        Assert.Equal(debit.Amount, credit.Amount);
        Assert.Equal(70m, debit.BalanceAfter);
        Assert.Equal(40m, credit.BalanceAfter);
    }

    [Fact]
    public void Transfer_InsufficientBalance_ThrowsAndChangesNothing()
    {
        var source = TestData.Account(1, balance: 20m);
        var target = TestData.Account(2, balance: 0m);
        var tx = FinancialTransaction.CreateTransfer(source.Id, target.Id, 30m, null, "k", TestData.Now);

        var ex = Assert.Throws<DomainException>(() => tx.Complete(source, target, TestData.Now));

        Assert.Equal(DomainErrors.InsufficientBalance, ex.Code);
        Assert.Equal(20m, source.Balance);
        Assert.Equal(0m, target.Balance);
        Assert.Empty(tx.Entries);
        Assert.Equal(TransactionStatus.Pending, tx.Status);
    }

    [Fact]
    public void Transfer_ToPassiveAccount_DoesNotDebitSource()
    {
        // Önce iki taraf doğrulanır, sonra uygulanır: kaynak hesap "yarım" borçlandırılmaz.
        var source = TestData.Account(1, balance: 100m);
        var target = TestData.Account(2, active: false);
        var tx = FinancialTransaction.CreateTransfer(source.Id, target.Id, 30m, null, "k", TestData.Now);

        var ex = Assert.Throws<DomainException>(() => tx.Complete(source, target, TestData.Now));

        Assert.Equal(DomainErrors.AccountNotActive, ex.Code);
        Assert.Equal(100m, source.Balance);
        Assert.Empty(tx.Entries);
    }

    [Fact]
    public void Transfer_ToSameAccount_Throws()
    {
        var ex = Assert.Throws<DomainException>(() =>
            FinancialTransaction.CreateTransfer(1, 1, 10m, null, "k", TestData.Now));

        Assert.Equal(DomainErrors.SameAccountTransfer, ex.Code);
    }

    [Fact]
    public void MarkFailed_SetsCodeReasonAndCompletionTime()
    {
        var tx = FinancialTransaction.CreateWithdrawal(1, 10m, null, "k", TestData.Now);

        tx.MarkFailed(DomainErrors.InsufficientBalance, "Hesap bakiyesi yetersiz.", TestData.Now);

        Assert.Equal(TransactionStatus.Failed, tx.Status);
        Assert.Equal(DomainErrors.InsufficientBalance, tx.FailureCode);
        Assert.NotNull(tx.CompletedAt);
    }

    [Fact]
    public void CompletedTransaction_CannotBeFailedOrCompletedAgain()
    {
        var target = TestData.Account(1);
        var tx = FinancialTransaction.CreateDeposit(target.Id, 10m, null, "k", TestData.Now);
        tx.Complete(null, target, TestData.Now);

        Assert.Equal(DomainErrors.InvalidStatusTransition,
            Assert.Throws<DomainException>(() => tx.MarkFailed("X", "x", TestData.Now)).Code);
        Assert.Equal(DomainErrors.InvalidStatusTransition,
            Assert.Throws<DomainException>(() => tx.Complete(null, target, TestData.Now)).Code);
        Assert.Equal(10m, target.Balance); // ikinci kez uygulanmadı
    }

    [Fact]
    public void FailedTransaction_CannotBeCompleted()
    {
        var target = TestData.Account(1);
        var tx = FinancialTransaction.CreateDeposit(target.Id, 10m, null, "k", TestData.Now);
        tx.MarkFailed("X", "x", TestData.Now);

        Assert.Throws<DomainException>(() => tx.Complete(null, target, TestData.Now));
        Assert.Equal(0m, target.Balance);
    }
}
