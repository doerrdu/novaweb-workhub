using NovaWeb.WorkHub.Web.Models;

namespace NovaWeb.WorkHub.Web.Services;

public interface IWorkItemService
{
    IReadOnlyList<WorkItem> GetAll();

    WorkItem Create(CreateWorkItemRequest request);

    WorkItem? UpdateStatus(Guid id, WorkItemStatus newStatus);

    WorkHubSummary GetSummary();
}
