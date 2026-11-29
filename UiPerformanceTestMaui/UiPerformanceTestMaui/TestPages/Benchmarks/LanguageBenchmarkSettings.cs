#nullable enable

using Newtonsoft.Json;

namespace UiPerformanceTestMaui.TestPages.Benchmarks;

/// <summary>
/// Workload sizes for language microbenchmarks, loaded from repository-root
/// <c>LanguageBenchmarks.json</c> (packaged as a Maui asset).
/// </summary>
public sealed class LanguageBenchmarkSettings
{
    /// <summary>Asset file name inside the app package.</summary>
    public const string AssetFileName = "LanguageBenchmarks.json";

    /// <summary>Iterations for integer accumulation loops.</summary>
    public int IntegerLoopIterations { get; set; } = 50_000_000;

    /// <summary>Iterations for floating-point arithmetic loops.</summary>
    public int FloatingPointIterations { get; set; } = 20_000_000;

    /// <summary>Iterations for direct and virtual method-call overhead.</summary>
    public int MethodCallIterations { get; set; } = 30_000_000;

    /// <summary>Element count for heap array fill / read workloads.</summary>
    public int ArrayElementCount { get; set; } = 2_000_000;

    /// <summary>Element count for the reused-buffer fill/sum language benchmark.</summary>
    public int SpanElementCount { get; set; } = 512;

    /// <summary>Outer repetitions for the reused-buffer fill/sum language benchmark.</summary>
    public int SpanOuterIterations { get; set; } = 200_000;

    /// <summary>Element count for the element-wise memory fill/copy language benchmark.</summary>
    public int UnsafeElementCount { get; set; } = 2_000_000;

    /// <summary>
    /// Deserializes settings from JSON text. Throws if the payload is missing or invalid.
    /// </summary>
    /// <param name="json">Raw JSON from <see cref="AssetFileName"/>.</param>
    /// <returns>Populated settings instance.</returns>
    public static LanguageBenchmarkSettings FromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var settings = JsonConvert.DeserializeObject<LanguageBenchmarkSettings>(json);
        if (settings is null)
            throw new InvalidOperationException($"Failed to deserialize {AssetFileName}.");
        settings.Validate();
        return settings;
    }

    /// <summary>
    /// Ensures all workload sizes are positive so benchmarks cannot run with empty work.
    /// </summary>
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(IntegerLoopIterations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(FloatingPointIterations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MethodCallIterations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ArrayElementCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(SpanElementCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(SpanOuterIterations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(UnsafeElementCount);
    }
}
