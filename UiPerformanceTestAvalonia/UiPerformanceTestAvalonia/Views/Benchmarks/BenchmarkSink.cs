#nullable enable

namespace UiPerformanceTestAvalonia.Views.Benchmarks;

/// <summary>
/// Holds values produced by microbenchmarks so the JIT cannot eliminate the measured work.
/// </summary>
internal static class BenchmarkSink
{
    /// <summary>Sink for integer results.</summary>
    public static volatile int IntValue;

    /// <summary>Sink for floating-point results.</summary>
    public static double DoubleValue;

    /// <summary>Sink for reference-type results.</summary>
    public static object? ObjectValue;

    /// <summary>Consumes an integer so the computation stays live.</summary>
    public static void Consume(int value) => IntValue = value;

    /// <summary>Consumes a floating-point value so the computation stays live.</summary>
    public static void Consume(double value)
    {
        DoubleValue = value;
        IntValue = value.GetHashCode();
    }

    /// <summary>Consumes a reference so the allocation stays reachable.</summary>
    public static void Consume(object? value) => ObjectValue = value;
}
