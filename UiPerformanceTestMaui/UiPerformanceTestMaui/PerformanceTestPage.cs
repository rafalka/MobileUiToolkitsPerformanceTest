using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace UiPerformanceTestMaui;

using static Extensions;

/// <summary>
/// Describes a single timed test shown as a button on a <see cref="PerformanceTestPage"/>.
/// </summary>
/// <param name="Title">Short button label.</param>
/// <param name="Description">Logged when the test starts.</param>
/// <param name="TestAction">Work measured by the page stopwatch.</param>
/// <param name="PrepareAction">Optional setup run before timing starts.</param>
/// <param name="FinalizeAction">Optional cleanup run after timing and logging complete.</param>
public record TestSpec(
    string Title,
    string Description,
    Func<Task> TestAction,
    Func<Task>? PrepareAction = null,
    Func<Task>? FinalizeAction = null);

/// <summary>
/// Shared host for timed performance tests: button generation, prepare/run/finalize,
/// stopwatch logging, and on-page output. Concrete pages supply layout and test lists.
/// </summary>
public abstract class PerformanceTestPage : ContentPage
{
    private bool _outputHasIncompleteLine;

    /// <summary>Tests offered by this page.</summary>
    protected abstract ICollection<TestSpec> Tests { get; }

    /// <summary>
    /// Title shown in the navigation bar when the page is pushed inside a <see cref="NavigationPage"/>.
    /// </summary>
    protected abstract string PageTitle { get; }

    /// <summary>Layout that receives one button per <see cref="TestSpec"/>.</summary>
    protected abstract Layout TestButtonsHost { get; }

    /// <summary>Label that mirrors recent log lines on screen.</summary>
    protected abstract Label OutputLabel { get; }

    /// <summary>
    /// Maximum number of log lines retained in <see cref="OutputLabel"/>.
    /// UI pages keep a short strip; benchmark pages can show more.
    /// </summary>
    protected virtual int MaxOutputLines => 5;

    /// <summary>
    /// When <see langword="true"/>, completion logs split pre-paint vs UI rendering time
    /// (meaningful for pages that attach views). Benchmark pages omit that split.
    /// </summary>
    protected virtual bool ReportUiRenderingSplit => true;

    private readonly Dictionary<string, Label> _lastExecutionLabels = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (long Sum, int Count)> _executionStats = new(StringComparer.Ordinal);

    /// <summary>
    /// Builds the control that hosts a test start button and its last-execution-time label.
    /// UI pages place the time below the button; language/framework pages place it beside.
    /// </summary>
    /// <param name="startButton">Button that starts the test.</param>
    /// <param name="lastExecutionLabel">Label updated after each completed run.</param>
    /// <returns>View added to <see cref="TestButtonsHost"/>.</returns>
    protected abstract View CreateTestLauncher(Button startButton, Label lastExecutionLabel);

    /// <summary>
    /// Creates a label used to show last and average completed durations for a test.
    /// </summary>
    protected virtual Label CreateLastExecutionLabel() =>
        new()
        {
            Text = string.Empty,
            FontSize = 11,
            TextColor = Colors.Gray,
            LineBreakMode = LineBreakMode.WordWrap,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
        };

    /// <summary>
    /// Formats last and average durations shown under/beside each test launcher.
    /// </summary>
    protected static string FormatExecutionTimes(long lastMilliseconds, long averageMilliseconds) =>
        $"last: {lastMilliseconds} ms, avg: {averageMilliseconds} ms";

    /// <summary>
    /// Gets the display title for a concrete <see cref="PerformanceTestPage"/> type
    /// without running its constructor.
    /// </summary>
    public static string GetPageTitleForType(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        if (!typeof(PerformanceTestPage).IsAssignableFrom(pageType) || pageType.IsAbstract)
            throw new ArgumentException($"Type must be a concrete {nameof(PerformanceTestPage)} subclass.", nameof(pageType));

        var page = (PerformanceTestPage)RuntimeHelpers.GetUninitializedObject(pageType);
        return page.PageTitle;
    }

    /// <summary>
    /// Creates one launcher per test and wires click handlers. Call after the page layout
    /// (and named hosts) are initialized.
    /// </summary>
    protected void GenerateTestButtons()
    {
        Title = PageTitle;
        _lastExecutionLabels.Clear();
        _executionStats.Clear();
        TestButtonsHost.Children.Clear();

        foreach (var test in Tests)
        {
            var button = new Button
            {
                Text = test.Title,
                HorizontalOptions = LayoutOptions.Fill,
            };
            var lastExecutionLabel = CreateLastExecutionLabel();
            _lastExecutionLabels[test.Title] = lastExecutionLabel;

            button.Clicked += (_, _) => RunTestClicked(test).Forget();
            TestButtonsHost.Children.Add(CreateTestLauncher(button, lastExecutionLabel));
        }
    }

    private async Task RunTestClicked(TestSpec test)
    {
        var output = $"Starting test {test.Title}: {test.Description}";
        LogLine($"{LongLine}\n{LinePrefix}{output}");
        _outputHasIncompleteLine = false;
        OutputLabel.Text = output;

        if (test.PrepareAction != null)
            await test.PrepareAction();

        // Drop previous generated UI, then GC, before timing the next run.
        ClearPreviousTestUi();
        CollectGarbageBeforeTest();

        await Dispatcher.DispatchAsync(() => StartTest(test));
    }

    /// <summary>
    /// Clears any previous test UI from the page. UI benchmark pages override this to null out
    /// <c>PageContent</c>; language/framework pages leave it as a no-op.
    /// </summary>
    protected virtual void ClearPreviousTestUi()
    {
    }

    /// <summary>
    /// Awaited after the test action and before the closing UI-thread dispatch that stops the stopwatch.
    /// Pages whose views measure and draw outside the MAUI layout pass (e.g. a DrawnUi GPU canvas that
    /// lays out in its render callback) complete it once their first frame has been drawn, so that work
    /// is included in the measured time.
    /// </summary>
    protected virtual Task WaitForTestUiRenderedAsync() => Task.CompletedTask;

    /// <summary>
    /// Forces a full GC cycle after prepare / UI clear and before the timed test action begins,
    /// so prior allocations do not inflate the next run.
    /// </summary>
    private static void CollectGarbageBeforeTest()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private async Task StartTest(TestSpec test)
    {
        var stopwatch = new Stopwatch();
        try
        {
            MessageLogged += AddMessageToOutput;
            stopwatch.Start();
            await test.TestAction();
        }
        catch (Exception e)
        {
            e.TrackError();
        }
        finally
        {
            var prePaintTime = stopwatch.ElapsedMilliseconds;
            await WaitForTestUiRenderedAsync();
            await Dispatcher.DispatchAsync(async () =>
            {
                stopwatch.Stop();
                var totalTime = stopwatch.ElapsedMilliseconds;
                UpdateLastExecutionTime(test.Title, totalTime);
                var output = ReportUiRenderingSplit
                    ? $"UI rendering: {totalTime - prePaintTime}ms\n{LinePrefix}Test completed in {totalTime}ms"
                    : $"Test completed in {totalTime}ms";
                LogLine($"{LinePrefix}{output}\n{LongLine}");
                if (test.FinalizeAction != null)
                    await test.FinalizeAction();
                MessageLogged -= AddMessageToOutput;
            });
        }
    }

    private void UpdateLastExecutionTime(string testTitle, long elapsedMilliseconds)
    {
        if (!_executionStats.TryGetValue(testTitle, out var stats))
            stats = (0, 0);

        stats = (stats.Sum + elapsedMilliseconds, stats.Count + 1);
        _executionStats[testTitle] = stats;
        var average = stats.Sum / stats.Count;

        if (_lastExecutionLabels.TryGetValue(testTitle, out var label))
            label.Text = FormatExecutionTimes(elapsedMilliseconds, average);
    }

    /// <summary>
    /// Updates the on-page last-execution label for <paramref name="testTitle"/> (no-op if unknown).
    /// Safe to call from a "Run All" loop so sub-test labels stay in sync.
    /// </summary>
    /// <param name="testTitle">Exact <see cref="TestSpec.Title"/> of the sub-test.</param>
    /// <param name="elapsedMilliseconds">Measured duration for that sub-test.</param>
    protected void ReportLastExecutionTime(string testTitle, long elapsedMilliseconds) =>
        UpdateLastExecutionTime(testTitle, elapsedMilliseconds);

    /// <summary>
    /// Runs every test on this page except <paramref name="runAllTitle"/>, timing each one and
    /// updating its last-execution label as it finishes. Intended for "Run All" actions.
    /// </summary>
    /// <param name="runAllTitle">Title of the aggregate test to skip (default <c>Run All</c>).</param>
    protected async Task RunAllChildTestsAsync(string runAllTitle = "Run All")
    {
        foreach (var test in Tests)
        {
            if (string.Equals(test.Title, runAllTitle, StringComparison.Ordinal))
                continue;

            if (test.PrepareAction != null)
                await test.PrepareAction();

            ClearPreviousTestUi();
            CollectGarbageBeforeTest();

            var stopwatch = Stopwatch.StartNew();
            await test.TestAction();
            stopwatch.Stop();

            var title = test.Title;
            var elapsed = stopwatch.ElapsedMilliseconds;
            await Dispatcher.DispatchAsync(() => ReportLastExecutionTime(title, elapsed));
        }
    }

    private void AddMessageToOutput(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;

        Dispatcher.Dispatch(() =>
        {
            var lines = string.IsNullOrEmpty(OutputLabel.Text)
                ? new List<string>()
                : OutputLabel.Text.Split('\n').ToList();

            var currentLine = string.Empty;
            if (_outputHasIncompleteLine && lines.Count > 0)
            {
                currentLine = lines[^1];
                lines.RemoveAt(lines.Count - 1);
            }

            var lineOpen = _outputHasIncompleteLine;
            foreach (var ch in message)
            {
                if (ch == '\r')
                {
                    currentLine = string.Empty;
                    lineOpen = true;
                    continue;
                }

                if (ch == '\n')
                {
                    AppendSanitizedLine(lines, currentLine);
                    currentLine = string.Empty;
                    lineOpen = false;
                    continue;
                }

                currentLine += ch;
                lineOpen = true;
            }

            if (lineOpen)
            {
                var displayLine = NormalizeLogLine(currentLine);
                lines.Add(string.IsNullOrWhiteSpace(displayLine) ? currentLine : displayLine);
                _outputHasIncompleteLine = true;
            }
            else
            {
                _outputHasIncompleteLine = false;
            }

            var maxLines = MaxOutputLines;
            if (lines.Count > maxLines)
                lines = lines.GetRange(lines.Count - maxLines, maxLines);

            OutputLabel.Text = string.Join('\n', lines);
        });
    }

    private static void AppendSanitizedLine(List<string> lines, string line)
    {
        var normalized = NormalizeLogLine(line);
        if (!string.IsNullOrWhiteSpace(normalized))
            lines.Add(normalized);
    }

    private static string NormalizeLogLine(string line)
    {
        line = line.Trim();
        if (line.Length == 0)
            return string.Empty;

        if (line == LongLine || line == ShortLine || line.All(c => c == LineChar))
            return string.Empty;

        if (line.StartsWith(LinePrefix, StringComparison.Ordinal))
            line = line[LinePrefix.Length..].TrimStart();

        return line;
    }
}
