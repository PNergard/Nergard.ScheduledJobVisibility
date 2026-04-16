# Nergard.ScheduledJobVisibility

Hides selected built-in Optimizely CMS scheduled jobs from the admin UI while keeping them running on their normal schedule.

## Background

Optimizely CMS stores scheduled jobs in `tblScheduledItem`. The admin UI list endpoint filters on `WHERE Hidden = 0`, so any job with `Hidden = true` simply disappears from the list — it still executes on schedule, it just isn't visible to administrators.

For custom jobs you own, you can set `Hidden = true` directly on the `[ScheduledPlugIn]` attribute. For **built-in Optimizely jobs** you don't own (e.g. *Trim content versions*, *Remove unrelated content assets*), the attribute is not yours to change. This library lets you flip the database flag for those jobs at startup via configuration.

## How it works

An `IInitializableModule` hooks into `InitComplete` — the point at which Optimizely's own scheduler has already synced the jobs table — and sets `Hidden = true` on the configured jobs. Because the `[ScheduledPlugIn]` attribute on built-in jobs has `Hidden = null` (the default), Optimizely's sync logic preserves the database value on subsequent restarts, so the change is permanent until you remove it from configuration.

## Setup

### Step 1 — Discover job GUIDs

Add the following to `ConfigureServices` in `Startup.cs` (or `Program.cs`):

```csharp
services.HideScheduledJobs(_ => { });
```

Start the application and search the log output for:

```
=== Built-in Optimizely scheduled jobs
```

All built-in job names and their database GUIDs are listed there, for example:

```
[VISIBLE] Remove unrelated content assets — e652f3bd-f550-40e8-8743-2c39cda651dc
[VISIBLE] Trim content versions           — 656e747e-b2cb-4930-83dc-5d8d97aeaabb
```

### Step 2 — Configure the jobs to hide

Replace the discovery call with the real configuration:

```csharp
services.HideScheduledJobs(opts => opts
    .Hide(new Guid("e652f3bd-f550-40e8-8743-2c39cda651dc"), "Remove unrelated content assets")
    .Hide(new Guid("656e747e-b2cb-4930-83dc-5d8d97aeaabb"), "Trim content versions"));
```

Deploy. On the next startup the module sets `Hidden = true` for both jobs and logs:

```
HideScheduledJobs: hidden 'Remove unrelated content assets' (e652f3bd-...).
HideScheduledJobs: hidden 'Trim content versions' (656e747e-...).
```

The jobs are now gone from the Optimizely scheduled jobs list but continue running on their configured schedule.

## Discovering GUIDs programmatically

`IScheduledJobDiscovery` is registered as a scoped service when you call `HideScheduledJobs`. Inject it anywhere to get the same list at runtime:

```csharp
public class MyController : Controller
{
    private readonly IScheduledJobDiscovery _discovery;

    public MyController(IScheduledJobDiscovery discovery)
        => _discovery = discovery;

    public IActionResult Index()
    {
        var jobs = _discovery.ListBuiltInJobs();
        // jobs: IReadOnlyList<ScheduledJobInfo>
        // each entry: Id, Name, TypeName, IsHidden
        return Json(jobs);
    }
}
```

## Important notes

**Built-in jobs vs. custom jobs**

| Scenario | Recommended approach |
|---|---|
| Built-in Optimizely job | Use this library — configure by GUID in startup |
| Your own custom job | Set `Hidden = true` on `[ScheduledPlugIn]` directly |

**`Hidden` vs. `Enabled`**

- `Hidden = true` — job is invisible in the admin UI but runs on schedule
- `IsEnabled = false` — job is visible (unless also hidden) and does **not** run on schedule

These are independent flags. This library only touches `Hidden`.

**Restart behaviour**

The module re-applies configuration on every startup. If you remove a GUID from the options and restart, the database row keeps its current `Hidden` value — the flag is not automatically reset to `false`. To un-hide a job, call `IScheduledJobRepository.Save(job)` with `Hidden = false`, or update the row directly in `tblScheduledItem`.

## Files

| File | Purpose |
|---|---|
| `ServiceCollectionExtensions.cs` | `services.HideScheduledJobs(...)` extension |
| `ScheduledJobVisibilityOptions.cs` | Options with fluent `.Hide(guid, description)` |
| `ScheduledJobVisibilityModule.cs` | `IInitializableModule` — applies the configuration at startup |
| `ScheduledJobDiscoveryService.cs` | `IScheduledJobDiscovery` — lists built-in jobs with GUIDs |

## License

MIT
