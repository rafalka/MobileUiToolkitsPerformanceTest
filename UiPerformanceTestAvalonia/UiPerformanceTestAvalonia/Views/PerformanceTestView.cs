#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using UiPerformanceTestAvalonia.Models;

namespace UiPerformanceTestAvalonia.Views;

using static Extensions;

/// <summary>
/// Shared host for timed performance tests: launcher generation, prepare/run/finalize,
/// stopwatch logging, and last-execution labels. Concrete views supply layout.
/// </summary>
public abstract class PerformanceTestView : UserControl
{
    private readonly Dictionary<string, TextBlock> _lastExecutionLabels = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (long Sum, int Count)> _executionStats = new(StringComparer.Ordinal);
    private readonly StringBuilder _details = new();
    private bool _isRunning;
    private Border? _detailsOverlay;
    private TextBlock? _detailsText;

    /// <summary>Height of the one-line summary row, the same in every app of the suite.</summary>
    protected const double SummaryRowHeight = 48;

    /// <summary>Scenario title written to performance logs when this view is opened.</summary>
    public abstract string PageTitle { get; }

    /// <summary>Tests offered by this view.</summary>
    protected abstract ICollection<TestSpec> Tests { get; }

    /// <summary>Panel that receives one launcher per <see cref="TestSpec"/>.</summary>
    protected abstract Panel TestButtonsHost { get; }

    /// <summary>One-line summary of the current / last test ("Test completed in …").</summary>
    protected TextBlock OutputLabel { get; } = new()
    {
        Text = "Ready",
        FontSize = 12,
        TextWrapping = TextWrapping.NoWrap,
        TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>
    /// Builds the summary row: <see cref="OutputLabel"/> and a "Details…" button that shows every log
    /// line of the last test.
    /// </summary>
    protected Control CreateSummaryBar()
    {
        var details = new Button
        {
            Content = "Details…",
            Padding = new Thickness(12, 6),
            VerticalAlignment = VerticalAlignment.Center,
        };
        details.Click += (_, _) => ShowDetails();

        var bar = new Grid
        {
            Height = SummaryRowHeight,
            Margin = new Thickness(8, 0),
            ColumnDefinitions = new ColumnDefinitions
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
            },
            ColumnSpacing = 8,
        };
        Grid.SetColumn(OutputLabel, 0);
        Grid.SetColumn(details, 1);
        bar.Children.Add(OutputLabel);
        bar.Children.Add(details);
        return bar;
    }

    /// <summary>
    /// Puts <paramref name="page"/> under a hidden overlay that shows the details of the last test.
    /// Avalonia has no built-in message box on Android, so the "popup" is a panel over the page.
    /// </summary>
    protected Control WithDetailsOverlay(Control page)
    {
        // Fixed light colors: the panel is white in both the light and the dark theme.
        _detailsText = new TextBlock
        {
            Foreground = Brushes.Black,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
        };
        var close = new Button
        {
            Content = "Close",
            Foreground = Brushes.Black,
            Background = Brushes.LightGray,
            Padding = new Thickness(12, 6),
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        close.Click += (_, _) => _detailsOverlay!.IsVisible = false;

        var panel = new DockPanel { Margin = new Thickness(16) };
        var title = new TextBlock { Text = "Details", Foreground = Brushes.Black, FontSize = 18, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(title, Dock.Top);
        DockPanel.SetDock(close, Dock.Bottom);
        panel.Children.Add(title);
        panel.Children.Add(close);
        panel.Children.Add(new ScrollViewer { Content = _detailsText });

        _detailsOverlay = new Border
        {
            IsVisible = false,
            Background = Brushes.White,
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(16),
            Child = panel,
        };

        var root = new Panel();
        root.Children.Add(page);
        root.Children.Add(_detailsOverlay);
        return root;
    }

    private void ShowDetails()
    {
        if (_detailsOverlay == null || _detailsText == null)
            return;

        string raw;
        lock (_details)
            raw = _details.ToString();

        var lines = raw
            .Split('\n')
            .Select(line => NormalizeLogLine(line.Contains('\r') ? line[(line.LastIndexOf('\r') + 1)..] : line))
            .Where(line => line.Length > 0);
        var text = string.Join('\n', lines);
        _detailsText.Text = text.Length > 0 ? text : "No test has run yet.";
        _detailsOverlay.IsVisible = true;
    }

    private static string NormalizeLogLine(string line)
    {
        line = line.Trim();
        if (line.Length == 0 || line.All(c => c == LineChar))
            return string.Empty;
        if (line.StartsWith(LinePrefix, StringComparison.Ordinal))
            line = line[LinePrefix.Length..].TrimStart();
        return line;
    }

    /// <summary>
    /// Logs the size of the test area once, so the suite can check it is the same in every app.
    /// </summary>
    protected static void LogTestAreaSize(double width, double height) =>
        Console.WriteLine($"{LinePrefix}Test area: {width:0} x {height:0} dp");

    /// <summary>
    /// When <see langword="true"/>, completion logs split pre-paint vs UI rendering time.
    /// </summary>
    protected virtual bool ReportUiRenderingSplit => true;

    /// <summary>
    /// Builds the control that hosts a test start button and its last-execution-time label.
    /// </summary>
    protected abstract Control CreateTestLauncher(Button startButton, TextBlock lastExecutionLabel);

    /// <summary>
    /// Creates a label used to show last and average completed durations for a test.
    /// </summary>
    protected virtual TextBlock CreateLastExecutionLabel() =>
        new()
        {
            Text = string.Empty,
            FontSize = 11,
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        };

    /// <summary>
    /// Formats last and average durations shown under/beside each test launcher.
    /// </summary>
    protected static string FormatExecutionTimes(long lastMilliseconds, long averageMilliseconds) =>
        $"last: {lastMilliseconds} ms, avg: {averageMilliseconds} ms";

    /// <summary>
    /// Creates one launcher per test. Call after named hosts are assigned.
    /// </summary>
    protected void GenerateTestButtons()
    {
        _lastExecutionLabels.Clear();
        _executionStats.Clear();
        TestButtonsHost.Children.Clear();

        foreach (var test in Tests)
        {
            var button = new Button
            {
                Content = test.Title,
                Padding = new Avalonia.Thickness(12, 6),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            };
            var lastExecutionLabel = CreateLastExecutionLabel();
            _lastExecutionLabels[test.Title] = lastExecutionLabel;
            button.Click += (_, _) => RunTestClicked(test).Forget();
            TestButtonsHost.Children.Add(CreateTestLauncher(button, lastExecutionLabel));
        }
    }

    private async Task RunTestClicked(TestSpec test)
    {
        // One run at a time: the console capture belongs to the current run.
        if (_isRunning)
            return;
        _isRunning = true;

        var output = $"Starting test {test.Title}: {test.Description}";
        lock (_details)
            _details.Clear();
        LogCapture.Begin(_details);
        try
        {
            Console.WriteLine($"{LongLine}\n{LinePrefix}{output}");
            OutputLabel.Text = output;

            if (test.PrepareAction != null)
                await test.PrepareAction();

            // Drop previous generated UI, then GC, before timing the next run.
            ClearPreviousTestUi();
            CollectGarbageBeforeTest();

            await StartTest(test);
        }
        catch (Exception e)
        {
            // Prepare or finalize failed: report it instead of timing anything.
            e.LogException();
            OutputLabel.Text = $"Test failed: {e.Message}";
        }
        finally
        {
            LogCapture.End();
            _isRunning = false;
        }
    }

    /// <summary>
    /// Clears any previous test UI from the page. UI benchmark views override this to null out
    /// <c>PageContent</c>; language/framework views leave it as a no-op.
    /// </summary>
    protected virtual void ClearPreviousTestUi()
    {
    }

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
            stopwatch.Start();
            await test.TestAction();
        }
        catch (Exception e)
        {
            e.LogException();
        }
        finally
        {
            var prePaintTime = stopwatch.ElapsedMilliseconds;
            // Avalonia measures, arranges and records the new visuals in its Render-priority job, which runs
            // after Normal-priority jobs: stopping the clock at Background priority (below Render) includes
            // that work, as the other apps include their first layout/draw pass. Benchmark pages attach no UI.
            var stopPriority = ReportUiRenderingSplit ? DispatcherPriority.Background : DispatcherPriority.Normal;
            await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                stopwatch.Stop();
                var totalTime = stopwatch.ElapsedMilliseconds;
                ReportLastExecutionTime(test.Title, totalTime);
                var output = ReportUiRenderingSplit
                    ? $"UI rendering: {totalTime - prePaintTime}ms\n{LinePrefix}Test completed in {totalTime}ms"
                    : $"Test completed in {totalTime}ms";
                Console.WriteLine($"{LinePrefix}{output}\n{LongLine}");
                OutputLabel.Text = $"Test completed in {totalTime}ms";
                if (test.FinalizeAction != null)
                    await test.FinalizeAction();
            }, stopPriority);
        }
    }

    /// <summary>
    /// Updates the on-page last/average execution label for <paramref name="testTitle"/>.
    /// </summary>
    protected void ReportLastExecutionTime(string testTitle, long elapsedMilliseconds)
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
    /// Runs every test except <paramref name="runAllTitle"/>, updating each sub-test label.
    /// </summary>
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
            await Dispatcher.UIThread.InvokeAsync(() => ReportLastExecutionTime(title, elapsed));
        }
    }
}
