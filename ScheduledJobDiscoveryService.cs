using EPiServer.DataAbstraction;

namespace Nergard.ScheduledJobVisibility;

/// <summary>
/// Returns built-in Optimizely scheduled jobs with their GUIDs and names.
/// Inject this service to discover which job GUIDs to pass to <see cref="ServiceCollectionExtensions.HideScheduledJobs"/>.
/// </summary>
public interface IScheduledJobDiscovery
{
    /// <summary>
    /// Lists all built-in Optimizely scheduled jobs (i.e. those in the EPiServer.* namespace).
    /// Custom project jobs are excluded.
    /// </summary>
    IReadOnlyList<ScheduledJobInfo> ListBuiltInJobs();
}

/// <param name="Id">The stable database GUID — use this in <c>HideScheduledJobs(opts => opts.Hide(...))</c>.</param>
/// <param name="Name">Display name shown in the Optimizely admin UI.</param>
/// <param name="TypeName">Assembly-qualified type name, useful for confirming which assembly owns the job.</param>
/// <param name="IsHidden">Whether the job is currently hidden from the admin UI.</param>
public record ScheduledJobInfo(Guid Id, string Name, string TypeName, bool IsHidden);

internal class ScheduledJobDiscoveryService : IScheduledJobDiscovery
{
    private readonly IScheduledJobRepository _repository;

    public ScheduledJobDiscoveryService(IScheduledJobRepository repository)
    {
        _repository = repository;
    }

    public IReadOnlyList<ScheduledJobInfo> ListBuiltInJobs()
    {
        return _repository.List()
            .Where(j => IsBuiltInJob(j.TypeName))
            .OrderBy(j => j.Name)
            .Select(j => new ScheduledJobInfo(j.ID, j.Name, j.TypeName, j.Hidden))
            .ToList();
    }

    // Built-in Optimizely jobs live in the EPiServer.* namespace family.
    // Custom project jobs use customer-specific namespaces and are excluded.
    internal static bool IsBuiltInJob(string typeName) =>
        typeName?.StartsWith("EPiServer.", StringComparison.OrdinalIgnoreCase) == true;
}
