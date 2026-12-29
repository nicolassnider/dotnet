namespace DotNetMastery.Core.Fundamentals;

/// <summary>
/// Demonstrates Value vs Reference types semantics and clarifies the Stack vs Heap myth.
/// <para>
/// <b>Myth vs Reality:</b> The adage "value types live on the stack, reference types live on the heap" is a conceptual simplification.
/// In .NET, physical memory location is determined by execution context, declaration scope, and JIT compiler optimizations:
/// <list type="bullet">
///   <item><description>Local value types in non-capturing, synchronous methods typically live on the execution stack or in CPU registers.</description></item>
///   <item><description>Value types declared as fields of a class live on the managed heap inside that class instance.</description></item>
///   <item><description>Value types boxed to <c>object</c> or interfaces live on the managed heap.</description></item>
///   <item><description>Value types captured by lambdas/closures or inside <c>async</c> methods / iterators (<c>yield</c>) are hoisted to compiler-generated state machines on the managed heap.</description></item>
///   <item><description>Elements of an array always live on the managed heap because arrays are reference types.</description></item>
/// </list>
/// The fundamental, guaranteed distinction in C# is <b>copy semantics</b>:
/// value types are copied by value (duplicating their state), whereas reference types copy the reference pointer.
/// </para>
/// </summary>
public static class StackVsHeapDemo
{
    /// <summary>
    /// Value-type 2D point demonstrating copy-by-value semantics on assignment.
    /// </summary>
    public struct PointValue
    {
        /// <summary>Gets or sets the horizontal coordinate.</summary>
        public int X { get; set; }

        /// <summary>Gets or sets the vertical coordinate.</summary>
        public int Y { get; set; }

        /// <summary>
        /// Initializes a new <see cref="PointValue"/> with the given coordinates.
        /// </summary>
        /// <param name="x">Horizontal coordinate.</param>
        /// <param name="y">Vertical coordinate.</param>
        public PointValue(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Reference-type 2D point demonstrating copy-by-reference semantics on assignment.
    /// </summary>
    public class PointReference
    {
        /// <summary>Gets or sets the horizontal coordinate.</summary>
        public int X { get; set; }

        /// <summary>Gets or sets the vertical coordinate.</summary>
        public int Y { get; set; }

        /// <summary>
        /// Initializes a new <see cref="PointReference"/> with the given coordinates.
        /// </summary>
        /// <param name="x">Horizontal coordinate.</param>
        /// <param name="y">Vertical coordinate.</param>
        public PointReference(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Demonstrates value copy semantics: assigning a value type copies its entire state.
    /// Modifying the copy leaves the original instance completely unchanged.
    /// </summary>
    public static (PointValue original, PointValue modifiedCopy) DemonstrateValueTypeCopy()
    {
        var original = new PointValue(10, 20);
        var copy = original; // State copied by value
        copy.X = 99;

        return (original, copy);
    }

    /// <summary>
    /// Demonstrates reference copy semantics: assigning a reference type copies only the memory reference.
    /// Both variables point to the same object instance, so mutating through one modifies the shared instance.
    /// </summary>
    public static (PointReference original, PointReference sharedReference) DemonstrateReferenceTypeCopy()
    {
        var original = new PointReference(10, 20);
        var shared = original; // Reference copied
        shared.X = 99; // Mutates the shared object

        return (original, shared);
    }
}
