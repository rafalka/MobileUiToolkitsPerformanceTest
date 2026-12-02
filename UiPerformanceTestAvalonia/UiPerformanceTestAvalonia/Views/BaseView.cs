#nullable enable

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace UiPerformanceTestAvalonia.Views;

/// <summary>
/// Host for UI performance scenarios: horizontal test buttons with last-run time below,
/// a test area for generated views filling the rest of the page, and a one-line summary with a
/// Details button.
/// </summary>
public abstract class BaseView : PerformanceTestView
{
    private Control? _pageContent;

    /// <summary>Horizontal stack that receives UI-test launchers.</summary>
    protected StackPanel TestButtonsLayout { get; private set; } = null!;

    /// <summary>Scroll host for generated UI content.</summary>
    protected ScrollViewer ContentContainer { get; private set; } = null!;

    /// <inheritdoc />
    protected override Panel TestButtonsHost => TestButtonsLayout;

    /// <inheritdoc />
    protected override void ClearPreviousTestUi() => PageContent = null;

    /// <summary>View shown in <see cref="ContentContainer"/>.</summary>
    protected Control? PageContent
    {
        get => _pageContent;
        set
        {
            _pageContent = value;
            ContentContainer.Content = value;
        }
    }

    /// <summary>Builds the UI-test layout and generates launchers.</summary>
    protected BaseView()
    {
        BuildUI();
        GenerateTestButtons();
    }

    /// <summary>Height of the test buttons row, the same in every app of the suite.</summary>
    private const double ButtonsRowHeight = 88;

    private void BuildUI()
    {
        // Same layout in every app: 88dp test buttons, the test area filling the rest of the page,
        // and a 48dp one-line summary at the bottom.
        var mainGrid = new Grid
        {
            RowDefinitions = new RowDefinitions
            {
                new RowDefinition { Height = new GridLength(ButtonsRowHeight) },
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = new GridLength(SummaryRowHeight) },
            },
        };

        var buttonsScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        };

        TestButtonsLayout = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(8),
        };
        buttonsScroll.Content = TestButtonsLayout;
        Grid.SetRow(buttonsScroll, 0);
        mainGrid.Children.Add(buttonsScroll);

        ContentContainer = new ScrollViewer
        {
            Content = null,
            ClipToBounds = true,
        };
        Grid.SetRow(ContentContainer, 1);
        mainGrid.Children.Add(ContentContainer);
        ContentContainer.SizeChanged += OnTestAreaSizeChanged;

        var summary = CreateSummaryBar();
        Grid.SetRow(summary, 2);
        mainGrid.Children.Add(summary);

        Content = WithDetailsOverlay(mainGrid);
    }

    private void OnTestAreaSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width <= 0 || e.NewSize.Height <= 0)
            return;
        ContentContainer.SizeChanged -= OnTestAreaSizeChanged;
        LogTestAreaSize(e.NewSize.Width, e.NewSize.Height);
    }

    /// <inheritdoc />
    protected override Control CreateTestLauncher(Button startButton, TextBlock lastExecutionLabel)
    {
        lastExecutionLabel.HorizontalAlignment = HorizontalAlignment.Center;
        lastExecutionLabel.TextAlignment = TextAlignment.Center;
        return new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { startButton, lastExecutionLabel },
        };
    }

    /// <summary>
    /// Assigns <paramref name="view"/> to <see cref="PageContent"/> and logs the duration.
    /// </summary>
    protected void AddViewToPage(Control view)
    {
        Extensions.LogExecutionTime(() => PageContent = view, "Adding generated view to page");
    }

    /// <summary>
    /// Runs <paramref name="generateView"/>, times it, then adds the result to the page.
    /// </summary>
    protected void CreateAndAddViewToPage(Func<Control> generateView)
    {
        var view = generateView.LogExecutionTime();
        AddViewToPage(view);
    }
}
