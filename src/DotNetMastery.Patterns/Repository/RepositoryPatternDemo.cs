using Microsoft.EntityFrameworkCore;

namespace DotNetMastery.Patterns.Repository;

/// <summary>
/// Demonstrates the Repository Pattern.
/// Encapsulates data access logic and abstracts the underlying ORM/database,
/// exposing a clean, collection-like interface to the domain/service layer.
/// </summary>
public static class RepositoryPatternDemo
{
    /// <summary>
    /// Persistence entity representing a user stored via Entity Framework Core.
    /// </summary>
    public class UserEntity
    {
        /// <summary>Gets or sets the primary key identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the user's full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the user's email address.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// Entity Framework Core database context used by <see cref="UserRepository"/>.
    /// </summary>
    public class AppDbContext : DbContext
    {
        /// <summary>
        /// Initializes a new instance of <see cref="AppDbContext"/>.
        /// </summary>
        /// <param name="options">EF Core configuration options (e.g., InMemory or SQL provider).</param>
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        /// <summary>Gets the <see cref="DbSet{TEntity}"/> of persisted users.</summary>
        public DbSet<UserEntity> Users => Set<UserEntity>();
    }

    /// <summary>
    /// Repository contract abstracting CRUD data access for <see cref="UserEntity"/>.
    /// </summary>
    public interface IUserRepository
    {
        /// <summary>Retrieves a user by primary key, or <see langword="null"/> if not found.</summary>
        Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct = default);

        /// <summary>Returns all persisted users.</summary>
        Task<List<UserEntity>> GetAllAsync(CancellationToken ct = default);

        /// <summary>Adds a new user entity and commits changes.</summary>
        Task AddAsync(UserEntity user, CancellationToken ct = default);

        /// <summary>Updates an existing user entity and commits changes.</summary>
        Task UpdateAsync(UserEntity user, CancellationToken ct = default);

        /// <summary>Deletes a user entity by identifier if it exists.</summary>
        Task DeleteAsync(int id, CancellationToken ct = default);
    }

    /// <summary>
    /// EF Core implementation of <see cref="IUserRepository"/>.
    /// </summary>
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Initializes a new instance of <see cref="UserRepository"/>.
        /// </summary>
        /// <param name="context">The EF Core database context.</param>
        public UserRepository(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        }

        /// <inheritdoc />
        public async Task<List<UserEntity>> GetAllAsync(CancellationToken ct = default)
        {
            return await _context.Users.ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task AddAsync(UserEntity user, CancellationToken ct = default)
        {
            await _context.Users.AddAsync(user, ct);
            await _context.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateAsync(UserEntity user, CancellationToken ct = default)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var existing = await GetByIdAsync(id, ct);
            if (existing != null)
            {
                _context.Users.Remove(existing);
                await _context.SaveChangesAsync(ct);
            }
        }
    }

    /// <summary>
    /// Application service consuming <see cref="IUserRepository"/> without direct EF Core coupling.
    /// </summary>
    public class UserService
    {
        private readonly IUserRepository _repository;

        /// <summary>
        /// Initializes a new instance of <see cref="UserService"/>.
        /// </summary>
        /// <param name="repository">User repository abstraction.</param>
        public UserService(IUserRepository repository)
        {
            _repository = repository;
        }

        /// <summary>Fetches a user by identifier through the repository.</summary>
        public Task<UserEntity?> FetchUserAsync(int id, CancellationToken ct = default) =>
            _repository.GetByIdAsync(id, ct);

        /// <summary>Registers and persists a new user through the repository.</summary>
        public Task RegisterUserAsync(UserEntity user, CancellationToken ct = default) =>
            _repository.AddAsync(user, ct);
    }
}
