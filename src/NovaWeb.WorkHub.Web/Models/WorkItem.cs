namespace NovaWeb.WorkHub.Web.Models;

public enum WorkItemStatus
{
    Open,
    InProgress,
    Done
}

public enum WorkItemPriority
{
    Low,
    Medium,
    High
}

public sealed record WorkItem(
    Guid Id,
    string Title,
    string Owner,
    WorkItemPriority Priority,
    WorkItemStatus Status,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateWorkItemRequest(
    string Title,
    string Owner,
    WorkItemPriority Priority = WorkItemPriority.Medium);

public sealed record UpdateWorkItemStatusRequest(WorkItemStatus Status);

public sealed record WorkHubSummary(
    int Total,
    int Open,
    int InProgress,
    int Done,
    double CompletionRatePercent);

public sealed record SystemInfoResponse(
    string Application,
    string EnvironmentName,
    string Version,
    string PodOrHostName,
    DateTimeOffset TimestampUtc);
