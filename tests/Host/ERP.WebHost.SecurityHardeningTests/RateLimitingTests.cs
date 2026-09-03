using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace ERP.WebHost.SecurityHardeningTests;

public sealed class RateLimitingTests
{
    [Fact]
    public async Task AuthPolicy_ExceedingPermitLimit_Returns429WithRetryAfter()
    {
        const int permitLimit = 3;
        using var server = await TestHostFactory.CreateAsync(authPermitLimit: permitLimit, authWindowSeconds: 60);
        using var client = server.CreateClient();

        for (var i = 0; i < permitLimit; i++)
        {
            var response = await client.PostAsync("/api/v1/core/auth/login", content: null);
            response.StatusCode.Should().Be(HttpStatusCode.OK, "the first {0} requests are within the auth policy's permit limit", permitLimit);
        }

        var rejected = await client.PostAsync("/api/v1/core/auth/login", content: null);

        rejected.StatusCode.Should().Be((HttpStatusCode)StatusCodes.Status429TooManyRequests);
        rejected.Headers.RetryAfter.Should().NotBeNull();

        var body = await rejected.Content.ReadAsStringAsync();
        body.Should().Contain("RATE_LIMIT_EXCEEDED");
    }

    [Fact]
    public async Task GlobalPolicy_ExceedingPermitLimit_Returns429()
    {
        const int permitLimit = 2;
        using var server = await TestHostFactory.CreateAsync(globalPermitLimit: permitLimit, globalWindowSeconds: 60);
        using var client = server.CreateClient();

        for (var i = 0; i < permitLimit; i++)
        {
            var response = await client.GetAsync("/api/v1/ping");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var rejected = await client.GetAsync("/api/v1/ping");

        rejected.StatusCode.Should().Be((HttpStatusCode)StatusCodes.Status429TooManyRequests);
    }

    [Fact]
    public async Task AuthPolicy_WithinPermitLimit_DoesNotAffectUnrelatedEndpoint()
    {
        using var server = await TestHostFactory.CreateAsync(authPermitLimit: 1, globalPermitLimit: 1000);
        using var client = server.CreateClient();

        await client.PostAsync("/api/v1/core/auth/login", content: null);
        var authRejected = await client.PostAsync("/api/v1/core/auth/login", content: null);
        authRejected.StatusCode.Should().Be((HttpStatusCode)StatusCodes.Status429TooManyRequests);

        // The stricter "auth" policy is scoped to its own endpoint - unrelated traffic is unaffected.
        var pingResponse = await client.GetAsync("/api/v1/ping");
        pingResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
