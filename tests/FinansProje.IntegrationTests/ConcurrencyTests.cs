using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FinansProje.IntegrationTests.Infrastructure;

namespace FinansProje.IntegrationTests;

/// <summary>
/// Yük altında veri tutarlılığı: istekler gerçekten paralel gönderilir (Task.WhenAll) ve gerçek
/// PostgreSQL satır kilitleri (SELECT ... FOR UPDATE) üzerinden doğrulanır.
/// </summary>
[Collection(ApiCollection.Name)]
public class ConcurrencyTests(ApiFactory factory)
{
    [Fact]
    public async Task ParallelWithdrawals_NeverOverdraw_AndNoUpdateIsLost()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client, 1000m);

        // 1000 TL bakiyeden aynı anda 20 × 100 TL: tam 10 tanesi başarılı olmalı.
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 100 })));

        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal(0m, await ApiDriver.GetBalanceAsync(client, account));
    }

    [Fact]
    public async Task ParallelTransfersInBothDirections_DoNotDeadlock_AndConserveMoney()
    {
        var client = await factory.CreateAdminClientAsync();
        var a = await ApiDriver.CreateAccountAsync(client, 500m);
        var b = await ApiDriver.CreateAccountAsync(client, 500m);

        // A→B ve B→A aynı anda: kilitler ID sırasıyla alındığı için döngüsel bekleme (deadlock) oluşmaz.
        var requests = Enumerable.Range(0, 20).SelectMany(_ => new[]
        {
            ApiDriver.PostMoneyAsync(client, "transfer", new { sourceAccountNumber = a, targetAccountNumber = b, amount = 10 }),
            ApiDriver.PostMoneyAsync(client, "transfer", new { sourceAccountNumber = b, targetAccountNumber = a, amount = 7 })
        });
        var responses = await Task.WhenAll(requests);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));

        var balanceA = await ApiDriver.GetBalanceAsync(client, a);
        var balanceB = await ApiDriver.GetBalanceAsync(client, b);
        Assert.Equal(1000m, balanceA + balanceB);   // para yoktan var olmadı / kaybolmadı
        Assert.Equal(500m - 20 * 10 + 20 * 7, balanceA);
    }

    [Fact]
    public async Task ParallelRequestsWithSameIdempotencyKey_CreateSingleTransaction()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client);
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            ApiDriver.PostMoneyAsync(client, "deposit", new { accountNumber = account, amount = 25 }, key)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var transactionNos = await Task.WhenAll(responses.Select(async r =>
            (await r.ReadJsonAsync()).GetProperty("transactionNo").GetString()));
        Assert.Single(transactionNos.Distinct());
        Assert.Equal(25m, await ApiDriver.GetBalanceAsync(client, account));
    }

    [Fact]
    public async Task AfterParallelLoad_LedgerSumEqualsBalance()
    {
        var client = await factory.CreateAdminClientAsync();
        var a = await ApiDriver.CreateAccountAsync(client, 300m);
        var b = await ApiDriver.CreateAccountAsync(client, 300m);

        await Task.WhenAll(Enumerable.Range(0, 15).SelectMany(i => new[]
        {
            ApiDriver.PostMoneyAsync(client, "transfer", new { sourceAccountNumber = a, targetAccountNumber = b, amount = 13 }),
            ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = b, amount = 9 }),
            ApiDriver.PostMoneyAsync(client, "deposit", new { accountNumber = a, amount = 4 })
        }));

        // Mutabakat: hesabın rapordaki neti (tüm hareketler) = güncel bakiye − ilk yatırılan yok (başlangıç 0'dan).
        foreach (var account in new[] { a, b })
        {
            var summary = await client.GetFromJsonAsync<JsonElement>(
                $"/api/reports/summary?accountNumber={account}&from=2000-01-01T00:00:00Z", ApiDriver.Json);
            Assert.Equal(await ApiDriver.GetBalanceAsync(client, account), summary.GetProperty("netFlow").GetDecimal());
        }
    }
}
