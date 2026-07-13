using System.Net.Http.Json;
using LinkPulse.Client.Models;

namespace LinkPulse.Client.Services;

/// <summary>
/// Thin wrapper around <see cref="HttpClient"/> for talking to the LinkPulse API.
/// </summary>
public class LinkApiClient
{
    private readonly HttpClient _http;

    public LinkApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<(ShortLinkResponse? Link, string? Error)> CreateShortLinkAsync(string url)
    {
        var response = await _http.PostAsJsonAsync("api/links", new CreateShortLinkRequest(url));

        if (!response.IsSuccessStatusCode)
        {
            var error = await TryReadErrorAsync(response);
            return (null, error ?? $"Falha ao criar o link (HTTP {(int)response.StatusCode}).");
        }

        var link = await response.Content.ReadFromJsonAsync<ShortLinkResponse>();
        return (link, null);
    }

    public async Task<List<ShortLinkSummaryResponse>> GetLinksAsync()
    {
        var links = await _http.GetFromJsonAsync<List<ShortLinkSummaryResponse>>("api/links");
        return links ?? new List<ShortLinkSummaryResponse>();
    }

    public async Task<LinkStatsResponse?> GetStatsAsync(string code)
    {
        var response = await _http.GetAsync($"api/links/{code}/stats");
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<LinkStatsResponse>();
    }

    private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
            return payload?.Error;
        }
        catch
        {
            return null;
        }
    }
}
