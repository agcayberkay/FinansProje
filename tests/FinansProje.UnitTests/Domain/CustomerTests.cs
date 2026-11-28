using FinansProje.Domain.Common;
using FinansProje.Domain.Customers;

namespace FinansProje.UnitTests.Domain;

public class CustomerTests
{
    private static Customer NewCustomer() =>
        Customer.Create("  Ali ", "Yılmaz", "10000000146", "Ali@Test.COM", " ", TestData.Now);

    [Fact]
    public void Create_NormalizesInput()
    {
        var customer = NewCustomer();

        Assert.Equal("Ali", customer.FirstName);
        Assert.Equal("ali@test.com", customer.Email);
        Assert.Null(customer.Phone);
        Assert.True(customer.IsActive);
    }

    [Fact]
    public void Create_EmptyName_Throws()
    {
        var ex = Assert.Throws<DomainException>(() =>
            Customer.Create("", "Yılmaz", "10000000146", "a@b.com", null, TestData.Now));

        Assert.Equal(DomainErrors.RequiredField, ex.Code);
    }

    [Fact]
    public void OpenAccount_ActiveCustomer_AddsAccount()
    {
        var customer = NewCustomer();

        var account = customer.OpenAccount("1234567890123456", TestData.Now);

        Assert.Same(account, Assert.Single(customer.Accounts));
    }

    [Fact]
    public void OpenAccount_PassiveCustomer_Throws()
    {
        var customer = NewCustomer();
        customer.Deactivate(TestData.Now);

        var ex = Assert.Throws<DomainException>(() => customer.OpenAccount("1234567890123456", TestData.Now));

        Assert.Equal(DomainErrors.CustomerNotActive, ex.Code);
        Assert.Empty(customer.Accounts);
    }
}
