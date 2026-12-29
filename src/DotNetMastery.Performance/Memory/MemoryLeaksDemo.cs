using System.Buffers;
using Microsoft.Extensions.Caching.Memory;

namespace DotNetMastery.Performance.Memory;

/// <summary>
/// Demonstrates common Memory Leak scenarios in .NET and their modern solutions:
/// 1. Event subscription leaks (unsubscribed events retaining references)
/// 2. Unbounded static caches vs bounded caches with eviction
/// 3. MemoryCache with expiration policies
/// 4. Large Object Heap (LOH) pressure (>85KB) vs ArrayPool&lt;byte&gt;
/// 5. Task closure retention
/// </summary>
public static class MemoryLeaksDemo
{
    // ==========================================
    // 1. Event Subscription Leaks
    // ==========================================

    /// <summary>
    /// Long-lived event publisher used to demonstrate event-subscription retention leaks.
    /// </summary>
    public class EventBroadcaster
    {
        /// <summary>Raised whenever new data is published.</summary>
        public event Action<string>? OnDataReceived;

        /// <summary>
        /// Broadcasts a message to all attached subscribers.
        /// </summary>
        /// <param name="data">Payload to deliver.</param>
        public void Publish(string data) => OnDataReceived?.Invoke(data);
    }

    /// <summary>
    /// Leaky subscriber (anti-pattern): never unsubscribes from <see cref="EventBroadcaster"/>.
    /// As long as the publisher lives, this subscriber cannot be reclaimed by GC.
    /// </summary>
    public class LeakySubscriber
    {
        /// <summary>Gets the number of events received so far.</summary>
        public int ReceivedCount { get; private set; }

        /// <summary>
        /// Initializes a new <see cref="LeakySubscriber"/> and attaches to <paramref name="broadcaster"/> without cleanup.
        /// </summary>
        /// <param name="broadcaster">Publisher whose event will retain a strong reference to this instance.</param>
        public LeakySubscriber(EventBroadcaster broadcaster)
        {
            broadcaster.OnDataReceived += HandleData;
        }

        private void HandleData(string data) => ReceivedCount++;
    }

    /// <summary>
    /// Clean subscriber: implements <see cref="IDisposable"/> and explicitly detaches its delegate,
    /// allowing the GC to reclaim the object once disposed.
    /// </summary>
    public class CleanSubscriber : IDisposable
    {
        private readonly EventBroadcaster _broadcaster;

        /// <summary>Gets the number of events received prior to disposal.</summary>
        public int ReceivedCount { get; private set; }

        /// <summary>
        /// Initializes a new <see cref="CleanSubscriber"/> and subscribes to <paramref name="broadcaster"/>.
        /// </summary>
        /// <param name="broadcaster">Publisher to subscribe to.</param>
        public CleanSubscriber(EventBroadcaster broadcaster)
        {
            _broadcaster = broadcaster;
            _broadcaster.OnDataReceived += HandleData;
        }

        private void HandleData(string data) => ReceivedCount++;

        /// <summary>
        /// Detaches the event handler from <see cref="EventBroadcaster"/> to prevent retention leaks.
        /// </summary>
        public void Dispose()
        {
            _broadcaster.OnDataReceived -= HandleData;
        }
    }

    // ==========================================
    // 2. Unbounded Static Cache vs Bounded Smart Cache
    // ==========================================

    /// <summary>
    /// Thread-safe bounded cache with FIFO eviction to prevent unbounded memory growth.
    /// </summary>
    /// <typeparam name="TKey">Cache key type.</typeparam>
    /// <typeparam name="TValue">Cached value type.</typeparam>
    public class BoundedSmartCache<TKey, TValue> where TKey : notnull
    {
        private readonly int _maxCapacity;
        private readonly Dictionary<TKey, CacheItem> _store = new();
        private readonly object _lock = new();

        /// <summary>
        /// Represents a cached value paired with its insertion timestamp for eviction ordering.
        /// </summary>
        /// <param name="Value">The stored value.</param>
        /// <param name="CreatedAtUtc">UTC timestamp when the item was inserted.</param>
        public record CacheItem(TValue Value, DateTime CreatedAtUtc);

        /// <summary>
        /// Initializes a new <see cref="BoundedSmartCache{TKey, TValue}"/> with the specified maximum capacity.
        /// </summary>
        /// <param name="maxCapacity">Maximum number of items retained before evicting the oldest entry.</param>
        public BoundedSmartCache(int maxCapacity = 100)
        {
            if (maxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxCapacity), "Capacity must be positive.");

            _maxCapacity = maxCapacity;
        }

        /// <summary>Gets the current number of entries stored in the cache.</summary>
        public int Count
        {
            get
            {
                lock (_lock) return _store.Count;
            }
        }

        /// <summary>
        /// Inserts or updates a cache entry, evicting the oldest entry if the cache is at capacity.
        /// </summary>
        /// <param name="key">Cache key.</param>
        /// <param name="value">Value to store.</param>
        public void Set(TKey key, TValue value)
        {
            lock (_lock)
            {
                if (_store.Count >= _maxCapacity && !_store.ContainsKey(key))
                {
                    // Evict oldest entry (FIFO / LRU basis)
                    var oldest = _store.OrderBy(kv => kv.Value.CreatedAtUtc).First();
                    _store.Remove(oldest.Key);
                }

                _store[key] = new CacheItem(value, DateTime.UtcNow);
            }
        }

        /// <summary>
        /// Attempts to retrieve the cached value associated with <paramref name="key"/>.
        /// </summary>
        /// <param name="key">Cache key to look up.</param>
        /// <param name="value">Retrieved value when found; otherwise default.</param>
        /// <returns><see langword="true"/> if the key exists in the cache; otherwise <see langword="false"/>.</returns>
        public bool TryGet(TKey key, out TValue? value)
        {
            lock (_lock)
            {
                if (_store.TryGetValue(key, out var item))
                {
                    value = item.Value;
                    return true;
                }

                value = default;
                return false;
            }
        }
    }

    // ==========================================
    // 3. IMemoryCache with Expiration
    // ==========================================

    /// <summary>
    /// Demonstrates configuring both absolute and sliding expiration on <see cref="IMemoryCache"/> entries.
    /// </summary>
    public class ExpiringDataService
    {
        private readonly IMemoryCache _memoryCache;

        /// <summary>
        /// Initializes a new instance of <see cref="ExpiringDataService"/>.
        /// </summary>
        /// <param name="memoryCache">Injected in-memory cache instance.</param>
        public ExpiringDataService(IMemoryCache memoryCache)
        {
            _memoryCache = memoryCache;
        }

        /// <summary>
        /// Returns a cached value for <paramref name="key"/>, computing and caching it with expiration policies on a miss.
        /// </summary>
        /// <param name="key">Cache entry key.</param>
        public string GetData(string key)
        {
            return _memoryCache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                entry.SlidingExpiration = TimeSpan.FromMinutes(1);
                return $"Computed_Value_For_{key}";
            })!;
        }
    }

    // ==========================================
    // 4. Large Object Heap (LOH) & ArrayPool
    // ==========================================

    /// <summary>
    /// Objects >= 85,000 bytes are placed on the Large Object Heap (LOH).
    /// Repeated allocation and garbage collection of large buffers causes severe heap fragmentation.
    /// ArrayPool&lt;byte&gt;.Shared rents and returns buffers without continuously stressing the LOH.
    /// </summary>
    public static int ProcessLargeBufferWithPool(int requiredBytes)
    {
        // Rent from shared pool
        byte[] buffer = ArrayPool<byte>.Shared.Rent(requiredBytes);

        try
        {
            // Simulate work on the rented buffer
            buffer[0] = 0xAA;
            buffer[requiredBytes - 1] = 0xBB;
            return buffer.Length;
        }
        finally
        {
            // Always return rented buffer in finally block
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    // ==========================================
    // 5. Task Closure Retention
    // ==========================================

    /// <summary>
    /// Demonstrates capturing a scalar instead of the entire large array in a task closure,
    /// allowing GC to collect the large buffer immediately.
    /// </summary>
    public static async Task<int> ProcessWithMinimalClosureAsync()
    {
        var largeBuffer = new byte[100_000];
        largeBuffer[0] = 42;

        // Extract scalar so the closure does NOT capture largeBuffer
        int initialValue = largeBuffer[0];
        largeBuffer = null; // Eligible for GC collection

        return await Task.Run(async () =>
        {
            await Task.Delay(5);
            return initialValue * 2;
        });
    }
}
