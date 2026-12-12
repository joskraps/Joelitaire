using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Joelitaire.Integration.Tests;

internal static class ApiResponses
{
    internal const string Password = "joelitaire-test-password";

    internal static async Task<JsonElement> JsonAsync(this HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using (response)
        {
            Assert.Equal(expected, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }

    internal static async Task RegisterAsync(this HttpClient client, string? username = null)
    {
        username ??= "player_" + Guid.NewGuid().ToString("N")[..12];
        await (await client.PostAsJsonAsync("/api/account/register", new { username, password = Password })).JsonAsync();
    }

    internal static async Task StatusAsync(this Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        Assert.Equal(expected, response.StatusCode);
    }
}
