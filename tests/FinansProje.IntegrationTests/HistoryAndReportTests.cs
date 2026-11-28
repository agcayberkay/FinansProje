using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FinansProje.IntegrationTests.Infrastructure;

namespace FinansProje.IntegrationTests;

[Collection(ApiCollection.Name)]
public class HistoryAndReportTests(ApiFactory factory)
{
    /// <summary>Hesapta: 1 yatırma (500), 3 çekme (50, 120, 900→başarısız), 1 giden transfer (80).</summary>
    private async Task<(HttpClient Client, string Account)> SeedAsync()
    {
        var client = await factory.CreateAdminClientAsync();
        var account = await ApiDriver.CreateAccountAsync(client, 500m);
        var other = await ApiDriver.CreateAccountAsync(client);

        await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 50 });
        await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 120 });
        await ApiDriver.PostMoneyAsync(client, "withdraw", new { accountNumber = account, amount = 900 });
        await ApiDriver.PostMoneyAsync(client, "transfer", new { sourceAccountNumber = account, targetAccountNumber = other, amount = 80 });

        return (client, account);
    }

    [Fact]
    public async Task History_ReturnsAccountTransactions_NewestFirst()
    {
        var (client, account) = await SeedAsync();

        var page = await client.GetFromJsonAsync<JsonElement>($"/api/accounts/{account}/transactions", ApiDriver.Json);

        Assert.Equal(5, page.GetProperty("totalCount").GetInt32());
        var dates = page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("createdAt").GetDateTime()).ToList();
        Assert.Equal(dates.OrderByDescending(d => d), dates);
    }

    [Fact]
    public async Task History_FiltersByTypeStatusAndAmountRange()
    {
        var (client, account) = await SeedAsync();

        var completedWithdrawals = await client.GetFromJsonAsync<JsonElement>(
            $"/api/transactions?accountNumber={account}&type=Withdrawal&status=Completed", ApiDriver.Json);
        var between = await client.GetFromJsonAsync<JsonElement>(
            $"/api/transactions?accountNumber={account}&minAmount=60&maxAmount=200", ApiDriver.Json);

        Assert.Equal(2, completedWithdrawals.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, between.GetProperty("totalCount").GetInt32()); // 120 ve 80
    }

    [Fact]
    public async Task History_SortsByAmountAndPages()
    {
        var (client, account) = await SeedAsync();

        var page1 = await client.GetFromJsonAsync<JsonElement>(
            $"/api/transactions?accountNumber={account}&sortBy=amount&sortDirection=asc&page=1&pageSize=2", ApiDriver.Json);
        var page2 = await client.GetFromJsonAsync<JsonElement>(
            $"/api/transactions?accountNumber={account}&sortBy=amount&sortDirection=asc&page=2&pageSize=2", ApiDriver.Json);

        var amounts = page1.GetProperty("items").EnumerateArray()
            .Concat(page2.GetProperty("items").EnumerateArray())
            .Select(i => i.GetProperty("amount").GetDecimal()).ToList();
        Assert.Equal(new[] { 50m, 80m, 120m, 500m }, amounts);
        Assert.Equal(3, page1.GetProperty("totalPages").GetInt32());
    }

    [Theory]
    [InlineData("sortBy=id;DROP")]
    [InlineData("minAmount=10&maxAmount=5")]
    [InlineData("from=2026-12-01T00:00:00Z&to=2026-11-01T00:00:00Z")]
    public async Task History_InvalidQuery_Returns400(string query)
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await client.GetAsync($"/api/transactions?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Summary_ForAccount_CountsInflowOutflowAndFailures()
    {
        var (client, account) = await SeedAsync();

        var summary = await client.GetFromJsonAsync<JsonElement>(
            $"/api/reports/summary?accountNumber={account}", ApiDriver.Json);

        Assert.Equal(500m, summary.GetProperty("totalInflow").GetDecimal());
        Assert.Equal(250m, summary.GetProperty("totalOutflow").GetDecimal()); // 50 + 120 + 80
        Assert.Equal(250m, summary.GetProperty("netFlow").GetDecimal());
        Assert.Equal(4, summary.GetProperty("completedCount").GetInt32());
        Assert.Equal(1, summary.GetProperty("failedCount").GetInt32());
        Assert.Equal("INSUFFICIENT_BALANCE",
            summary.GetProperty("failuresByCode")[0].GetProperty("code").GetString());
        Assert.Equal(await ApiDriver.GetBalanceAsync(client, account), summary.GetProperty("netFlow").GetDecimal());
    }

    [Theory]
    [InlineData("daily", 30)]
    [InlineData("weekly", 12)]
    [InlineData("monthly", 12)]
    public async Task Periodic_ReturnsContinuousPeriods(string period, int expectedCount)
    {
        var (client, account) = await SeedAsync();

        var report = await client.GetFromJsonAsync<JsonElement>(
            $"/api/reports/periodic?period={period}&accountNumber={account}", ApiDriver.Json);

        var items = report.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(expectedCount, items.Count);
        // Bugünün dönemi en sonda ve tüm hareketleri içeriyor.
        Assert.Equal(500m, items[^1].GetProperty("inflow").GetDecimal());
        Assert.Equal(1, items[^1].GetProperty("failedCount").GetInt32());
    }
}
