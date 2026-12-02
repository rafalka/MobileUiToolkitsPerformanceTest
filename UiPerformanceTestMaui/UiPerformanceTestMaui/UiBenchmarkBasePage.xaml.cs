namespace UiPerformanceTestMaui;

/// <summary>
/// Host page for UI performance scenarios: horizontal test buttons, a fixed-size test area for
/// generated views, and a one-line summary with a Details button.
/// </summary>
[ContentProperty(nameof(PageContent))]
public abstract partial class UiBenchmarkBasePage : PerformanceTestPage
{
    /// <summary>
    /// Bindable property for <see cref="PageContent"/>, shown in the center content area.
    /// </summary>
    public static readonly BindableProperty PageContentProperty = BindableProperty.Create(
        nameof(PageContent),
        typeof(View),
        typeof(UiBenchmarkBasePage),
        null,
        propertyChanged: OnPageContentChanged);

    /// <summary>
    /// View placed in <c>ContentContainer</c> for UI layout tests.
    /// </summary>
    public View? PageContent
    {
        get => GetValue(PageContentProperty) as View;
        set => SetValue(PageContentProperty, value);
    }

    /// <inheritdoc />
    protected override Layout TestButtonsHost => TestButtonsLayout;

    /// <inheritdoc />
    protected override Label OutputLabel => Output;

    /// <inheritdoc />
    protected override Button DetailsButtonView => DetailsButton;

    /// <summary>
    /// Stacks the start button above the last-execution-time label (horizontal button strip).
    /// </summary>
    protected override View CreateTestLauncher(Button startButton, Label lastExecutionLabel)
    {
        lastExecutionLabel.HorizontalTextAlignment = TextAlignment.Center;
        lastExecutionLabel.HorizontalOptions = LayoutOptions.Center;
        return new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                startButton,
                lastExecutionLabel,
            },
        };
    }

    private static void OnPageContentChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var page = (UiBenchmarkBasePage)bindable;
        page.ContentContainer.Content = newValue as View;
    }

    /// <inheritdoc />
    protected override void ClearPreviousTestUi() => PageContent = null;

    /// <summary>
    /// Initializes the UI-test layout and generates test buttons.
    /// </summary>
    protected UiBenchmarkBasePage()
    {
        InitializeComponent();
        GenerateTestButtons();
        ContentContainer.SizeChanged += OnTestAreaSizeChanged;
    }

    private Size _loggedTestAreaSize;

    // MAUI lays the page out more than once while it is pushed (the first pass can come before the
    // navigation bar is in place), so log every distinct size; the last one is the size tests run in.
    private void OnTestAreaSizeChanged(object? sender, EventArgs e)
    {
        var size = new Size(ContentContainer.Width, ContentContainer.Height);
        if (size.Width <= 0 || size.Height <= 0 || size == _loggedTestAreaSize)
            return;
        _loggedTestAreaSize = size;
        LogTestAreaSize(size.Width, size.Height);
    }

    /// <summary>
    /// Assigns <paramref name="view"/> to <see cref="PageContent"/> and logs the duration.
    /// </summary>
    /// <param name="view">Generated UI to display.</param>
    protected void AddViewToPage(View view)
    {
        Extensions.LogExecutionTime(() => PageContent = view, "Adding generated view to page");
    }

    /// <summary>
    /// Runs <paramref name="generateSingleGrid"/>, times it, then adds the result to the page.
    /// </summary>
    /// <param name="generateSingleGrid">Factory that builds the view under test.</param>
    protected void CreateAndAddViewToPage(Func<View> generateSingleGrid)
    {
        var grid = generateSingleGrid.LogExecutionTime();
        AddViewToPage(grid);
    }
}
