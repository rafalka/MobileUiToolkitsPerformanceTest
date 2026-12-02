#nullable enable

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace UiPerformanceTestAvalonia.Views;

/// <summary>
/// Host for non-UI (language / framework) benchmarks: vertical test buttons with last-run
/// time beside each button, and a one-line summary with a Details button — no content area
/// for rendered views.
/// </summary>
public abstract class BenchmarkBaseView : PerformanceTestView
{
    /// <summary>Vertical stack of benchmark launchers.</summary>
    protected StackPanel TestButtonsLayout { get; private set; } = null!;

    /// <inheritdoc />
    protected override Panel TestButtonsHost => TestButtonsLayout;

    /// <inheritdoc />
    protected override bool ReportUiRenderingSplit => false;

    /// <summary>Builds the vertical benchmark layout and generates launchers.</summary>
    protected BenchmarkBaseView()
    {
        BuildUI();
        GenerateTestButtons();
    }

    private void BuildUI()
    {
        var mainGrid = new Grid
        {
            Margin = new Thickness(12, 12, 12, 0),
            RowDefinitions = new RowDefinitions
            {
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = GridLength.Auto },
            },
        };

        TestButtonsLayout = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 10,
            Margin = new Thickness(0, 0, 0, 12),
        };

        var buttonsScroll = new ScrollViewer
        {
            Content = TestButtonsLayout,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };
        Grid.SetRow(buttonsScroll, 0);
        mainGrid.Children.Add(buttonsScroll);

        var summary = CreateSummaryBar();
        summary.Margin = new Thickness(0);
        Grid.SetRow(summary, 1);
        mainGrid.Children.Add(summary);

        Content = WithDetailsOverlay(mainGrid);
    }

    /// <inheritdoc />
    protected override Control CreateTestLauncher(Button startButton, TextBlock lastExecutionLabel)
    {
        lastExecutionLabel.HorizontalAlignment = HorizontalAlignment.Right;
        lastExecutionLabel.TextAlignment = TextAlignment.Right;
        lastExecutionLabel.MinWidth = 110;

        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
            },
            ColumnSpacing = 12,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(startButton, 0);
        Grid.SetColumn(lastExecutionLabel, 1);
        row.Children.Add(startButton);
        row.Children.Add(lastExecutionLabel);
        return row;
    }
}
