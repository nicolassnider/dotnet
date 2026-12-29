namespace DotNetMastery.Patterns.FactoryMethod;

/// <summary>
/// Demonstrates the Factory Method pattern.
/// Decouples client code from concrete class instantiation by providing a centralized factory.
/// </summary>
public static class FactoryMethodDemo
{
    /// <summary>
    /// Contract for pluggable logging destinations created by <see cref="LoggerFactory"/>.
    /// </summary>
    public interface ILoggerService
    {
        /// <summary>Gets the target sink name for this logger.</summary>
        string Destination { get; }

        /// <summary>
        /// Formats and emits a log message to the configured destination.
        /// </summary>
        /// <param name="message">Message text to record.</param>
        string Log(string message);
    }

    /// <summary>
    /// Logger implementation targeting file storage.
    /// </summary>
    public class FileLoggerService : ILoggerService
    {
        /// <inheritdoc />
        public string Destination => "File";

        /// <inheritdoc />
        public string Log(string message) => $"[FILE] {message}";
    }

    /// <summary>
    /// Logger implementation targeting a database sink.
    /// </summary>
    public class DatabaseLoggerService : ILoggerService
    {
        /// <inheritdoc />
        public string Destination => "Database";

        /// <inheritdoc />
        public string Log(string message) => $"[DB] {message}";
    }

    /// <summary>
    /// Default logger implementation targeting standard console output.
    /// </summary>
    public class ConsoleLoggerService : ILoggerService
    {
        /// <inheritdoc />
        public string Destination => "Console";

        /// <inheritdoc />
        public string Log(string message) => $"[CONSOLE] {message}";
    }

    /// <summary>
    /// Factory providing <see cref="ILoggerService"/> instances based on a runtime destination key
    /// using a modern C# switch expression.
    /// </summary>
    public static class LoggerFactory
    {
        /// <summary>
        /// Creates an <see cref="ILoggerService"/> matching the requested sink type.
        /// </summary>
        /// <param name="type">Sink key (<c>"file"</c>, <c>"db"</c>/<c>"database"</c>, or default console).</param>
        public static ILoggerService CreateLogger(string type) => type?.Trim().ToLowerInvariant() switch
        {
            "file" => new FileLoggerService(),
            "db" or "database" => new DatabaseLoggerService(),
            _ => new ConsoleLoggerService()
        };
    }
}
