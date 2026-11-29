using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace STOM.App.Services;

public static class HttpClientCredentialExtensions
{
    public static async Task<T?> GetFromJsonWithCredentialsAsync<T>(
        this HttpClient httpClient,
        string requestUri,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }

    public static async Task<HttpResponseMessage> PostAsJsonWithCredentialsAsync<T>(
        this HttpClient httpClient,
        string requestUri,
        T value,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(value)
        };
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

        return await httpClient.SendAsync(request, cancellationToken);
    }

    public static async Task<HttpResponseMessage> PostWithCredentialsAsync(
        this HttpClient httpClient,
        string requestUri,
        HttpContent? content = null,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = content
        };
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

        return await httpClient.SendAsync(request, cancellationToken);
    }
}
