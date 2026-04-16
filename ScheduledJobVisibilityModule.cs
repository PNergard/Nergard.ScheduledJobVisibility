using EPiServer.DataAbstraction;
using EPiServer.Framework;
using EPiServer.Framework.Initialization;
using EPiServer.ServiceLocation;
using Microsoft.Extensions.Logging;

namespace Nergard.ScheduledJobVisibility;

/// <summary>
/// Initializable module that applies the hidden-job configuration on each application start.
/// Runs after Optimizely's scheduler has synced jobs to the database, so changes take effect
/// even when a job has never been seen before on this environment.
/// </summary>
[InitializableModule]
[ModuleDependency(typeof(EPiServer.Web.InitializationModule))]
public class ScheduledJobVisibilityModule : IInitializableModule
{
    public void Initialize(InitializationEngine context)
    {
        // Subscribe to InitComplete rather than running inline.
        // Optimizely's SchedulerInitialization syncs the jobs table during InitComplete,
        // so by hooking here we are guaranteed the rows exist before we try to modify them.
        context.InitComplete += OnInitComplete;
    }

    public void Uninitialize(InitializationEngine context)
    {
        context.InitComplete -= OnInitComplete;
    }

    private static void OnInitComplete(object sender, EventArgs e)
    {
        var repository = ServiceLocator.Current.GetInstance<IScheduledJobRepository>();
        var logger = ServiceLocator.Current.GetInstance<ILogger<ScheduledJobVisibilityModule>>();

        LogBuiltInJobs(repository, logger);

        // Apply hide configuration only when HideScheduledJobs() was called in startup.
        // TryGetExistingInstance returns false (and leaves options null) when not registered,
        // so the module is safe to load even if the startup call is commented out.
        if (ServiceLocator.Current.TryGetExistingInstance<ScheduledJobVisibilityOptions>(out var options)
            && options.JobsToHide.Count > 0)
        {
            ApplyHiddenJobs(repository, logger, options);
        }
    }

    private static void ApplyHiddenJobs(
        IScheduledJobRepository repository,
        ILogger logger,
        ScheduledJobVisibilityOptions options)
    {
        foreach (var entry in options.JobsToHide)
        {
            var job = repository.Get(entry.Id);

            if (job is null)
            {
                logger.LogWarning(
                    "HideScheduledJobs: job {Id} ({Description}) was not found in the database.",
                    entry.Id,
                    string.IsNullOrEmpty(entry.Description) ? "no description" : entry.Description);
                continue;
            }

            if (!job.Hidden)
            {
                job.Hidden = true;
                repository.Save(job);
                logger.LogInformation(
                    "HideScheduledJobs: hidden '{Name}' ({Id}).",
                    job.Name,
                    job.ID);
            }
        }
    }

    private static void LogBuiltInJobs(IScheduledJobRepository repository, ILogger logger)
    {
        var builtIn = repository.List()
            .Where(j => ScheduledJobDiscoveryService.IsBuiltInJob(j.TypeName))
            .OrderBy(j => j.Name)
            .ToList();

        logger.LogInformation(
            "=== Built-in Optimizely scheduled jobs ({Count} found) — copy the GUIDs you want to hide ===",
            builtIn.Count);

        foreach (var job in builtIn)
        {
            logger.LogInformation(
                "  [{Status}] {Name} — {Id}",
                job.Hidden ? "HIDDEN " : "VISIBLE",
                job.Name,
                job.ID);
        }

        logger.LogInformation("=== End of built-in job list ===");
    }
}
