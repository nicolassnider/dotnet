namespace DotNetMastery.Patterns.DependencyInjection;

/// <summary>
/// Demonstrates the Dependency Injection (DI) pattern.
/// Compares tightly coupled instantiation (new'ing up dependencies inside the class)
/// against constructor injection using abstractions (loose coupling and testability).
/// </summary>
public static class DependencyInjectionDemo
{
    /// <summary>
    /// Immutable projection representing a stored user record.
    /// </summary>
    /// <param name="Id">Unique user identifier.</param>
    /// <param name="Name">Display name.</param>
    /// <param name="Email">Email address.</param>
    public record UserRecord(int Id, string Name, string Email);

    /// <summary>
    /// Abstraction for querying user records from an underlying data store.
    /// </summary>
    public interface IDatabaseConnection
    {
        /// <summary>
        /// Retrieves a user record by its identifier, or <see langword="null"/> if not found.
        /// </summary>
        /// <param name="id">User identifier to query.</param>
        UserRecord? QueryUser(int id);
    }

    /// <summary>
    /// Simulated SQL database implementation of <see cref="IDatabaseConnection"/>.
    /// </summary>
    public class SqlDatabaseConnection : IDatabaseConnection
    {
        private readonly Dictionary<int, UserRecord> _store = new()
        {
            [1] = new(1, "Alice", "alice@example.com"),
            [2] = new(2, "Bob", "bob@example.com")
        };

        /// <inheritdoc />
        public UserRecord? QueryUser(int id) =>
            _store.TryGetValue(id, out var user) ? user : null;
    }

    /// <summary>
    /// Anti-pattern: tightly coupled to concrete <see cref="SqlDatabaseConnection"/>.
    /// Impossible to unit test with mocks without a real database.
    /// </summary>
    public class CoupledUserService
    {
        private readonly SqlDatabaseConnection _db = new();

        /// <summary>
        /// Retrieves a user directly from the hard-coded <see cref="SqlDatabaseConnection"/>.
        /// </summary>
        /// <param name="id">User identifier.</param>
        public UserRecord? GetUser(int id) => _db.QueryUser(id);
    }

    /// <summary>
    /// Best practice: receives <see cref="IDatabaseConnection"/> via constructor injection,
    /// supporting mocking, unit testing, and flexible lifetime management.
    /// </summary>
    public class DecoupledUserService
    {
        private readonly IDatabaseConnection _db;

        /// <summary>
        /// Initializes a new instance of <see cref="DecoupledUserService"/>.
        /// </summary>
        /// <param name="db">Injected database connection abstraction.</param>
        public DecoupledUserService(IDatabaseConnection db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        /// <summary>
        /// Retrieves a user through the injected <see cref="IDatabaseConnection"/>.
        /// </summary>
        /// <param name="id">User identifier.</param>
        public UserRecord? GetUser(int id) => _db.QueryUser(id);
    }
}
