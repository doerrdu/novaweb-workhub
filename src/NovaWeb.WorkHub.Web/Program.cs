using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NovaWeb.WorkHub.Web.Models;
using NovaWeb.WorkHub.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IWorkItemService, WorkItemService>();

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("WorkHub process is alive."), tags: ["live"])
    .AddCheck<WorkItemStoreReadinessCheck>("workitem-store", tags: ["ready"]);

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapGet("/api/info", (IConfiguration config, TimeProvider timeProvider) =>
{
    var environmentLabel = config["APP_ENVIRONMENT"]
        ?? app.Environment.EnvironmentName;
    var version = config["APP_VERSION"] ?? "1.0.0-local";

    return Results.Ok(new SystemInfoResponse(
        Application: "NovaWeb WorkHub",
        EnvironmentName: environmentLabel,
        Version: version,
        PodOrHostName: Environment.MachineName,
        TimestampUtc: timeProvider.GetUtcNow()));
});

app.MapGet("/api/workitems", (IWorkItemService service) =>
    Results.Ok(new
    {
        summary = service.GetSummary(),
        items = service.GetAll()
    }));

app.MapPost("/api/workitems", (CreateWorkItemRequest request, IWorkItemService service) =>
{
    try
    {
        var created = service.Create(request);
        return Results.Created($"/api/workitems/{created.Id}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPatch("/api/workitems/{id:guid}/status", (Guid id, UpdateWorkItemStatusRequest request, IWorkItemService service) =>
{
    var updated = service.UpdateStatus(id, request.Status);
    return updated is not null
        ? Results.Ok(updated)
        : Results.NotFound(new { error = $"Aufgabe {id} wurde nicht gefunden." });
});

app.Run();

public partial class Program;

internal sealed class WorkItemStoreReadinessCheck(IWorkItemService service) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        _ = service.GetSummary();
        return Task.FromResult(HealthCheckResult.Healthy("In-memory store is ready."));
    }
}
