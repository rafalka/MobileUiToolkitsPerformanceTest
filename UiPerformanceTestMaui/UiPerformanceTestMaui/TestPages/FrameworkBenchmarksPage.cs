#nullable enable

using UiPerformanceTestMaui.TestPages.Benchmarks;

namespace UiPerformanceTestMaui.TestPages;

/// <summary>
/// Hosts .NET BCL / framework microbenchmarks (collections, strings, allocation, file I/O, JSON).
/// </summary>
public sealed class FrameworkBenchmarksPage : BenchmarkBasePage
{
    /// <inheritdoc />
    protected override string PageTitle => "Framework Benchmarks (.NET BCL)";

    /// <inheritdoc />
    protected override ICollection<TestSpec> Tests =>
    [
        new("Run All", "Runs every framework microbenchmark in sequence", RunAllAsync),
        new("List<>", $"Add and enumerate {FrameworkBenchmarks.CollectionElementCount:N0} ints", ListAsync),
        new("Array Resize/Copy", $"Grow and copy {FrameworkBenchmarks.CollectionElementCount:N0} ints", ArrayAsync),
        new("Dictionary", $"Insert and lookup {FrameworkBenchmarks.DictionaryEntryCount:N0} entries", DictionaryAsync),
        new("Strings", "Naive concatenation vs StringBuilder", StringsAsync),
        new("Memory Allocation", $"Allocate {FrameworkBenchmarks.AllocationObjectCount:N0} objects; log approx bytes", MemoryAsync),
        new("File I/O", $"Write/read {FrameworkBenchmarks.FilePayloadBytes / (1024 * 1024)} MiB in cache directory", FileIoAsync),
        new("JSON LocationSchedules", "Load asset and deserialize LocationSchedules.json", JsonAsync),
    ];

    private Task RunAllAsync() => RunAllChildTestsAsync();

    private static Task ListAsync()
    {
        ((Action)FrameworkBenchmarks.ListAddAndEnumerate).LogExecutionTime("List add and enumerate");
        return Task.CompletedTask;
    }

    private static Task ArrayAsync()
    {
        ((Action)FrameworkBenchmarks.ArrayResizeAndCopy).LogExecutionTime("Array resize and copy");
        return Task.CompletedTask;
    }

    private static Task DictionaryAsync()
    {
        ((Action)FrameworkBenchmarks.DictionaryInsertAndLookup).LogExecutionTime("Dictionary insert and lookup");
        return Task.CompletedTask;
    }

    private static Task StringsAsync()
    {
        FrameworkBenchmarks.StringConcatVsBuilder();
        return Task.CompletedTask;
    }

    private static Task MemoryAsync()
    {
        ((Action)FrameworkBenchmarks.ManagedAllocationPressure).LogExecutionTime("Managed allocation pressure");
        return Task.CompletedTask;
    }

    private static Task FileIoAsync() => FrameworkBenchmarks.FileWriteAndRead();

    private static Task JsonAsync() => FrameworkBenchmarks.JsonDeserializeLocationSchedules();
}
