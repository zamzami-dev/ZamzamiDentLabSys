using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace API.IntegrationTests;

/// <summary>
/// Live smoke tests that run against a real, already-running API instance.
/// They are gated by the DENTLAB_API_URL environment variable so a normal unit-test
/// run never depends on a server. Example:
///
///   $env:DENTLAB_API_URL = "http://localhost:5001"
///   dotnet test tests/API.IntegrationTests/API.IntegrationTests.csproj
///
/// The suite only asserts behaviour that must hold in every environment
/// (authentication challenge, routing, payload validation) and never mutates data.
/// </summary>
[TestClass]
public class LiveApiSmokeTests
{
    private static HttpClient? _client;

    private static HttpClient Client
    {
        get
        {
            if (_client != null) return _client;

            var baseUrl = Environment.GetEnvironmentVariable("DENTLAB_API_URL");
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                Assert.Inconclusive(
                    "Set DENTLAB_API_URL (e.g. http://localhost:5001) to run the live API smoke tests.");
            }

            _client = new HttpClient
            {
                BaseAddress = new Uri(baseUrl!.TrimEnd('/') + "/"),
                Timeout = TimeSpan.FromSeconds(30)
            };
            _client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            return _client;
        }
    }

    [TestMethod]
    public async Task Api_is_reachable()
    {
        var response = await Client.GetAsync("api/auth/login");
        Assert.AreNotEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [TestMethod]
    public async Task Financial_balances_endpoint_requires_authentication()
    {
        var response = await Client.GetAsync("api/balances/summary");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Financial_invoices_endpoint_requires_authentication()
    {
        var response = await Client.GetAsync("api/invoices");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Login_with_empty_payload_is_rejected_with_400()
    {
        var response = await Client.PostAsJsonAsync("api/auth/login", new { });
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Login_with_invalid_credentials_is_rejected()
    {
        var response = await Client.PostAsJsonAsync("api/auth/login", new
        {
            userName = "definitely-not-a-user",
            password = "definitely-not-a-password"
        });

        // Invalid credentials must be 401, never 403.
        Assert.AreEqual(
            HttpStatusCode.Unauthorized,
            response.StatusCode,
            $"Expected 401 for invalid credentials but got {(int)response.StatusCode}.");
    }

    [TestMethod]
    public async Task Protected_endpoint_with_garbage_token_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/invoices");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-real-token");

        var response = await Client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Unknown_route_returns_404()
    {
        var response = await Client.GetAsync("api/this-route-does-not-exist");
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Login_error_payload_is_json()
    {
        var response = await Client.PostAsJsonAsync("api/auth/login", new { });
        var body = await response.Content.ReadAsStringAsync();

        Assert.IsFalse(string.IsNullOrWhiteSpace(body), "Validation errors should return a body.");
        using var document = JsonDocument.Parse(body);
        Assert.AreNotEqual(JsonValueKind.Undefined, document.RootElement.ValueKind);
    }
}
