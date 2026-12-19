using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BlaBlaDinner.Api.IntegrationTests.Infrastructure;

public static class HttpHelpers
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static HttpRequestMessage Request(
        HttpMethod method, string path, object? body = null, string? token = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    public static HttpRequestMessage Post(string path, object? body = null, string? token = null) =>
        Request(HttpMethod.Post, path, body, token);

    public static HttpRequestMessage Put(string path, object? body = null, string? token = null) =>
        Request(HttpMethod.Put, path, body, token);

    public static HttpRequestMessage Get(string path, string? token = null) =>
        Request(HttpMethod.Get, path, null, token);

    public static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(content);
    }

    public static async Task<bool> HasErrorCodeAsync(
        HttpResponseMessage response, string code)
    {
        using var json = await ReadJsonAsync(response);
        return json.RootElement.TryGetProperty("errorCodes", out var codes) &&
               codes.EnumerateArray().Any(item => item.GetString() == code);
    }

    public static async Task<IReadOnlyList<string>> ReadValidationFieldsAsync(
        HttpResponseMessage response)
    {
        using var json = await ReadJsonAsync(response);
        if (!json.RootElement.TryGetProperty("errors", out var errors))
        {
            return [];
        }

        return errors.EnumerateObject()
            .Select(property => property.Name)
            .ToList();
    }
}
