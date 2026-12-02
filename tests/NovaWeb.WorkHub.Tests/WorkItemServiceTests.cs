using NovaWeb.WorkHub.Web.Models;
using NovaWeb.WorkHub.Web.Services;
using NUnit.Framework;

namespace NovaWeb.WorkHub.Tests;

[TestFixture]
public sealed class WorkItemServiceTests
{
    [Test]
    public void Create_WithValidRequest_AddsOpenWorkItemAndTrimsTitle()
    {
        var service = new WorkItemService(seedSampleData: false);

        var created = service.Create(new CreateWorkItemRequest(
            Title: "  Deployment-Pipeline dokumentieren  ",
            Owner: "QA-Team",
            Priority: WorkItemPriority.High));

        Assert.Multiple(() =>
        {
            Assert.That(created.Title, Is.EqualTo("Deployment-Pipeline dokumentieren"));
            Assert.That(created.Owner, Is.EqualTo("QA-Team"));
            Assert.That(created.Priority, Is.EqualTo(WorkItemPriority.High));
            Assert.That(created.Status, Is.EqualTo(WorkItemStatus.Open));
            Assert.That(service.GetAll(), Has.Count.EqualTo(1));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_WithBlankTitle_ThrowsArgumentException(string invalidTitle)
    {
        var service = new WorkItemService(seedSampleData: false);

        Assert.That(
            () => service.Create(new CreateWorkItemRequest(invalidTitle, "Dev")),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Create_WithoutOwner_AssignsDefaultDevOpsTeam()
    {
        var service = new WorkItemService(seedSampleData: false);

        var created = service.Create(new CreateWorkItemRequest("Container-Scan aktivieren", ""));

        Assert.That(created.Owner, Is.EqualTo("DevOps-Team"));
    }

    [Test]
    public void UpdateStatus_AndGetSummary_CalculatesCompletionRateCorrectly()
    {
        var service = new WorkItemService(seedSampleData: false);
        var first = service.Create(new CreateWorkItemRequest("Task 1", "Dev"));
        var second = service.Create(new CreateWorkItemRequest("Task 2", "Ops"));

        var updatedFirst = service.UpdateStatus(first.Id, WorkItemStatus.Done);
        var updatedSecond = service.UpdateStatus(second.Id, WorkItemStatus.InProgress);
        var summary = service.GetSummary();

        Assert.Multiple(() =>
        {
            Assert.That(updatedFirst?.Status, Is.EqualTo(WorkItemStatus.Done));
            Assert.That(updatedSecond?.Status, Is.EqualTo(WorkItemStatus.InProgress));
            Assert.That(summary.Total, Is.EqualTo(2));
            Assert.That(summary.Done, Is.EqualTo(1));
            Assert.That(summary.InProgress, Is.EqualTo(1));
            Assert.That(summary.Open, Is.EqualTo(0));
            Assert.That(summary.CompletionRatePercent, Is.EqualTo(50.0));
        });
    }

    [Test]
    public void UpdateStatus_WithUnknownId_ReturnsNull()
    {
        var service = new WorkItemService(seedSampleData: false);

        var result = service.UpdateStatus(Guid.NewGuid(), WorkItemStatus.Done);

        Assert.That(result, Is.Null);
    }
}
