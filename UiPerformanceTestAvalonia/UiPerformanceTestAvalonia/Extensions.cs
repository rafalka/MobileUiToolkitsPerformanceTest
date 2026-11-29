#nullable enable

using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia.Platform;

namespace UiPerformanceTestAvalonia;

public static class Extensions
{
    /// <summary>
    /// Display / log name used for app-start events and window titles.
    /// </summary>
    public const string AppTitle = "UI Perf Test Avalonia";

    public const char LineChar = '\u25ac';
    public const string ShortLine = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac";
    public const string LongLine = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac";
    public const string LinePrefix = "\u2588 ";

    public static async Task<string> LoadAvaloniaTextAsset(string name)
    {
        //var assets = (Avalonia.Application.Current as App).A;
        var assembly = typeof(Extensions).Assembly.GetName().Name;
        using var stream = AssetLoader.Open(new Uri($"avares://{assembly}/Assets/{name}")); //  assets.Open(new Uri($"avares://UiPerformanceTestAvalonia/Assets/{name}"));
        using var reader = new StreamReader(stream);
        var contents = await reader.ReadToEndAsync();
        return contents;
    }

    public static void LogExecutionTime(this Action action, [CallerArgumentExpression(nameof(action))] string name = null!)
    {
        Console.WriteLine($"{LongLine}\n{LinePrefix} Executing \"{name}\"...");
        var logger = new Stopwatch();
        try
        {
            logger.Start();
            action();
        }
        finally
        {
            logger.Stop();
            Console.WriteLine($"{ShortLine}\n{LinePrefix} \"{name}\" execution completed in {logger.ElapsedMilliseconds} ms\n{LongLine}");
        }
    }

    public static T LogExecutionTime<T>(this Func<T> action, [CallerArgumentExpression(nameof(action))] string name = null!)
    {
        Console.WriteLine($"{LongLine}\n{LinePrefix} Executing \"{name}\"...");
        var logger = new Stopwatch();
        try
        {
            logger.Start();
            var result = action();
            return result;
        }
        finally
        {
            logger.Stop();
            Console.WriteLine($"{ShortLine}\n{LinePrefix} \"{name}\" execution completed in {logger.ElapsedMilliseconds} ms\n{LongLine}");
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> asynchronously and logs wall-clock duration in milliseconds.
    /// </summary>
    public static async Task LogExecutionTimeAsync(this Func<Task> action, [CallerArgumentExpression(nameof(action))] string name = null!)
    {
        Console.WriteLine($"{LongLine}\n{LinePrefix} Executing \"{name}\"...");
        var logger = Stopwatch.StartNew();
        try
        {
            await action().ConfigureAwait(false);
        }
        finally
        {
            logger.Stop();
            Console.WriteLine($"{ShortLine}\n{LinePrefix} \"{name}\" execution completed in {logger.ElapsedMilliseconds} ms\n{LongLine}");
        }
    }

    public static void Forget(this Task task) => task.ContinueWith(LogTaskExceptions, TaskContinuationOptions.OnlyOnFaulted);

    public static void ForgetSilently(this Task task) =>
        task.ContinueWith(_ => { /*do nothing*/ }, TaskContinuationOptions.OnlyOnFaulted);

    public static void LogTaskExceptions(this Task task) => LogAggregatedExceptions(task.Exception);

    public static void LogAggregatedExceptions(this AggregateException? aggregatedException)
    {
        if (aggregatedException == null) return;
        Console.WriteLine($"{LongLine}\n{LinePrefix} Task Exceptions:");
        foreach (var exception in aggregatedException.InnerExceptions)
        {
            if (exception is not OperationCanceledException)
            {
                Console.WriteLine($"{LinePrefix} {exception}\n{ShortLine}");
            }
        }
    }

    public static void LogException(this Exception? exception)
    {
        if (exception is not OperationCanceledException)
        {
            Console.WriteLine($"{LongLine}\n{LinePrefix} EXCEPTION:\n{LinePrefix} {exception}\n{ShortLine}");
        }
    }
}
