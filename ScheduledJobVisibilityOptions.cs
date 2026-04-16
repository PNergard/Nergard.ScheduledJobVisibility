namespace Nergard.ScheduledJobVisibility;

public class ScheduledJobVisibilityOptions
{
    internal List<HiddenJobEntry> JobsToHide { get; } = new();

    /// <summary>
    /// Marks a scheduled job as hidden in the Optimizely admin UI.
    /// The job continues to run on its configured schedule — it just disappears from the list.
    /// </summary>
    /// <param name="jobId">
    /// The GUID of the job as stored in the database.
    /// Use <see cref="IScheduledJobDiscovery.ListBuiltInJobs"/> to discover GUIDs.
    /// </param>
    /// <param name="description">
    /// Optional label used in log output to identify the job without looking up the GUID.
    /// </param>
    public ScheduledJobVisibilityOptions Hide(Guid jobId, string description = "")
    {
        JobsToHide.Add(new HiddenJobEntry(jobId, description));
        return this;
    }
}

internal record HiddenJobEntry(Guid Id, string Description);
