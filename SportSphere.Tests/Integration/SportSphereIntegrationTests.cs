
using System.Net;
using NUnit.Framework;

namespace SportSphere.Tests.Integration;

[TestFixture]
public class SportSphereIntegrationTests
{
    private SportSphereWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        _factory = new SportSphereWebApplicationFactory();

        _client = _factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing
                .WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
    }

    [Test]
    public async Task HomePage_WithoutAuthentication_ReturnsSuccess()
    {
        var response = await _client.GetAsync("/Home/Index");

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task AdminMatchCreate_AnonymousUser_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/Matches/Create");

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized),
            $"Unexpected response: {responseBody}");
    }
    [Test]
    public async Task AdminMatchCreate_NormalUser_ReturnsForbidden()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/Matches/Create");

        request.Headers.Add("X-Test-Role", "NormalUser");

        var response = await _client.SendAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task AdminMatchCreate_AdminUser_CanAccess()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/Matches/Create");

        request.Headers.Add("X-Test-Role", "Admin");

        var response = await _client.SendAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK));
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
