using System.Net.Http.Headers;
using System.Net.Http.Json;
using OrderFlow.Api.Contracts;

namespace OrderFlow.Tests;

public abstract class ApiTestBase(ApiFactory factory)
{
    protected const string Password = "Passw0rd!xyz";

    protected HttpClient Anon() => factory.CreateClient();

    protected async Task<HttpClient> UserAsync()
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest($"u-{Guid.NewGuid():N}@test.local", Password));
        res.EnsureSuccessStatusCode();
        return WithToken(client, await res.Content.ReadFromJsonAsync<TokenResponse>());
    }

    protected async Task<HttpClient> AdminAsync()
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.AdminEmail, ApiFactory.AdminPassword));
        res.EnsureSuccessStatusCode();
        return WithToken(client, await res.Content.ReadFromJsonAsync<TokenResponse>());
    }

    protected static HttpClient WithToken(HttpClient client, TokenResponse? token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    protected async Task<ProductResponse> NewProductAsync(HttpClient admin, int stock, decimal price = 10m)
    {
        var res = await admin.PostAsJsonAsync("/api/products",
            new CreateProductRequest($"SKU-{Guid.NewGuid():N}", "Test product", price, stock));
        Assert.Equal(System.Net.HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<ProductResponse>())!;
    }

    protected async Task<int> StockAsync(Guid productId)
    {
        var res = await Anon().GetAsync($"/api/products/{productId}");
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<ProductResponse>())!.Stock;
    }

    protected static CreateOrderRequest Order(params (Guid ProductId, int Quantity)[] lines) =>
        new(lines.Select(l => new OrderLineRequest(l.ProductId, l.Quantity)).ToList());
}
