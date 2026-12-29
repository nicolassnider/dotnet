namespace DotNetMastery.DataAndAsync.Async;

/// <summary>
/// Demonstrates <see cref="Task{TResult}"/> vs <see cref="ValueTask{TResult}"/> performance characteristics and guidelines.
/// <para>
/// <b>Trade-offs &amp; Nuances:</b>
/// <list type="bullet">
///   <item><description><see cref="Task{TResult}"/>: Reference type on the managed heap. For custom reference types, <see cref="Task.FromResult{TResult}"/> allocates a new <c>Task</c> instance on the heap on every call unless explicitly cached.</description></item>
///   <item><description><see cref="ValueTask{TResult}"/>: Value-type struct (~24 bytes). On synchronous completion paths (e.g., local cache hit), returning <c>new ValueTask&lt;T&gt;(result)</c> avoids allocating a <c>Task</c> instance.</description></item>
///   <item><description><b>Caution:</b> <see cref="ValueTask{TResult}"/> does NOT guarantee zero allocations in all cases: if it executes asynchronously, it wraps a <c>Task</c> or <c>IValueTaskSource</c> that allocates on the heap. Furthermore, <see cref="ValueTask{TResult}"/> must NEVER be awaited multiple times or awaited concurrently.</description></item>
/// </list>
/// </para>
/// </summary>
public static class TaskVsValueTaskDemo
{
    /// <summary>
    /// Cached user profile DTO returned by <see cref="UserService"/>.
    /// </summary>
    /// <param name="Id">Unique user identifier.</param>
    /// <param name="Username">Login username.</param>
    /// <param name="Email">Contact email address.</param>
    public record UserProfile(int Id, string Username, string Email);

    /// <summary>
    /// Demonstrates hot-path cache hits using <see cref="Task{TResult}"/> vs. <see cref="ValueTask{TResult}"/>.
    /// </summary>
    public class UserService
    {
        private readonly Dictionary<int, UserProfile> _cache = new();
        private int _networkCallCount;

        /// <summary>Gets the total number of simulated remote network fetches performed on cache misses.</summary>
        public int NetworkCallCount => _networkCallCount;

        /// <summary>
        /// Initializes a new <see cref="UserService"/> pre-seeded with two cached user profiles.
        /// </summary>
        public UserService()
        {
            // Seed local cache
            _cache[1] = new(1, "alice", "alice@example.com");
            _cache[2] = new(2, "bob", "bob@example.com");
        }

        /// <summary>
        /// Task&lt;T&gt; implementation:
        /// For arbitrary objects, <see cref="Task.FromResult{TResult}"/> allocates a new <see cref="Task{TResult}"/>
        /// object on the heap even when the data is already synchronously in memory.
        /// </summary>
        public Task<UserProfile?> GetUserTaskAsync(int id)
        {
            if (_cache.TryGetValue(id, out var user))
            {
                return Task.FromResult<UserProfile?>(user); // Allocates a Task<UserProfile?> on the heap
            }

            return FetchFromRemoteAsync(id);
        }

        /// <summary>
        /// ValueTask&lt;T&gt; implementation:
        /// When the result is already in cache (synchronous hot path), returns a struct without allocating a Task instance.
        /// When not in cache, transitions to asynchronous execution.
        /// </summary>
        public ValueTask<UserProfile?> GetUserValueTaskAsync(int id)
        {
            if (_cache.TryGetValue(id, out var user))
            {
                // Synchronous fast path: avoids Task wrapper allocation
                return new ValueTask<UserProfile?>(user);
            }

            // Asynchronous slow path: falls back to Task execution
            return new ValueTask<UserProfile?>(FetchFromRemoteAsync(id));
        }

        private async Task<UserProfile?> FetchFromRemoteAsync(int id)
        {
            Interlocked.Increment(ref _networkCallCount);
            await Task.Delay(10); // Simulated network I/O
            var fetched = new UserProfile(id, $"remote_user_{id}", $"user{id}@remote.com");
            _cache[id] = fetched;
            return fetched;
        }
    }
}
