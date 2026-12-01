using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace PortfolioApi.Tests;

// These requests must be rejected before any database-dependent action runs.
public sealed class AnonymousRequestTests : IClassFixture<AnonymousApiFactory>
{
    private readonly AnonymousApiFactory factory;
    public AnonymousRequestTests(AnonymousApiFactory factory) => this.factory = factory;

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/logout")]
    [InlineData("POST", "/api/projects")]
    [InlineData("PUT", "/api/projects/1")]
    [InlineData("DELETE", "/api/projects/1")]
    [InlineData("POST", "/api/blogposts")]
    [InlineData("PUT", "/api/blogposts/1")]
    [InlineData("DELETE", "/api/blogposts/1")]
    public async Task ProtectedRoute_WithoutCookie_Returns401InsteadOfRedirect(string method, string path)
    {
        using var client = factory.CreateApiClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Theory]
    [InlineData("register")]
    [InlineData("login")]
    public async Task AuthenticationWrite_WithoutCsrfToken_IsRejectedBeforeAccessingDatabase(string action)
    {
        using var client = factory.CreateApiClient();
        using var response = await client.PostAsJsonAsync($"/api/auth/{action}",
            new { Email = "csrf@example.test", Password = PortfolioApiFactory.CreateTestPassword() });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CsrfTokenEndpoint_SetsAnHttpOnlySecureCookieAndDisablesCaching()
    {
        using var client = factory.CreateApiClient();
        using var response = await client.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie =>
            cookie.StartsWith("Portfolio.Csrf=", StringComparison.Ordinal) &&
            cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase) &&
            cookie.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class AnonymousApiFactory : WebApplicationFactory<Program>
{
    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(Path.Combine(PortfolioApiFactory.RepositoryRoot, "backend"));
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
            services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }
}
