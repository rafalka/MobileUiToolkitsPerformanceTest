#nullable enable

using System.Diagnostics;
using System.Runtime.CompilerServices;
using DrawnUi.Draw;

namespace UiPerformanceTestMaui;

public delegate void DebugLogHandler(string message);       

public static class Extensions
{
    
    public const char LineChar = '\u25ac';
    public const string ShortLine = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac";
    public const string LongLine = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac";
    public const string LinePrefix = "\u2588 ";

    
    public static event DebugLogHandler? MessageLogged;

    static Extensions()
    {
#if DEBUG && !DEBUG_OUTPUT_CONSOLE
        if (Debugger.IsAttached)
            MessageLogged += m => Debug.Write(m);
        else
#endif
            MessageLogged += Console.Write;
    }

    /// <summary>
    /// Writes raw text to the application log output without appending a newline.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public static void Log(string message) => MessageLogged?.Invoke(message);

    /// <summary>
    /// Writes a line to the application log output by appending a newline and calling <see cref="Log"/>.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void LogLine(string message) => Log(message + "\n");
    
    public static async Task<string> LoadMauiTextAsset(string name)
    {
        await using var stream = await FileSystem.OpenAppPackageFileAsync(name);
        using var reader = new StreamReader(stream);

        var contents = await reader.ReadToEndAsync();
        return contents;
    }

    public static T LogExecutionTime<T>(this Func<T> action, [CallerArgumentExpression(nameof(action))] string name = null!)
    {
        Log($"{LongLine}\n{LinePrefix} Executing \"{name}\"...\r");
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
            LogLine($"{LinePrefix} \"{name}\" execution completed in {logger.ElapsedMilliseconds} ms");
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> and logs wall-clock duration in milliseconds.
    /// </summary>
    /// <param name="action">The work to time.</param>
    /// <param name="name">Display name written to the log; defaults to the caller argument expression.</param>
    public static void LogExecutionTime(this Action action, [CallerArgumentExpression(nameof(action))] string name = null!)
    {
        Log($"{LongLine}\n{LinePrefix} Executing \"{name}\"...\r");
        var logger = Stopwatch.StartNew();
        try
        {
            action();
        }
        finally
        {
            logger.Stop();
            LogLine($"{LinePrefix} \"{name}\" execution completed in {logger.ElapsedMilliseconds} ms");
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> asynchronously and logs wall-clock duration in milliseconds.
    /// </summary>
    /// <param name="action">The asynchronous work to time.</param>
    /// <param name="name">Display name written to the log; defaults to the caller argument expression.</param>
    public static async Task LogExecutionTimeAsync(this Func<Task> action, [CallerArgumentExpression(nameof(action))] string name = null!)
    {
        Log($"{LongLine}\n{LinePrefix} Executing \"{name}\"...\r");
        var logger = Stopwatch.StartNew();
        try
        {
            await action().ConfigureAwait(false);
        }
        finally
        {
            logger.Stop();
            LogLine($"{LinePrefix} \"{name}\" execution completed in {logger.ElapsedMilliseconds} ms");
        }
    }

    public static void Forget(this Task task) => task.ContinueWith(LogTaskExceptions, TaskContinuationOptions.OnlyOnFaulted);

    public static void ForgetSilently(this Task task) =>
        task.ContinueWith(_ => { /*do nothing*/ }, TaskContinuationOptions.OnlyOnFaulted);

    public static void LogTaskExceptions(this Task task) => LogAggregatedExceptions(task.Exception);

    public static void LogAggregatedExceptions(this AggregateException? aggregatedException)
    {
        if (aggregatedException == null) return;
        LogLine($"{LongLine}\n{LinePrefix} Task Exceptions:");
        foreach (var exception in aggregatedException.InnerExceptions)
        {
            if (exception is not OperationCanceledException)
            {
                LogLine($"{LinePrefix} {exception}\n{ShortLine}");
            }
        }
    }    
    public static void TrackError(this Exception? exception)
    {
        if (exception is not OperationCanceledException)
        {
            LogLine($"{LongLine}\n{LinePrefix} EXCEPTION:\n{LinePrefix} {exception}\n{ShortLine}");
        }
    }
    
    public static void Add(this SkiaLayout grid, SkiaControl view, int column = 0, int row = 0)
    {
        grid.AddWithSpan(view, row, column, 1, 1);
    }
    /// <summary>
    /// Places <paramref name="view"/> into a DrawnUi grid cell. Missing row/column definitions are
    /// not created here: DrawnUi creates them from <see cref="SkiaLayout.DefaultRowDefinition"/> /
    /// <see cref="SkiaLayout.DefaultColumnDefinition"/>, and each <c>RowDefinitions.Add</c> re-walks
    /// every definition (O(n²) for large grids).
    /// </summary>
    public static void AddWithSpan(this SkiaLayout grid, SkiaControl view, int row = 0, int column = 0, int rowSpan = 1, int columnSpan = 1)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowSpan, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(columnSpan, 1);

        Grid.SetRow(view, row);
        Grid.SetRowSpan(view, rowSpan);
        Grid.SetColumn(view, column);
        Grid.SetColumnSpan(view, columnSpan);

        grid.Add(view);
    }
}