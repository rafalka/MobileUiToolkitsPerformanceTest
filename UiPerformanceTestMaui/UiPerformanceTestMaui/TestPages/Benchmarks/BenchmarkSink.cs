namespace UiPerformanceTestMaui.TestPages.Benchmarks;

/// <summary>
/// Holds values produced by microbenchmarks so the JIT cannot eliminate the measured work
/// as dead code. Fields are volatile or opaque object references for that reason.
/// </summary>
internal static class BenchmarkSink
{
    /// <summary>Sink for integer results from loop and memory benchmarks.</summary>
    public static volatile int IntValue;

    /// <summary>Sink for floating-point results (not volatile: <see cref="double"/> cannot be).</summary>
    public static double DoubleValue;

    /// <summary>Sink for reference-type results (strings, collections, deserialized graphs).</summary>
    public static object? ObjectValue;

    /// <summary>
    /// Consumes an integer so the preceding computation is considered live by the optimizer.
    /// </summary>
    /// <param name="value">Value to retain.</param>
    public static void Consume(int value) => IntValue = value;

    /// <summary>
    /// Consumes a floating-point value so the preceding computation is considered live.
    /// </summary>
    /// <param name="value">Value to retain.</param>
    public static void Consume(double value)
    {
        DoubleValue = value;
        // Keep a side effect the JIT cannot prove dead without reading DoubleValue later.
        IntValue = value.GetHashCode();
    }

    /// <summary>
    /// Consumes a reference so the preceding allocation or graph remains reachable until overwritten.
    /// </summary>
    /// <param name="value">Object to retain.</param>
    public static void Consume(object? value) => ObjectValue = value;
}
