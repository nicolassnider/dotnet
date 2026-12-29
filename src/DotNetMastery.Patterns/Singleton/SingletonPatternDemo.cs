namespace DotNetMastery.Patterns.Singleton;

/// <summary>
/// Demonstrates the Singleton Pattern.
/// Ensures a class has only one instance and provides a global point of access to it.
/// Compares naive implementation vs thread-safe Lazy&lt;T&gt; vs .NET DI AddSingleton.
/// </summary>
public static class SingletonPatternDemo
{
    /// <summary>
    /// Naive Singleton (anti-pattern): not thread-safe. Multiple threads can enter simultaneously
    /// and construct duplicate instances.
    /// </summary>
    public sealed class NaiveAppSettings
    {
        private static NaiveAppSettings? _instance;

        /// <summary>Gets or sets the application name.</summary>
        public string AppName { get; set; } = "DotNetMastery";

        private NaiveAppSettings() { }

        /// <summary>Gets the singleton instance (non-thread-safe lazy creation).</summary>
        public static NaiveAppSettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new NaiveAppSettings();
                }
                return _instance;
            }
        }
    }

    /// <summary>
    /// Thread-safe, lazy-initialized Singleton backed by <see cref="Lazy{T}"/>.
    /// Guarantees single instantiation upon first access.
    /// </summary>
    public sealed class LazyAppSettings
    {
        private static readonly Lazy<LazyAppSettings> _lazyInstance =
            new(() => new LazyAppSettings());

        /// <summary>Gets the configured API version.</summary>
        public string ApiVersion { get; } = "2.0";

        /// <summary>Gets the UTC timestamp when the singleton was first initialized.</summary>
        public DateTime InitializedAtUtc { get; } = DateTime.UtcNow;

        private LazyAppSettings() { }

        /// <summary>Gets the single thread-safe instance of <see cref="LazyAppSettings"/>.</summary>
        public static LazyAppSettings Instance => _lazyInstance.Value;
    }

    /// <summary>
    /// Recommended in modern .NET: DI-managed Singleton registered via
    /// <c>IServiceCollection.AddSingleton&lt;AppConfiguration&gt;()</c>,
    /// enabling lifecycle control, interface abstraction, and testability.
    /// </summary>
    public class AppConfiguration
    {
        /// <summary>Gets or sets the active deployment environment.</summary>
        public string Environment { get; set; } = "Production";

        /// <summary>Gets or sets the default cache expiration window in seconds.</summary>
        public int CacheTimeoutSeconds { get; set; } = 300;
    }
}
