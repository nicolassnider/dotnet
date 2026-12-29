namespace DotNetMastery.Performance.Span;

/// <summary>
/// Demonstrates high-performance memory optimization using <see cref="ReadOnlySpan{T}"/> and <see cref="MemoryExtensions.AsSpan(string)"/>
/// compared to <see cref="string.Substring(int)"/>.
/// <para>
/// <b>Allocation Nuances:</b>
/// <list type="bullet">
///   <item><description><c>Substring</c> creates new heap string instances for every extracted slice, multiplying transient GC pressure.</description></item>
///   <item><description><c>ParseWithSpan</c> eliminates intermediate transient string allocations for numeric parsing (<see cref="int.Parse(ReadOnlySpan{char}, IFormatProvider?)"/>), but still allocates the final <see cref="ParsedLogEntry"/> record and the retained status string.</description></item>
///   <item><description><c>IsActiveStatusWithSpan</c> demonstrates true zero-allocation inspection using <see cref="MemoryExtensions.SequenceEqual{T}(ReadOnlySpan{T}, ReadOnlySpan{T})"/> directly over existing memory.</description></item>
/// </list>
/// </para>
/// </summary>
public static class SpanParsingDemo
{
    /// <summary>
    /// Represents a parsed structured log line of format <c>LOG_YYYY-MM-DD_STATUS</c>.
    /// </summary>
    /// <param name="Year">Four-digit calendar year.</param>
    /// <param name="Month">Two-digit calendar month.</param>
    /// <param name="Day">Two-digit day of month.</param>
    /// <param name="Status">Trailing status label (e.g., <c>ACTIVE</c>).</param>
    public record ParsedLogEntry(int Year, int Month, int Day, string Status);

    /// <summary>
    /// ❌ Substring approach: allocates 4 intermediate heap strings per parsed line (year, month, day, status),
    /// plus the result record. In high-throughput streaming or logging, this causes significant GC pressure.
    /// Format: "LOG_YYYY-MM-DD_STATUS" (e.g., "LOG_2026-05-27_ACTIVE")
    /// </summary>
    public static ParsedLogEntry ParseWithSubstring(string rawLog)
    {
        // ❌ Creates 4 heap strings: "2026", "05", "27", "ACTIVE"
        string yearStr = rawLog.Substring(4, 4);
        string monthStr = rawLog.Substring(9, 2);
        string dayStr = rawLog.Substring(12, 2);
        string statusStr = rawLog.Substring(15);

        int year = int.Parse(yearStr);
        int month = int.Parse(monthStr);
        int day = int.Parse(dayStr);

        return new ParsedLogEntry(year, month, day, statusStr);
    }

    /// <summary>
    /// Reduced-allocation approach: eliminates intermediate transient string allocations for numeric parsing
    /// by slicing with <see cref="ReadOnlySpan{T}"/> (<c>ReadOnlySpan&lt;char&gt;</c>).
    /// Materializes only the final record and the persisted status string.
    /// </summary>
    public static ParsedLogEntry ParseWithSpan(string rawLog)
    {
        // ✅ ReadOnlySpan<char> creates stack-based views over existing string memory
        ReadOnlySpan<char> span = rawLog.AsSpan();

        ReadOnlySpan<char> yearSpan = span.Slice(4, 4);
        ReadOnlySpan<char> monthSpan = span.Slice(9, 2);
        ReadOnlySpan<char> daySpan = span.Slice(12, 2);
        ReadOnlySpan<char> statusSpan = span.Slice(15);

        // int.Parse accepts ReadOnlySpan<char> with zero string allocations
        int year = int.Parse(yearSpan);
        int month = int.Parse(monthSpan);
        int day = int.Parse(daySpan);

        // Materialize string only for long-term retention in the entity
        string status = statusSpan.ToString();

        return new ParsedLogEntry(year, month, day, status);
    }

    /// <summary>
    /// ✅ True zero-allocation check: inspects status without ANY heap allocation using SequenceEqual.
    /// </summary>
    public static bool IsActiveStatusWithSpan(string rawLog)
    {
        ReadOnlySpan<char> span = rawLog.AsSpan();
        if (span.Length < 15) return false;

        ReadOnlySpan<char> statusSpan = span.Slice(15);
        return statusSpan.SequenceEqual("ACTIVE"); // Zero heap allocations
    }
}
