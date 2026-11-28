using System.Net;
using System.Net.Http.Json;
using FinansProje.IntegrationTests.Infrastructure;

namespace FinansProje.IntegrationTests;

[Collection(ApiCollection.Name)]
public class CustomerAccountTests(ApiFactory factory)
{
    [Fact]
    public async Task CreateCustomer_Returns201WithLocationAndMaskedNationalId()
    {
        var client = await factory.CreateAdminClientAsync();
        var nationalId = ApiDriver.NewNationalId();

        var response = await client.PostAsJsonAsync("/api/customers", new
        {
            firstName = "Ayşe",
            lastName = "Demir",
            nationalId,
            email = $"AYSE{nationalId}@Test.com"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var body = await response.ReadJsonAsync();
        Assert.Equal($"{nationalId[..3]}******{nationalId[^2..]}", body.GetProperty("nationalIdMasked").GetString());
        Assert.Equal($"ayse{nationalId}@test.com", body.GetProperty("email").GetString());
    }

    [Fact]
    public async Task DuplicateNationalId_Returns409()
    {
        var client = await factory.CreateAdminClientAsync();
        var nationalId = ApiDriver.NewNationalId();
        var request = new { firstName = "A", lastName = "B", nationalId, email = $"a{nationalId}@test.com" };
        await client.PostAsJsonAsync("/api/customers", request);

        var duplicate = await client.PostAsJsonAsync("/api/customers", request with { email = $"b{nationalId}@test.com" });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("NATIONAL_ID_EXISTS", (await duplicate.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task InvalidCustomer_Returns400WithFieldErrors()
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/customers",
            new { firstName = "", lastName = "B", nationalId = "12345678901", email = "bozuk" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("NationalId", out _));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("FirstName", out _));
    }

    [Fact]
    public async Task UnknownCustomer_Returns404()
    {
        var client = await factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/customers/987654321")).StatusCode);
    }

    [Fact]
    public async Task PassiveCustomer_CannotOpenAccount_Returns422()
    {
        var client = await factory.CreateAdminClientAsync();
        var customerId = await ApiDriver.CreateCustomerAsync(client);
        await client.PatchAsJsonAsync($"/api/customers/{customerId}/status", new { isActive = false });

        var response = await client.PostAsync($"/api/customers/{customerId}/accounts", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("CUSTOMER_NOT_ACTIVE", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task CustomerList_IsPagedWithMaxPageSize()
    {
        var client = await factory.CreateAdminClientAsync();
        await ApiDriver.CreateCustomerAsync(client);

        var page = await client.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/customers?page=1&pageSize=500");

        Assert.Equal(100, page.GetProperty("pageSize").GetInt32());
        Assert.True(page.GetProperty("totalCount").GetInt32() >= 1);
    }
}
