#nullable enable

using System.Text;
using Newtonsoft.Json;

namespace UiPerformanceTestMaui.TestPages.Benchmarks;

/// <summary>
/// .NET BCL / framework microbenchmarks covering collections, strings, allocation volume,
/// file I/O, and JSON deserialization of the shared <c>LocationSchedules.json</c> asset.
/// </summary>
internal static class FrameworkBenchmarks
{
    /// <summary>Elements added to <see cref="List{T}"/> and arrays in collection tests.</summary>
    public const int CollectionElementCount = 2_000_000;

    /// <summary>Entries inserted into dictionary lookup tests.</summary>
    public const int DictionaryEntryCount = 500_000;

    /// <summary>Concatenation iterations for string workloads (kept modest because naive += is O(n²)).</summary>
    public const int StringConcatIterations = 10_000;

    /// <summary>Objects allocated in the managed-memory pressure test.</summary>
    public const int AllocationObjectCount = 500_000;

    /// <summary>Payload size written and read in the file I/O test (bytes).</summary>
    public const int FilePayloadBytes = 2 * 1024 * 1024;

    /// <summary>
    /// Adds and enumerates a large <see cref="List{T}"/>.
    /// </summary>
    public static void ListAddAndEnumerate()
    {
        var list = new List<int>(CollectionElementCount);
        for (var i = 0; i < CollectionElementCount; i++)
            list.Add(i);

        var sum = 0;
        foreach (var value in list)
            sum += value;

        BenchmarkSink.Consume(sum);
        BenchmarkSink.Consume(list);
    }

    /// <summary>
    /// Grows an array with <see cref="Array.Resize{T}"/> then copies with <see cref="Array.Copy(Array, Array, int)"/>.
    /// </summary>
    public static void ArrayResizeAndCopy()
    {
        var source = Array.Empty<int>();
        for (var i = 0; i < CollectionElementCount; i++)
        {
            if (i == source.Length)
                Array.Resize(ref source, Math.Max(4, source.Length * 2));
            source[i] = i;
        }

        // Trim to exact length used by the fill loop.
        Array.Resize(ref source, CollectionElementCount);

        var destination = new int[CollectionElementCount];
        Array.Copy(source, destination, CollectionElementCount);

        var sum = 0;
        for (var i = 0; i < destination.Length; i++)
            sum += destination[i];

        BenchmarkSink.Consume(sum);
        BenchmarkSink.Consume(destination);
    }

    /// <summary>
    /// Inserts and looks up entries in a <see cref="Dictionary{TKey,TValue}"/>.
    /// </summary>
    public static void DictionaryInsertAndLookup()
    {
        var map = new Dictionary<int, int>(DictionaryEntryCount);
        for (var i = 0; i < DictionaryEntryCount; i++)
            map[i] = i * 3;

        var sum = 0;
        for (var i = 0; i < DictionaryEntryCount; i++)
            sum += map[i];

        BenchmarkSink.Consume(sum);
        BenchmarkSink.Consume(map);
    }

    /// <summary>
    /// Compares naive string concatenation with <see cref="StringBuilder"/> for the same workload.
    /// Each half is logged separately.
    /// </summary>
    public static void StringConcatVsBuilder()
    {
        ((Action)NaiveStringConcat).LogExecutionTime("Naive string concatenation");
        ((Action)StringBuilderAppend).LogExecutionTime("StringBuilder append");
    }

    /// <summary>
    /// Builds a string with repeated <c>+=</c> concatenation (quadratic allocation pattern).
    /// </summary>
    public static void NaiveStringConcat()
    {
        var text = string.Empty;
        for (var i = 0; i < StringConcatIterations; i++)
            text += "x";
        BenchmarkSink.Consume(text.Length);
        BenchmarkSink.Consume(text);
    }

    /// <summary>
    /// Builds a string with <see cref="StringBuilder"/> for the same character count as
    /// <see cref="NaiveStringConcat"/>.
    /// </summary>
    public static void StringBuilderAppend()
    {
        var builder = new StringBuilder(StringConcatIterations);
        for (var i = 0; i < StringConcatIterations; i++)
            builder.Append('x');
        var text = builder.ToString();
        BenchmarkSink.Consume(text.Length);
        BenchmarkSink.Consume(text);
    }

    /// <summary>
    /// Allocates many short-lived objects and reports estimated managed bytes via
    /// <see cref="GC.GetTotalMemory"/>. Absolute timings and byte deltas are informative but
    /// not as stable as CPU microbenchmarks because of GC scheduling.
    /// </summary>
    public static void ManagedAllocationPressure()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var beforeBytes = GC.GetTotalMemory(forceFullCollection: false);
        var beforeGen0 = GC.CollectionCount(0);

        var holders = new object[AllocationObjectCount];
        for (var i = 0; i < AllocationObjectCount; i++)
            holders[i] = new AllocationPayload(i, i * 2L, i.ToString());

        var afterBytes = GC.GetTotalMemory(forceFullCollection: false);
        var afterGen0 = GC.CollectionCount(0);

        var allocatedApprox = Math.Max(0, afterBytes - beforeBytes);
        Extensions.LogLine(
            $"{Extensions.LinePrefix} Approx allocated: {allocatedApprox:N0} bytes; Gen0 collections during test: {afterGen0 - beforeGen0}");

        var checksum = 0;
        for (var i = 0; i < holders.Length; i++)
            checksum += ((AllocationPayload)holders[i]).Id;
        BenchmarkSink.Consume(checksum);
        BenchmarkSink.Consume(holders);
    }

    /// <summary>
    /// Writes a fixed-size payload to the app cache directory, reads it back, then deletes the file.
    /// </summary>
    public static async Task FileWriteAndRead()
    {
        var path = Path.Combine(FileSystem.CacheDirectory, $"uiperf-bench-{Guid.NewGuid():N}.bin");
        var payload = new byte[FilePayloadBytes];
        for (var i = 0; i < payload.Length; i++)
            payload[i] = (byte)(i & 0xFF);

        try
        {
            await ((Func<Task>)(() => File.WriteAllBytesAsync(path, payload)))
                .LogExecutionTimeAsync("File.WriteAllBytesAsync");

            byte[] roundTrip = [];
            await ((Func<Task>)(async () => { roundTrip = await File.ReadAllBytesAsync(path); }))
                .LogExecutionTimeAsync("File.ReadAllBytesAsync");

            if (roundTrip.Length != payload.Length)
                throw new InvalidOperationException("File round-trip length mismatch.");

            BenchmarkSink.Consume(roundTrip.Length);
            BenchmarkSink.Consume(roundTrip);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    /// <summary>
    /// Loads <c>LocationSchedules.json</c> from the app package and deserializes it to
    /// <see cref="List{T}"/> of <see cref="LocationsScheduleVm"/> with Newtonsoft.Json.
    /// Load and deserialize steps are timed separately.
    /// </summary>
    public static async Task JsonDeserializeLocationSchedules()
    {
        string json = string.Empty;
        await ((Func<Task>)(async () => { json = await Extensions.LoadMauiTextAsset("LocationSchedules.json"); }))
            .LogExecutionTimeAsync("Load LocationSchedules.json asset");

        List<LocationsScheduleVm>? schedules = null;
        ((Action)(() => { schedules = JsonConvert.DeserializeObject<List<LocationsScheduleVm>>(json); }))
            .LogExecutionTime("Deserialize LocationSchedules.json");

        if (schedules is null)
            throw new InvalidOperationException("Deserialization returned null.");

        Extensions.LogLine(
            $"{Extensions.LinePrefix} Stores: {schedules.Count}; Employees: {schedules.Sum(s => s.EmployeeSchedules.Count)}; JSON chars: {json.Length:N0}");

        BenchmarkSink.Consume(schedules.Count);
        BenchmarkSink.Consume(schedules);
    }

    /// <summary>
    /// Small reference type used only to create measurable managed allocations.
    /// </summary>
    /// <param name="Id">Synthetic identifier.</param>
    /// <param name="Value">Synthetic numeric payload.</param>
    /// <param name="Label">Synthetic string payload.</param>
    private sealed record AllocationPayload(int Id, long Value, string Label);
}
