using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinansProje.IntegrationTests.Infrastructure;

/// <summary>
/// Testlerdeki tekrar eden API çağrılarını toplar (müşteri + hesap kurma, para hareketi).
/// Her test kendi müşteri ve hesaplarını oluşturur; testler birbirinin verisine bağımlı değildir.
/// </summary>
public static class ApiDriver
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static int _sequence = Random.Shared.Next(1_000_000, 9_000_000);

    /// <summary>Her çağrıda farklı, algoritmaya uygun bir TC kimlik numarası üretir.</summary>
    public static string NewNationalId()
    {
        var seed = Interlocked.Increment(ref _sequence);
        var d = $"1{seed:D8}".Select(c => c - '0').ToList(); // ilk 9 hane, 1 ile başlar

        var tenth = (((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10 + 10) % 10;
        d.Add(tenth);
        d.Add(d.Sum() % 10);

        return string.Concat(d);
    }

    public static async Task<long> CreateCustomerAsync(HttpClient client)
    {
        var nationalId = NewNationalId();
        var response = await client.PostAsJsonAsync("/api/customers", new
        {
            firstName = "Test",
            lastName = "Müşteri",
            nationalId,
            email = $"t{nationalId}@test.com"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    /// <summary>Müşteri + hesap açar; bakiye verilirse para yatırır. Hesap numarasını döner.</summary>
    public static async Task<string> CreateAccountAsync(HttpClient client, decimal balance = 0m)
    {
        var customerId = await CreateCustomerAsync(client);
        var response = await client.PostAsync($"/api/customers/{customerId}/accounts", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var accountNumber = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accountNumber").GetString()!;

        if (balance > 0)
        {
            var deposit = await PostMoneyAsync(client, "deposit", new { accountNumber, amount = balance });
            Assert.Equal(HttpStatusCode.Created, deposit.StatusCode);
        }

        return accountNumber;
    }

    public static Task<HttpResponseMessage> PostMoneyAsync(
        HttpClient client, string operation, object body, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/transactions/{operation}")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey ?? Guid.NewGuid().ToString());
        return client.SendAsync(request);
    }

    public static async Task<decimal> GetBalanceAsync(HttpClient client, string accountNumber)
    {
        var account = await client.GetFromJsonAsync<JsonElement>($"/api/accounts/{accountNumber}");
        return account.GetProperty("balance").GetDecimal();
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json);
}
