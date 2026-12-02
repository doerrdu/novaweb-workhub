using System.Collections.Concurrent;
using NovaWeb.WorkHub.Web.Models;

namespace NovaWeb.WorkHub.Web.Services;

public sealed class WorkItemService : IWorkItemService
{
    private readonly ConcurrentDictionary<Guid, WorkItem> _items = new();
    private readonly TimeProvider _timeProvider;

    public WorkItemService(TimeProvider? timeProvider = null, bool seedSampleData = true)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;

        if (seedSampleData)
        {
            SeedDefaults();
        }
    }

    public IReadOnlyList<WorkItem> GetAll()
    {
        return _items.Values
            .OrderByDescending(item => item.Priority)
            .ThenByDescending(item => item.CreatedAtUtc)
            .ToList();
    }

    public WorkItem Create(CreateWorkItemRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedTitle = request.Title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            throw new ArgumentException("Der Titel einer Aufgabe darf nicht leer sein.", nameof(request));
        }

        if (normalizedTitle.Length > 120)
        {
            throw new ArgumentException("Der Titel darf maximal 120 Zeichen lang sein.", nameof(request));
        }

        var normalizedOwner = string.IsNullOrWhiteSpace(request.Owner)
            ? "DevOps-Team"
            : request.Owner.Trim();

        var item = new WorkItem(
            Id: Guid.NewGuid(),
            Title: normalizedTitle,
            Owner: normalizedOwner,
            Priority: request.Priority,
            Status: WorkItemStatus.Open,
            CreatedAtUtc: _timeProvider.GetUtcNow());

        _items[item.Id] = item;
        return item;
    }

    public WorkItem? UpdateStatus(Guid id, WorkItemStatus newStatus)
    {
        while (_items.TryGetValue(id, out var existing))
        {
            var updated = existing with { Status = newStatus };
            if (_items.TryUpdate(id, updated, existing))
            {
                return updated;
            }
        }

        return null;
    }

    public WorkHubSummary GetSummary()
    {
        var snapshot = _items.Values.ToList();
        var total = snapshot.Count;
        var open = snapshot.Count(x => x.Status == WorkItemStatus.Open);
        var inProgress = snapshot.Count(x => x.Status == WorkItemStatus.InProgress);
        var done = snapshot.Count(x => x.Status == WorkItemStatus.Done);
        var completionRate = total == 0
            ? 0.0
            : Math.Round((double)done / total * 100.0, 1);

        return new WorkHubSummary(
            Total: total,
            Open: open,
            InProgress: inProgress,
            Done: done,
            CompletionRatePercent: completionRate);
    }

    private void SeedDefaults()
    {
        var now = _timeProvider.GetUtcNow();
        var initialItems = new[]
        {
            new WorkItem(
                Guid.NewGuid(),
                "Multi-Stage Dockerfile mit Non-Root-User härten",
                "DevOps Engineering",
                WorkItemPriority.High,
                WorkItemStatus.Done,
                now.AddHours(-6)),
            new WorkItem(
                Guid.NewGuid(),
                "NUnit- und Integrations-Tests als CI Quality Gate aktivieren",
                "Backend & QA",
                WorkItemPriority.High,
                WorkItemStatus.InProgress,
                now.AddHours(-3)),
            new WorkItem(
                Guid.NewGuid(),
                "Rolling-Update-Strategie für Production-Cluster verifizieren",
                "Platform Team",
                WorkItemPriority.Medium,
                WorkItemStatus.Open,
                now.AddHours(-1))
        };

        foreach (var item in initialItems)
        {
            _items[item.Id] = item;
        }
    }
}
