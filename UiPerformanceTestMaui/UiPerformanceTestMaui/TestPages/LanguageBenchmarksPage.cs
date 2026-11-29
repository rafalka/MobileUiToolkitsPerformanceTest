#nullable enable

using UiPerformanceTestMaui.TestPages.Benchmarks;

namespace UiPerformanceTestMaui.TestPages;

/// <summary>
/// Hosts C# / CLR language microbenchmarks (loops, floating point, call overhead, direct memory).
/// Workload sizes are read from <c>LanguageBenchmarks.json</c>. Results use the same log format
/// as UI tests for logcat parsing.
/// </summary>
public sealed class LanguageBenchmarksPage : BenchmarkBasePage
{
    /// <inheritdoc />
    protected override string PageTitle => "Language Benchmarks (C# / CLR)";

    /// <inheritdoc />
    protected override ICollection<TestSpec> Tests =>
    [
        new("Run All", "Runs every language microbenchmark (sizes from LanguageBenchmarks.json)",
            RunAllAsync, EnsureSettingsAsync),
        new("Integer Loop", "Sum integers; iteration count from LanguageBenchmarks.json",
            IntegerLoopAsync, EnsureSettingsAsync),
        new("Floating Point", "Multiply/add/divide; iteration count from LanguageBenchmarks.json",
            FloatingPointAsync, EnsureSettingsAsync),
        new("Direct Calls", "Non-inlined static calls; count from LanguageBenchmarks.json",
            DirectCallsAsync, EnsureSettingsAsync),
        new("Virtual Calls", "Interface virtual calls; count from LanguageBenchmarks.json",
            VirtualCallsAsync, EnsureSettingsAsync),
        new("Array Memory", "Fill and sum int[]; size from LanguageBenchmarks.json (no List<>)",
            ArrayMemoryAsync, EnsureSettingsAsync),
        new("Buffer Reuse", "Reuse one int[] across outer iterations; sizes from LanguageBenchmarks.json",
            BufferReuseAsync, EnsureSettingsAsync),
        new("Memory Fill/Copy", "Element-wise int[] fill and copy; size from LanguageBenchmarks.json",
            MemoryFillCopyAsync, EnsureSettingsAsync),
    ];

    private static Task EnsureSettingsAsync() => LanguageBenchmarks.EnsureSettingsAsync();

    private Task RunAllAsync() => RunAllChildTestsAsync();

    private Task IntegerLoopAsync()
    {
        var n = LanguageBenchmarks.Settings.IntegerLoopIterations;
        ((Action)LanguageBenchmarks.IntegerForLoop).LogExecutionTime($"Integer for-loop ({n:N0} iterations)");
        return Task.CompletedTask;
    }

    private static Task FloatingPointAsync()
    {
        var n = LanguageBenchmarks.Settings.FloatingPointIterations;
        ((Action)LanguageBenchmarks.FloatingPointOps).LogExecutionTime($"Floating-point ops ({n:N0} iterations)");
        return Task.CompletedTask;
    }

    private static Task DirectCallsAsync()
    {
        var n = LanguageBenchmarks.Settings.MethodCallIterations;
        ((Action)LanguageBenchmarks.DirectMethodCalls).LogExecutionTime($"Direct method calls ({n:N0})");
        return Task.CompletedTask;
    }

    private static Task VirtualCallsAsync()
    {
        var n = LanguageBenchmarks.Settings.MethodCallIterations;
        ((Action)LanguageBenchmarks.VirtualMethodCalls).LogExecutionTime($"Virtual method calls ({n:N0})");
        return Task.CompletedTask;
    }

    private static Task ArrayMemoryAsync()
    {
        var n = LanguageBenchmarks.Settings.ArrayElementCount;
        ((Action)LanguageBenchmarks.ArrayFillAndSum).LogExecutionTime($"Array fill and sum ({n:N0} ints)");
        return Task.CompletedTask;
    }

    private static Task BufferReuseAsync()
    {
        var s = LanguageBenchmarks.Settings;
        ((Action)LanguageBenchmarks.BufferReuseOps).LogExecutionTime(
            $"Buffer reuse ({s.SpanOuterIterations:N0} × {s.SpanElementCount})");
        return Task.CompletedTask;
    }

    private static Task MemoryFillCopyAsync()
    {
        var n = LanguageBenchmarks.Settings.UnsafeElementCount;
        ((Action)LanguageBenchmarks.MemoryFillAndCopy).LogExecutionTime(
            $"Memory fill and copy ({n:N0} ints)");
        return Task.CompletedTask;
    }
}
