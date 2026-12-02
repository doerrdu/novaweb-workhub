using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using NovaWeb.WorkHub.Web.Models;
using NUnit.Framework;

namespace NovaWeb.WorkHub.Tests;

[TestFixture]
public sealed class WorkHubApiIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [TestCase("/health/live")]
    [TestCase("/health/ready")]
    public async Task HealthProbes_ReturnHttpOkAndHealthy(string endpoint)
    {
        var response = await _client.GetAsync(endpoint);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Is.EqualTo("Healthy"));
        });
    }

    [Test]
    public async Task GetSystemInfo_ReturnsApplicationMetadata()
    {
        var info = await _client.GetFromJsonAsync<SystemInfoResponse>("/api/info", JsonOptions);

        Assert.Multiple(() =>
        {
            Assert.That(info, Is.Not.Null);
            Assert.That(info!.Application, Is.EqualTo("NovaWeb WorkHub"));
            Assert.That(info.EnvironmentName, Is.Not.Empty);
            Assert.That(info.PodOrHostName, Is.Not.Empty);
        });
    }

    [Test]
    public async Task CreateAndPatchWorkItem_PersistsAcrossRequests()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            new CreateWorkItemRequest("Kubernetes Readiness-Probe testen", "SRE", WorkItemPriority.High),
            JsonOptions);

        Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var created = await createResponse.Content.ReadFromJsonAsync<WorkItem>(JsonOptions);
        Assert.That(created, Is.Not.Null);

        var patchResponse = await _client.PatchAsJsonAsync(
            $"/api/workitems/{created!.Id}/status",
            new UpdateWorkItemStatusRequest(WorkItemStatus.Done),
            JsonOptions);

        Assert.That(patchResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var updated = await patchResponse.Content.ReadFromJsonAsync<WorkItem>(JsonOptions);
        Assert.That(updated?.Status, Is.EqualTo(WorkItemStatus.Done));
    }

    [Test]
    public async Task RootPage_ServesFrontendDashboardHtml()
    {
        var response = await _client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(html, Does.Contain("NovaWeb WorkHub"));
        });
    }
}
