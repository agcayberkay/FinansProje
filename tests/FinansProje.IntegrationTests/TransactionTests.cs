using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FinansProje.IntegrationTests.Infrastructure;

namespace FinansProje.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TransactionTests(ApiFactory factory)
{
    [Fact]
    public async Task DepositAndWithdraw_UpdateBalance()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client, 100m);

        var withdraw = await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = "30.25" });

        Assert.Equal(HttpStatusCode.Created, withdraw.StatusCode);
        Assert.Equal(69.75m, await ApiDriver.GetBalanceAsync(client, account));
    }

    [Fact]
    public async Task Withdraw_InsufficientBalance_Returns422AndRecordsFailedTransaction()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client, 50m);

        var response = await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 80 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.Equal("INSUFFICIENT_BALANCE", problem.GetProperty("code").GetString());

        // Başarısız işlem de kayda geçer (istatistik ve denetim izi için); bakiye değişmez.
        var transactionNo = problem.GetProperty("transactionNo").GetString();
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/transactions/{transactionNo}", ApiDriver.Json);
        Assert.Equal("Failed", detail.GetProperty("status").GetString());
        Assert.Equal(0, detail.GetProperty("entries").GetArrayLength());
        Assert.Equal(50m, await ApiDriver.GetBalanceAsync(client, account));
    }

    [Fact]
    public async Task Transfer_MovesMoneyWithTwoLedgerEntries()
    {
        var client = await factory.CreateAdminClientAsync();
        var source = await ApiDriver.CreateAccountAsync(client, 200m);
        var target = await ApiDriver.CreateAccountAsync(client, 10m);

        var response = await ApiDriver.PostMoneyAsync(client, "transfer",
            new { sourceAccountNumber = source, targetAccountNumber = target, amount = 75.5m, description = "kira" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entries = (await response.ReadJsonAsync()).GetProperty("entries");
        Assert.Equal(2, entries.GetArrayLength());
        Assert.Equal(124.5m, await ApiDriver.GetBalanceAsync(client, source));
        Assert.Equal(85.5m, await ApiDriver.GetBalanceAsync(client, target));
    }

    [Fact]
    public async Task Transfer_ToPassiveAccount_FailsWithoutDebitingSource()
    {
        var client = await factory.CreateAdminClientAsync();
        var source = await ApiDriver.CreateAccountAsync(client, 100m);
        var target = await ApiDriver.CreateAccountAsync(client);
        await client.PatchAsJsonAsync($"/api/accounts/{target}/status", new { isActive = false });

        var response = await ApiDriver.PostMoneyAsync(client, "transfer",
            new { sourceAccountNumber = source, targetAccountNumber = target, amount = 40 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("ACCOUNT_NOT_ACTIVE", (await response.ReadJsonAsync()).GetProperty("code").GetString());
        Assert.Equal(100m, await ApiDriver.GetBalanceAsync(client, source));
    }

    [Fact]
    public async Task SameIdempotencyKey_ReplaysFirstResult_WithoutNewTransaction()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client, 100m);
        var key = Guid.NewGuid().ToString();
        var body = new { accountNumber = account, amount = 10 };

        var first = await ApiDriver.PostMoneyAsync(client, "withdraw", body, key);
        var second = await ApiDriver.PostMoneyAsync(client, "withdraw", body, key);

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal("true", second.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(
            (await first.ReadJsonAsync()).GetProperty("transactionNo").GetString(),
            (await second.ReadJsonAsync()).GetProperty("transactionNo").GetString());
        Assert.Equal(90m, await ApiDriver.GetBalanceAsync(client, account)); // sadece bir kez çekildi
    }

    [Fact]
    public async Task SameIdempotencyKey_WithDifferentBody_Returns422()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client, 100m);
        var key = Guid.NewGuid().ToString();
        await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 10 }, key);

        var reused = await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 99 }, key);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, reused.StatusCode);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", (await reused.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task MissingIdempotencyKey_Returns400()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client);

        var response = await client.PostAsJsonAsync("/api/transactions/deposit", new { accountNumber = account, amount = 5 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.234")]
    [InlineData("1000000.01")]
    public async Task InvalidAmount_Returns400(string amount)
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client);

        var response = await ApiDriver.PostMoneyAsync(client, "deposit", new { accountNumber = account, amount });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownAccount_Returns404()
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await ApiDriver.PostMoneyAsync(client, "deposit", new { accountNumber = "0000000000000000", amount = 5 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
