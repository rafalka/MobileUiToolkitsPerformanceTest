#nullable enable

using DrawnUi.Draw;
using DrawnUi.Views;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

using static Extensions;

/// <summary>
/// Test page for creating location grid layouts using DrawnUI (SkiaSharp-based rendering).
/// Implements the same UI structure as <see cref="LocationGridTest"/> but rendered using DrawnUI
/// controls on a GPU-accelerated <see cref="Canvas"/>.
/// </summary>
/// <remarks>
/// DrawnUi measures, arranges and draws inside the canvas render callback, after the content is
/// attached, so the page waits for the first drawn frame (<see cref="WaitForTestUiRenderedAsync"/>)
/// to include that work in the measured time.
/// </remarks>
public class LocationGridTestDrawn : LocationGridTestBasePage
{
    private static readonly TimeSpan FirstFrameTimeout = TimeSpan.FromSeconds(10);

    private TaskCompletionSource? _firstFrameDrawn;

    protected override string PageTitle => "Location Grid (DrawnUi)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate Single Grid", "Generates a single grid that covers all rows and columns",
            GenerateSingleScheduleGrid, PrepareTestEnvironment),
        new("Generate Grid layout", "Generate a Stack-like Layout with one grid-like layout per data item",
            GenerateScheduleGridLayout, PrepareTestEnvironment),
        new("Generate AbsoluteLayout", "Generate Absolute-like layout",
            GenerateScheduleAbsoluteLayout, PrepareTestEnvironment)
    };

    private Task GenerateSingleScheduleGrid()
    {
        CreateAndAddViewToPage(GenerateSingleGrid);
        return Task.CompletedTask;
    }

    private Task GenerateScheduleGridLayout()
    {
        CreateAndAddViewToPage(GenerateGridLayout);
        return Task.CompletedTask;
    }

    private Task GenerateScheduleAbsoluteLayout()
    {
        CreateAndAddViewToPage(GenerateAbsoluteLayout);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override async Task WaitForTestUiRenderedAsync()
    {
        var firstFrameDrawn = Interlocked.Exchange(ref _firstFrameDrawn, null);
        if (firstFrameDrawn is null)
            return;

        if (await Task.WhenAny(firstFrameDrawn.Task, Task.Delay(FirstFrameTimeout)) != firstFrameDrawn.Task)
            LogLine($"{LinePrefix}First DrawnUi frame was not drawn within {FirstFrameTimeout.TotalSeconds:0}s");
    }

    private View GenerateSingleGrid()
    {
        var grid = CreateSkiaGrid();
        var row = 0;
        foreach (var schedule in Schedule!)
        {
            row = GenerateEmployeeRows(grid, schedule, row);
        }

        return CreateScrollCanvas(grid);
    }

    private View GenerateGridLayout()
    {
        // Column stacks skip drawing off-screen children, so only visible store grids are drawn.
        var mainLayout = new SkiaLayout
        {
            Type = LayoutType.Column,
            Spacing = 0,
            HorizontalOptions = LayoutOptions.Fill,
        };

        foreach (var schedule in Schedule!)
        {
            var grid = CreateSkiaGrid();
            // Adjacent grids share one border line, as rows do in a single grid.
            if (mainLayout.Children.Count > 0)
                grid.Padding = new Thickness(1, 0, 1, 1);
            GenerateEmployeeRows(grid, schedule, 0);
            mainLayout.Add(grid);
        }

        return CreateScrollCanvas(mainLayout);
    }

    private View GenerateAbsoluteLayout()
    {
        var totalWidth = Width > 0 ? Width : 400d;
        var mainLayout = new SkiaLayout
        {
            Type = LayoutType.Absolute,
            WidthRequest = totalWidth,
            BackgroundColor = Colors.LightGray // Match Grid background
        };

        // 1px outer border, like the grid padding.
        var positionY = 1;
        foreach (var schedule in Schedule!)
        {
            var height = AddEmployeeAbsoluteLayoutRow(mainLayout, positionY, schedule, RowHeight, totalWidth);
            if (height > 0)
                positionY += height + 1;
        }

        mainLayout.HeightRequest = positionY;

        return CreateScrollCanvas(mainLayout);
    }

    /// <summary>
    /// Wraps <paramref name="content"/> in a <see cref="SkiaScroll"/> hosted by an accelerated canvas and
    /// arms <see cref="_firstFrameDrawn"/> to complete when that canvas finishes its first GPU frame.
    /// </summary>
    private Canvas CreateScrollCanvas(SkiaControl content)
    {
        var canvas = new Canvas
        {
            BackgroundColor = Colors.LightGray,
            Gestures = GesturesMode.Enabled,
            RenderingMode = RenderingModeType.Accelerated,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            Content = new SkiaScroll
            {
                IgnoreWrongDirection = true,
                Content = content,
            },
        };

        var firstFrameDrawn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstFrameStarted = false;

        // Both events fire on the render thread: WillFirstTimeDraw before the first frame with a GPU
        // surface, WasDrawn after every frame (WasRendered is only set after WasDrawn returns).
        void OnWillFirstTimeDraw(object? sender, SkiaDrawingContext? e) => firstFrameStarted = true;

        void OnWasDrawn(object? sender, SkiaDrawingContext? e)
        {
            if (!firstFrameStarted)
                return;

            canvas.WillFirstTimeDraw -= OnWillFirstTimeDraw;
            canvas.WasDrawn -= OnWasDrawn;
            firstFrameDrawn.TrySetResult();
        }

        canvas.WillFirstTimeDraw += OnWillFirstTimeDraw;
        canvas.WasDrawn += OnWasDrawn;
        _firstFrameDrawn = firstFrameDrawn;

        return canvas;
    }

    /// <summary>
    /// DrawnUi equivalent of <see cref="LocationGridTestBasePage.CreateGrid"/>: same padding, spacing and
    /// 2*,2*,1*,1* columns. Rows are not declared; every row is created from the fixed-height
    /// <see cref="SkiaLayout.DefaultRowDefinition"/> instead of one <c>RowDefinitions.Add</c> per row.
    /// </summary>
    private static SkiaLayout CreateSkiaGrid() => new()
    {
        Type = LayoutType.Grid,
        Padding = 1,
        RowSpacing = 1,
        ColumnSpacing = 1,
        BackgroundColor = Colors.LightGray,
        HorizontalOptions = LayoutOptions.Fill,
        DefaultRowDefinition = new RowDefinition(new GridLength(RowHeight, GridUnitType.Absolute)),
        ColumnDefinitions = new ColumnDefinitionCollection(
            new ColumnDefinition(new GridLength(2, GridUnitType.Star)),
            new ColumnDefinition(new GridLength(2, GridUnitType.Star)),
            new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
            new ColumnDefinition(new GridLength(1, GridUnitType.Star))),
    };

    private static SkiaLabel CreateLabel(string text) => new()
        {
            Text = text,
            FontFamily = MauiSkiaExtensions.RegularFontAlias,
            FontSize = 13,
            TextColor = Colors.Black,
            BackgroundColor = Colors.White,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            HorizontalTextAlignment = DrawTextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            // Single-line fast path: skips word splitting.
            LineBreakMode = LineBreakMode.NoWrap,
            MaxLines = 1,
        };

    private static SkiaLabel CreateStoreNameLabel(string text) => new()
        {
            Text = text,
            FontFamily = MauiSkiaExtensions.RegularFontAlias,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Black,
            VerticalOptions = LayoutOptions.Fill,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = DrawTextAlignment.Center,
            BackgroundColor = Colors.White,
            Padding = new Thickness(24, 0, 0, 0)
        };

    private static SkiaLayout CreateNameContainer(ScheduleEmployeeVm employee, int rowHeight)
    {
        var nameContainer = new SkiaLayout
        {
            Type = LayoutType.Row,
            HeightRequest = rowHeight,
            Spacing = 12,
            // No right padding: DrawnUi clips the name at the content edge, MAUI at the cell edge.
            Padding = new Thickness(12, 0, 0, 0),
            VerticalOptions = LayoutOptions.Fill,
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.White,
            // Long names are clipped at the cell edge (no ellipsis), like the MAUI Controls grid.
            IsClippedToBounds = true,
        };

        nameContainer.Add(MauiSkiaExtensions.CreateAvatarImage());
        nameContainer.Add(new SkiaLabel
        {
            Text = employee.Name,
            FontFamily = MauiSkiaExtensions.RegularFontAlias,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Black,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.NoWrap,
            MaxLines = 1,
        });
        return nameContainer;
    }

    /// <summary>
    /// Adds one store block starting at <paramref name="row"/> and returns the next free row index.
    /// </summary>
    public static int GenerateEmployeeRows(SkiaLayout grid, LocationsScheduleVm schedule, int row)
    {
        var employeeCount = schedule.EmployeeSchedules.Count;

        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];

            grid.Add(CreateNameContainer(employee, RowHeight), 1, row + i);
            grid.Add(CreateLabel(employee.StartTime), 2, row + i);
            grid.Add(CreateLabel(employee.EndTime), 3, row + i);
        }

        var rowSpan = Math.Max(1, employeeCount);
        grid.AddWithSpan(CreateStoreNameLabel(schedule.Store), row, 0, rowSpan);
        return row + rowSpan;
    }

    /// <summary>
    /// DrawnUi absolute layouts ignore MAUI <c>AbsoluteLayout.LayoutBounds</c>: a child is placed by its
    /// left/top <see cref="SkiaControl.Margin"/> and sized by its width/height requests, and the layout's
    /// content size (scroll extent) includes those margins.
    /// </summary>
    private static void PlaceAbsolute(SkiaControl control, double x, double y, double width, double height)
    {
        control.HorizontalOptions = LayoutOptions.Start;
        control.VerticalOptions = LayoutOptions.Start;
        control.Margin = new Thickness(x, y, 0, 0);
        control.WidthRequest = width;
        control.HeightRequest = height;
    }

    public static int AddEmployeeAbsoluteLayoutRow(SkiaLayout absoluteLayout,
        int positionY,
        LocationsScheduleVm schedule, int rowHeight,
        double totalWidth)
    {
        var employeeCount = schedule.EmployeeSchedules.Count;
        if (employeeCount == 0)
            return 0;

        var totalHeight = employeeCount * rowHeight + (employeeCount - 1); // Add spacing between rows

        // Column proportions: 2:2:1:1 (total = 6)
        // Account for 1px spacing between columns (3 spacers)
        var availableWidth = totalWidth - 2 - 3; // Subtract 1px border on each side and column spacers
        var col0Width = availableWidth * 2.0 / 6.0; // Store name
        var col1Width = availableWidth * 2.0 / 6.0; // Name container
        var col2Width = availableWidth * 1.0 / 6.0; // Start time
        var col3Width = availableWidth * 1.0 / 6.0; // End time

        // Store name label spanning all rows
        var storeNameLabel = CreateStoreNameLabel(schedule.Store);
        PlaceAbsolute(storeNameLabel, 1, positionY, col0Width, totalHeight);
        absoluteLayout.Add(storeNameLabel);

        // Create employee rows
        var col1StartX = 1 + col0Width + 1; // Start after border, store name column and 1px spacer
        var col2StartX = col1StartX + col1Width + 1; // Add 1px column spacer
        var col3StartX = col2StartX + col2Width + 1; // Add 1px column spacer
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            var rowY = positionY + i * (rowHeight + 1); // Account for 1px row spacing

            var nameContainer = CreateNameContainer(employee, rowHeight);
            PlaceAbsolute(nameContainer, col1StartX, rowY, col1Width, rowHeight);
            absoluteLayout.Add(nameContainer);

            var startTimeLabel = CreateLabel(employee.StartTime);
            PlaceAbsolute(startTimeLabel, col2StartX, rowY, col2Width, rowHeight);
            absoluteLayout.Add(startTimeLabel);

            var endTimeLabel = CreateLabel(employee.EndTime);
            PlaceAbsolute(endTimeLabel, col3StartX, rowY, col3Width, rowHeight);
            absoluteLayout.Add(endTimeLabel);
        }

        return totalHeight;
    }
}
