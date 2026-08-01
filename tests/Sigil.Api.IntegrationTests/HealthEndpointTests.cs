using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Sigil.Api.IntegrationTests;

/// <summary>
/// Phase 0 smoke test: the API boots and serves a request through the real pipeline.
/// Needs no database and no Docker — the Testcontainers-backed flows arrive in Phase 2.
/// </summary>
public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Health_returns_ok()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
