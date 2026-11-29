#nullable enable

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace UiPerformanceTestAvalonia.Views.Benchmarks;

using static Extensions;

/// <summary>
/// C# / CLR language-level microbenchmarks. Workload sizes come from
/// <c>LanguageBenchmarks.json</c>.
/// </summary>
internal static class LanguageBenchmarks
{
    private static readonly SemaphoreSlim LoadGate = new(1, 1);
    private static LanguageBenchmarkSettings? _settings;

    /// <summary>Current workload sizes after <see cref="EnsureSettingsAsync"/>.</summary>
    public static LanguageBenchmarkSettings Settings =>
        _settings ?? throw new InvalidOperationException(
            $"{LanguageBenchmarkSettings.AssetFileName} has not been loaded. Call {nameof(EnsureSettingsAsync)} first.");

    /// <summary>Loads and caches settings from the packaged JSON asset.</summary>
    public static async Task EnsureSettingsAsync()
    {
        if (_settings is not null)
            return;

        await LoadGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_settings is not null)
                return;

            var json = await Extensions.LoadAvaloniaTextAsset(LanguageBenchmarkSettings.AssetFileName)
                .ConfigureAwait(false);
            _settings = LanguageBenchmarkSettings.FromJson(json);
            Console.WriteLine($"{LinePrefix} Loaded {LanguageBenchmarkSettings.AssetFileName}");
        }
        finally
        {
            LoadGate.Release();
        }
    }

    /// <summary>Accumulates integers in a tight for-loop.</summary>
    public static void IntegerForLoop()
    {
        var iterations = Settings.IntegerLoopIterations;
        var sum = 0;
        for (var i = 0; i < iterations; i++)
            sum += i;
        BenchmarkSink.Consume(sum);
    }

    /// <summary>Multiply/add/divide floating-point work.</summary>
    public static void FloatingPointOps()
    {
        var iterations = Settings.FloatingPointIterations;
        double acc = 1.0;
        for (var i = 1; i <= iterations; i++)
        {
            acc = acc * 1.0000001 + i * 0.0000001;
            acc /= 1.00000005;
        }

        BenchmarkSink.Consume(acc);
    }

    /// <summary>Non-inlinable static method call overhead.</summary>
    public static void DirectMethodCalls()
    {
        var iterations = Settings.MethodCallIterations;
        var sum = 0;
        for (var i = 0; i < iterations; i++)
            sum += NonInlineAdd(sum, 1);
        BenchmarkSink.Consume(sum);
    }

    /// <summary>Interface virtual method call overhead.</summary>
    public static void VirtualMethodCalls()
    {
        var iterations = Settings.MethodCallIterations;
        IAdder adder = new Adder();
        var sum = 0;
        for (var i = 0; i < iterations; i++)
            sum = adder.Add(sum, 1);
        BenchmarkSink.Consume(sum);
    }

    /// <summary>Fill and sum a heap int array without List&lt;&gt;.</summary>
    public static void ArrayFillAndSum()
    {
        var count = Settings.ArrayElementCount;
        var data = new int[count];
        for (var i = 0; i < data.Length; i++)
            data[i] = i;

        var sum = 0;
        for (var i = 0; i < data.Length; i++)
            sum += data[i];

        BenchmarkSink.Consume(sum);
        BenchmarkSink.Consume(data);
    }

    /// <summary>
    /// Fills and reduces one reused heap buffer across many outer iterations.
    /// Same algorithm on every framework (no per-iteration allocation / stackalloc).
    /// </summary>
    public static void BufferReuseOps()
    {
        var outerIterations = Settings.SpanOuterIterations;
        var elementCount = Settings.SpanElementCount;
        var buffer = new int[elementCount];
        var total = 0;

        for (var outer = 0; outer < outerIterations; outer++)
        {
            for (var i = 0; i < buffer.Length; i++)
                buffer[i] = i + outer;

            var sum = 0;
            for (var i = 0; i < buffer.Length; i++)
                sum += buffer[i];
            total ^= sum;
        }

        BenchmarkSink.Consume(total);
        BenchmarkSink.Consume(buffer);
    }

    /// <summary>
    /// Element-wise fill, copy, and sum of two heap <c>int[]</c> buffers.
    /// Same algorithm on every framework (no unsafe pointers / bulk-copy APIs).
    /// </summary>
    public static void MemoryFillAndCopy()
    {
        var count = Settings.UnsafeElementCount;
        var source = new int[count];
        var destination = new int[count];

        for (var i = 0; i < count; i++)
            source[i] = i;

        for (var i = 0; i < count; i++)
            destination[i] = source[i];

        var sum = 0;
        for (var i = 0; i < count; i++)
            sum += destination[i];

        BenchmarkSink.Consume(sum);
        BenchmarkSink.Consume(destination);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int NonInlineAdd(int a, int b) => a + b;

    private interface IAdder
    {
        int Add(int a, int b);
    }

    private sealed class Adder : IAdder
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Add(int a, int b) => a + b;
    }
}
