using FluentAssertions;

namespace ERP.WebHost.SecurityHardeningTests;

public sealed class SecurityHeadersTests
{
    [Fact]
    public async Task EveryResponse_IncludesBaselineSecurityHeaders()
    {
        using var server = await TestHostFactory.CreateAsync();
        using var client = server.CreateClient();

        var response = await client.GetAsync("/api/v1/ping");

        response.Headers.TryGetValues("X-Content-Type-Options", out var contentTypeOptions).Should().BeTrue();
        contentTypeOptions!.Should().ContainSingle().Which.Should().Be("nosniff");

        response.Headers.TryGetValues("X-Frame-Options", out var frameOptions).Should().BeTrue();
        frameOptions!.Should().ContainSingle().Which.Should().Be("DENY");

        response.Headers.TryGetValues("Referrer-Policy", out var referrerPolicy).Should().BeTrue();
        referrerPolicy!.Should().ContainSingle().Which.Should().Be("strict-origin-when-cross-origin");

        response.Headers.TryGetValues("Permissions-Policy", out var permissionsPolicy).Should().BeTrue();
        permissionsPolicy!.Should().ContainSingle();

        response.Headers.TryGetValues("Content-Security-Policy", out var csp).Should().BeTrue();
        csp!.Should().ContainSingle().Which.Should().Contain("default-src 'self'");
    }

    [Fact]
    public async Task HttpRequest_DoesNotReceiveHstsHeader()
    {
        using var server = await TestHostFactory.CreateAsync();
        using var client = server.CreateClient();
        client.BaseAddress = new Uri("http://localhost/");

        var response = await client.GetAsync("/api/v1/ping");

        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task HttpsRequest_ReceivesHstsHeader()
    {
        using var server = await TestHostFactory.CreateAsync();
        using var client = server.CreateClient();
        client.BaseAddress = new Uri("https://localhost/");

        var response = await client.GetAsync("/api/v1/ping");

        response.Headers.TryGetValues("Strict-Transport-Security", out var hsts).Should().BeTrue();
        hsts!.Should().ContainSingle().Which.Should().Contain("max-age=31536000");
    }
}
