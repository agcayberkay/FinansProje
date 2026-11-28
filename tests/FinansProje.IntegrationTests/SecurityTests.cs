using System.Net;
using System.Net.Http.Json;
using FinansProje.IntegrationTests.Infrastructure;

namespace FinansProje.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SecurityTests(ApiFactory factory)
{
    [Fact]
    public async Task WithoutToken_Returns401ProblemDetails()
    {
        var response = await factory.CreateClient().GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task WrongPassword_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { username = ApiFactory.AdminUser, password = "yanlis" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_CanRead_ButCannotMoveMoney()
    {
        var admin = await factory.CreateAdminClientAsync();
        var viewer = await factory.CreateViewerClientAsync();
        var account = await ApiDriver.CreateAccountAsync(admin, 100m);

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync($"/api/accounts/{account}")).StatusCode);

        var deposit = await ApiDriver.PostMoneyAsync(viewer, "deposit", new { accountNumber = account, amount = 10 });
        Assert.Equal(HttpStatusCode.Forbidden, deposit.StatusCode);
        Assert.Equal(100m, await ApiDriver.GetBalanceAsync(admin, account));
    }

    [Fact]
    public async Task HealthEndpoint_IsAnonymousAndHealthy()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
