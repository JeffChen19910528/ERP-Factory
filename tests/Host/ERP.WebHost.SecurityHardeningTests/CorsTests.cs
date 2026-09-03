using System.Net;
using FluentAssertions;

namespace ERP.WebHost.SecurityHardeningTests;

public sealed class CorsTests
{
    [Fact]
    public async Task AllowListedOrigin_ReceivesAccessControlAllowOriginHeader()
    {
        using var server = await TestHostFactory.CreateAsync(allowedOrigins: [TestHostFactory.AllowedOrigin]);
        using var client = server.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/ping");
        request.Headers.Add("Origin", TestHostFactory.AllowedOrigin);

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values).Should().BeTrue();
        values!.Should().ContainSingle().Which.Should().Be(TestHostFactory.AllowedOrigin);
    }

    [Fact]
    public async Task NonAllowListedOrigin_DoesNotReceiveAccessControlAllowOriginHeader()
    {
        using var server = await TestHostFactory.CreateAsync(allowedOrigins: [TestHostFactory.AllowedOrigin]);
        using var client = server.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/ping");
        request.Headers.Add("Origin", "https://not-allow-listed.example.com");

        var response = await client.SendAsync(request);

        // The server-side CORS middleware does not block the simple GET outright (a real browser
        // would refuse to expose the response to script without the header) - the important
        // assertion is that no Access-Control-Allow-Origin header is emitted for this Origin.
        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task PreflightFromNonAllowListedOrigin_IsRejected()
    {
        using var server = await TestHostFactory.CreateAsync(allowedOrigins: [TestHostFactory.AllowedOrigin]);
        using var client = server.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/ping");
        request.Headers.Add("Origin", "https://not-allow-listed.example.com");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }
}
