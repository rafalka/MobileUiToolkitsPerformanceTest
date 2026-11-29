#nullable enable

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace UiPerformanceTestAvalonia.Views;

/// <summary>
/// Host for UI performance scenarios: horizontal test buttons with last-run time below,
/// a content area for generated views, and a short output strip.
/// </summary>
public abstract class BaseView : PerformanceTestView
{
    private Control? _pageContent;

    /// <summary>Horizontal stack that receives UI-test launchers.</summary>
    protected StackPanel TestButtonsLayout { get; private set; } = null!;

    /// <summary>Scroll host for generated UI content.</summary>
    protected ScrollViewer ContentContainer { get; private set; } = null!;

    /// <summary>On-page status text.</summary>
    protected TextBlock Output { get; private set; } = null!;

    /// <inheritdoc />
    protected override Panel TestButtonsHost => TestButtonsLayout;

    /// <inheritdoc />
    protected override TextBlock OutputLabel => Output;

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

    private void BuildUI()
    {
        var mainGrid = new Grid
        {
            RowDefinitions = new RowDefinitions
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star },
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

        Output = new TextBlock
        {
            Text = "Ready",
            Margin = new Thickness(8, 4),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
        };
        Grid.SetRow(Output, 1);
        mainGrid.Children.Add(Output);

        ContentContainer = new ScrollViewer
        {
            Content = null,
            // Full width, as the MAUI test page shows its content edge to edge.
            Margin = new Thickness(0, 8),
        };
        Grid.SetRow(ContentContainer, 2);
        mainGrid.Children.Add(ContentContainer);

        Content = mainGrid;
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
