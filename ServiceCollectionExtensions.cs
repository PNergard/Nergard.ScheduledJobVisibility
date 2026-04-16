using Microsoft.Extensions.DependencyInjection;

namespace Nergard.ScheduledJobVisibility;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the scheduled job visibility feature.
    /// <para>
    /// Jobs configured via <see cref="ScheduledJobVisibilityOptions.Hide"/> will have their
    /// <c>Hidden</c> flag set in the database on every application start, making them invisible
    /// in the Optimizely admin UI while continuing to run on their normal schedule.
    /// </para>
    /// <para>
    /// To discover available job GUIDs, inject <see cref="IScheduledJobDiscovery"/> or start the
    /// application once — all built-in job GUIDs are logged at startup under the
    /// <c>ScheduledJobVisibilityModule</c> category.
    /// </para>
    /// </summary>
    public static IServiceCollection HideScheduledJobs(
        this IServiceCollection services,
        Action<ScheduledJobVisibilityOptions> configure)
    {
        var options = new ScheduledJobVisibilityOptions();
        configure(options);
        services.AddSingleton(options);
        services.AddScoped<IScheduledJobDiscovery, ScheduledJobDiscoveryService>();
        return services;
    }
}
