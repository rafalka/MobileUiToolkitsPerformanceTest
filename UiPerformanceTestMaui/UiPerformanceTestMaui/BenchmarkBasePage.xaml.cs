namespace UiPerformanceTestMaui;

/// <summary>
/// Host page for non-UI (language / framework) benchmarks: vertical test buttons and a
/// one-line summary with a Details button, without a content area for rendered views.
/// </summary>
public abstract partial class BenchmarkBasePage : PerformanceTestPage
{
    /// <inheritdoc />
    protected override Layout TestButtonsHost => TestButtonsLayout;

    /// <inheritdoc />
    protected override Label OutputLabel => Output;

    /// <inheritdoc />
    protected override Button DetailsButtonView => DetailsButton;

    /// <inheritdoc />
    protected override bool ReportUiRenderingSplit => false;

    /// <summary>
    /// Places the last-execution-time label to the right of the start button.
    /// </summary>
    protected override View CreateTestLauncher(Button startButton, Label lastExecutionLabel)
    {
        lastExecutionLabel.HorizontalTextAlignment = TextAlignment.End;
        lastExecutionLabel.VerticalOptions = LayoutOptions.Center;
        lastExecutionLabel.HorizontalOptions = LayoutOptions.End;
        lastExecutionLabel.MinimumWidthRequest = 110;

        var row = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            ],
            ColumnSpacing = 12,
            VerticalOptions = LayoutOptions.Center,
        };
        row.Add(startButton, 0);
        row.Add(lastExecutionLabel, 1);
        return row;
    }

    /// <summary>
    /// Initializes the vertical benchmark layout and generates test buttons.
    /// </summary>
    protected BenchmarkBasePage()
    {
        InitializeComponent();
        GenerateTestButtons();
    }
}
