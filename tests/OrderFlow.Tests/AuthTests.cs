using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OrderFlow.Api.Contracts;

namespace OrderFlow.Tests;

public class AuthTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Register_returns_token()
    {
        var res = await Anon().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest($"u-{Guid.NewGuid():N}@test.local", Password));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var token = await res.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.False(string.IsNullOrWhiteSpace(token!.AccessToken));
        Assert.True(token.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_duplicate_email_conflicts_with_problem_details()
    {
        var email = $"dup-{Guid.NewGuid():N}@test.local";
        var client = Anon();
        (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password))).EnsureSuccessStatusCode();

        var res = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password));

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Login_with_correct_password_returns_token()
    {
        var email = $"u-{Guid.NewGuid():N}@test.local";
        var client = Anon();
        (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password))).EnsureSuccessStatusCode();

        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_unauthorized()
    {
        var email = $"u-{Guid.NewGuid():N}@test.local";
        var client = Anon();
        (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password))).EnsureSuccessStatusCode();

        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_unknown_email_is_unauthorized()
    {
        var res = await Anon().PostAsJsonAsync("/api/auth/login",
            new LoginRequest($"nobody-{Guid.NewGuid():N}@test.local", Password));

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Health_is_ok()
    {
        var res = await Anon().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}
