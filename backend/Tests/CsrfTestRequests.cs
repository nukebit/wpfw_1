using System.Net.Http.Json;

namespace PortfolioApi.Tests;

internal static class CsrfTestRequests
{
    public static async Task<HttpResponseMessage> PostWithCsrfAsync<T>(this HttpClient client, string path, T body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        return await client.SendWithCsrfAsync(request);
    }

    public static async Task<HttpResponseMessage> SendWithCsrfAsync(this HttpClient client, HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, path);
        return await client.SendWithCsrfAsync(request);
    }

    public static async Task<HttpResponseMessage> SendWithCsrfAsync(this HttpClient client, HttpRequestMessage request)
    {
        var response = await client.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
        Assert.False(string.IsNullOrEmpty(response?.Token));
        request.Headers.Add("X-CSRF-Token", response!.Token);
        return await client.SendAsync(request);
    }

    private sealed record CsrfResponse(string Token);
}
