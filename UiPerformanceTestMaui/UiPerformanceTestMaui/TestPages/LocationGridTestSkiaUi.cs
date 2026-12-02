#nullable enable

using MauiSkiaUi;
using MauiSkiaUi.Core;
using SkiaSharp;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

/// <summary>
/// Location grid performance tests using <c>SkiaUi.Maui</c>
/// (<see cref="SkUiGrid"/> / <see cref="SkUiLabel"/>, Core <see cref="SkUiCoreGrid"/>,
/// and <see cref="SkUiCoreTable"/> hosted by <see cref="SkUiCoreHost"/>).
/// Compares a single full-schedule grid on the MAUI-compatible SkUi layer vs Core grid/table.
/// </summary>
public sealed class LocationGridTestSkiaUi : LocationGridTestBasePage
{
    private static readonly SKColor WhiteFill = SKColors.White;
    private static readonly TimeSpan FirstFrameTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Standalone SkiaUi root added by the running test, until its first frame is composited.</summary>
    private SkUiView? _pendingRoot;

    protected override string PageTitle => "Location Grid (SkiaUi.Maui)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate Single Grid", "Generates a single SkUiGrid that covers all rows and columns",
            GenerateSingleScheduleGrid, PrepareTestEnvironment),
        new("Generate Single Grid (Core)", "Generates a single SkUiCoreGrid hosted in SkUiCoreHost",
            GenerateSingleScheduleGridCore, PrepareTestEnvironment),
        new("Generate Single Grid (Core, Shaped)",
            "Generates a single SkUiCoreGrid hosted in SkUiCoreHost; labels use SkUiTextRendering.Shaped",
            GenerateSingleScheduleGridCoreShaped, PrepareTestEnvironment),
        new("Generate Single Grid (Core, Simple)",
            "Generates a single SkUiCoreGrid hosted in SkUiCoreHost; labels use SkUiTextRendering.Simple",
            GenerateSingleScheduleGridCoreSimple, PrepareTestEnvironment),
        new("Generate Single Table (Core)",
            "Generates a SkUiCoreTable with column fills and row separator lines; cells have no fill backgrounds",
            GenerateSingleScheduleTableCore, PrepareTestEnvironment),
    };

    private Task GenerateSingleScheduleGrid()
    {
        CreateAndAddViewToPage(() => TrackRoot(GenerateSingleGrid()));
        return Task.CompletedTask;
    }

    private Task GenerateSingleScheduleGridCore()
    {
        CreateAndAddViewToPage(() => TrackRoot(GenerateSingleGridCore(SkUiTextRendering.Default)));
        return Task.CompletedTask;
    }

    private Task GenerateSingleScheduleGridCoreShaped()
    {
        CreateAndAddViewToPage(() => TrackRoot(GenerateSingleGridCore(SkUiTextRendering.Shaped)));
        return Task.CompletedTask;
    }

    private Task GenerateSingleScheduleGridCoreSimple()
    {
        CreateAndAddViewToPage(() => TrackRoot(GenerateSingleGridCore(SkUiTextRendering.Simple)));
        return Task.CompletedTask;
    }

    private Task GenerateSingleScheduleTableCore()
    {
        CreateAndAddViewToPage(() => TrackRoot(GenerateSingleTableCore()));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>
    /// SkiaUi lays out and records the drawn tree in a UI-thread frame pass that is queued once MAUI has sized the
    /// surface, i.e. after the page's stop-the-clock dispatch, and composites it on the GL thread. Waiting for the
    /// first composited frame includes that work, as <see cref="LocationGridTestDrawn"/> does for DrawnUi.
    /// </remarks>
    protected override async Task WaitForTestUiRenderedAsync()
    {
        var root = Interlocked.Exchange(ref _pendingRoot, null);
        if (root is null)
            return;

        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (root.GetRenderStatistics().Frames == 0)
        {
            if (waited.Elapsed > FirstFrameTimeout)
            {
                Extensions.LogLine($"{Extensions.LinePrefix}First SkiaUi frame was not drawn within {FirstFrameTimeout.TotalSeconds:0}s");
                return;
            }

            await Task.Delay(1);
        }
    }

    private View TrackRoot(View view)
    {
        _pendingRoot = view as SkUiView;
        return view;
    }

    private View GenerateSingleGrid()
    {
        var grid = CreateSkUiGrid();
        foreach (var schedule in Schedule!)
            GenerateEmployeeRows(grid, schedule, RowHeight);

        return new SkUiScrollView
        {
            Content = grid,
            BackgroundColor = Colors.LightGray,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
        };
    }

    private View GenerateSingleGridCore(SkUiTextRendering textRendering)
    {
        var grid = CreateSkUiCoreGrid();
        grid.StartUpdating();
        try
        {
            foreach (var schedule in Schedule!)
                GenerateEmployeeRowsCore(grid, schedule, RowHeight, textRendering);
        }
        finally
        {
            grid.EndUpdating();
        }

        return WrapCoreInScrollView(grid, scrollBackground: Colors.LightGray);
    }

    private View GenerateSingleTableCore()
    {
        var table = CreateSkUiCoreTable();
        table.StartUpdating();
        try
        {
            foreach (var schedule in Schedule!)
                GenerateEmployeeRowsTable(table, schedule, RowHeight);
        }
        finally
        {
            table.EndUpdating();
        }

        return WrapCoreInScrollView(table, scrollBackground: Colors.LightGray);
    }

    private static View WrapCoreInScrollView(SkUiCoreNode content, Color scrollBackground)
    {
        var host = new SkUiCoreHost
        {
            BackgroundColor = scrollBackground,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
        };
        host.SetContent(content);

        return new SkUiScrollView
        {
            Content = host,
            BackgroundColor = scrollBackground,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
        };
    }

    private static SkUiGrid CreateSkUiGrid() =>
        new()
        {
            Padding = 1,
            RowSpacing = 1,
            ColumnSpacing = 1,
            BackgroundColor = Colors.LightGray,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
            }
        };

    private static SkUiCoreGrid CreateSkUiCoreGrid()
    {
        var grid = new SkUiCoreGrid()
            .SetPadding(new Thickness(1))
            .SetRowSpacing(1)
            .SetColumnSpacing(1)
            .SetColumnDefinitions([
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(2, SkUiCoreGridUnitType.Star)),
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(2, SkUiCoreGridUnitType.Star)),
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(1, SkUiCoreGridUnitType.Star)),
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(1, SkUiCoreGridUnitType.Star)),
            ]);
        ApplySolidBackground(grid, SKColors.LightGray);
        return grid;
    }

    /// <summary>
    /// Builds a Core table that looks like <see cref="CreateSkUiCoreGrid"/> without per-cell fills:
    /// four white column fills leave the 1px padding and column gaps showing the light gray host,
    /// and light gray row separators draw the lines between employee rows (skipped across store spans).
    /// </summary>
    private static SkUiCoreTable CreateSkUiCoreTable()
    {
        var table = new SkUiCoreTable()
            .SetPadding(new Thickness(1))
            .SetRowSpacing(1)
            .SetColumnSpacing(1)
            .SetColumnDefinitions([
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(2, SkUiCoreGridUnitType.Star)),
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(2, SkUiCoreGridUnitType.Star)),
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(1, SkUiCoreGridUnitType.Star)),
                new SkUiCoreColumnDefinition(new SkUiCoreGridLength(1, SkUiCoreGridUnitType.Star)),
            ])
            .SetRowSeparatorColor(Colors.LightGray)
            .SetColumnSeparatorColor(null!)
            .SetRowSeparatorThickness(1);
        for (var column = 0; column < 4; column++)
            table.SetColumnBackground(column, Colors.White);
        return table;
    }

    private static void GenerateEmployeeRows(SkUiGrid grid, LocationsScheduleVm schedule, int rowHeight)
    {
        var rowLength = new GridLength(rowHeight, GridUnitType.Absolute);
        var row = grid.RowDefinitions.Count;
        var employeeCount = schedule.EmployeeSchedules.Count;

        var storeNameLabel = new SkUiLabel
        {
            Text = schedule.Store,
            FontFamily = MauiSkiaExtensions.RegularFontAlias,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Black,
            VerticalOptions = LayoutOptions.Fill,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            BackgroundColor = Colors.White,
            Padding = new Thickness(24, 0, 0, 0)
        };

        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];

            grid.RowDefinitions.Add(new RowDefinition { Height = rowLength });

            var nameContainer = new SkUiHorizontalStackLayout
            {
                HeightRequest = rowHeight,
                Spacing = 12,
                Padding = new Thickness(12, 0, 4, 0),
                VerticalOptions = LayoutOptions.Fill,
                BackgroundColor = Colors.White
            };

            nameContainer.Children.Add(CreateAvatarImage());

            var nameLabel = new SkUiLabel
            {
                Text = employee.Name,
                FontFamily = MauiSkiaExtensions.RegularFontAlias,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            };
            nameContainer.Children.Add(nameLabel);

            Grid.SetColumn(nameContainer, 1);
            Grid.SetRow(nameContainer, row + i);
            grid.Children.Add(nameContainer);

            var startTimeLabel = CreateLabel(employee.StartTime);
            startTimeLabel.HeightRequest = rowHeight;
            Grid.SetColumn(startTimeLabel, 2);
            Grid.SetRow(startTimeLabel, row + i);
            grid.Children.Add(startTimeLabel);

            var endTimeLabel = CreateLabel(employee.EndTime);
            endTimeLabel.HeightRequest = rowHeight;
            Grid.SetColumn(endTimeLabel, 3);
            Grid.SetRow(endTimeLabel, row + i);
            grid.Children.Add(endTimeLabel);
        }

        Grid.SetColumn(storeNameLabel, 0);
        Grid.SetRow(storeNameLabel, row);
        Grid.SetRowSpan(storeNameLabel, Math.Max(1, employeeCount));
        grid.Children.Add(storeNameLabel);
    }

    private static void GenerateEmployeeRowsCore(SkUiCoreGrid grid, LocationsScheduleVm schedule, int rowHeight,
        SkUiTextRendering textRendering)
    {
        var rowLength = new SkUiCoreGridLength(rowHeight, SkUiCoreGridUnitType.Absolute);
        var row = grid.RowDefinitions.Count;
        var employeeCount = schedule.EmployeeSchedules.Count;

        var storeNameLabel = CreateCoreLabel(schedule.Store, fontSize: 14, textRendering, bold: true);
        storeNameLabel.SetPadding(new Thickness(24, 0, 0, 0));
        storeNameLabel.SetHorizontalTextAlignment(TextAlignment.Center);
        storeNameLabel.SetVerticalTextAlignment(TextAlignment.Center);
        storeNameLabel.SetHorizontalAlignment(LayoutAlignment.Fill);
        storeNameLabel.SetVerticalAlignment(LayoutAlignment.Fill);
        ApplySolidBackground(storeNameLabel, WhiteFill);

        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            grid.AddRowDefinition(new SkUiCoreRowDefinition(rowLength));

            var nameContainer = new SkUiCoreHorizontalStackLayout();
            nameContainer.SetHeight(rowHeight);
            nameContainer.SetSpacing(12);
            nameContainer.SetPadding(new Thickness(12, 0, 4, 0));
            nameContainer.SetVerticalAlignment(LayoutAlignment.Fill);
            ApplySolidBackground(nameContainer, WhiteFill);
            nameContainer.Add(CreateCoreAvatarImage());
            var nameLabel = CreateCoreLabel(employee.Name, fontSize: 13, textRendering, bold: true);
            nameLabel.SetVerticalAlignment(LayoutAlignment.Center);
            nameContainer.Add(nameLabel);

            grid.Add(nameContainer, row + i, 1);

            var startTimeLabel = CreateCoreTimeLabel(employee.StartTime, rowHeight, textRendering);
            grid.Add(startTimeLabel, row + i, 2);

            var endTimeLabel = CreateCoreTimeLabel(employee.EndTime, rowHeight, textRendering);
            grid.Add(endTimeLabel, row + i, 3);
        }

        grid.Add(storeNameLabel, row, 0, rowSpan: Math.Max(1, employeeCount));
    }

    /// <summary>
    /// Populates one store block in a <see cref="SkUiCoreTable"/> using separator chrome instead of
    /// per-cell white fills. Content is sized to itself and centered in each cell.
    /// </summary>
    private static void GenerateEmployeeRowsTable(SkUiCoreTable table, LocationsScheduleVm schedule, int rowHeight)
    {
        var rowLength = new SkUiCoreGridLength(rowHeight, SkUiCoreGridUnitType.Absolute);
        var row = table.RowDefinitions.Count;
        var employeeCount = schedule.EmployeeSchedules.Count;

        var storeNameLabel = CreateCoreLabel(schedule.Store, fontSize: 14, bold: true);
        storeNameLabel.SetPadding(new Thickness(24, 0, 0, 0));
        storeNameLabel.SetHorizontalTextAlignment(TextAlignment.Center);
        storeNameLabel.SetVerticalTextAlignment(TextAlignment.Center);
        storeNameLabel.SetHorizontalAlignment(LayoutAlignment.Center);
        storeNameLabel.SetVerticalAlignment(LayoutAlignment.Center);

        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            table.AddRowDefinition(new SkUiCoreRowDefinition(rowLength));

            var nameContainer = new SkUiCoreHorizontalStackLayout();
            nameContainer.SetSpacing(12);
            nameContainer.SetPadding(new Thickness(12, 0, 4, 0));
            // Fills the cell and clips, so long names stop at its edge instead of running into the time column
            // (the grid variants get that from the time cells' white fill, which the table does not have).
            nameContainer.SetHorizontalAlignment(LayoutAlignment.Fill);
            nameContainer.SetClipToBounds(true);
            nameContainer.SetVerticalAlignment(LayoutAlignment.Center);
            nameContainer.Add(CreateCoreAvatarImage());
            var nameLabel = CreateCoreLabel(employee.Name, fontSize: 13, bold: true);
            nameLabel.SetVerticalAlignment(LayoutAlignment.Center);
            nameContainer.Add(nameLabel);

            table.Add(nameContainer, row + i, 1);

            table.Add(CreateCoreAlignedLabel(employee.StartTime), row + i, 2);
            table.Add(CreateCoreAlignedLabel(employee.EndTime), row + i, 3);
        }

        table.Add(storeNameLabel, row, 0, rowSpan: Math.Max(1, employeeCount));
    }

    private static SkUiLabel CreateLabel(string text) => new()
    {
        Text = text,
        FontFamily = MauiSkiaExtensions.RegularFontAlias,
        FontSize = 13,
        TextColor = Colors.Black,
        VerticalOptions = LayoutOptions.Fill,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalTextAlignment = TextAlignment.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        BackgroundColor = Colors.White
    };

    private static SkUiCoreLabel CreateCoreTimeLabel(string text, int rowHeight, SkUiTextRendering textRendering)
    {
        var label = CreateCoreLabel(text, fontSize: 13, textRendering);
        label.SetHeight(rowHeight);
        label.SetHorizontalTextAlignment(TextAlignment.Center);
        label.SetVerticalTextAlignment(TextAlignment.Center);
        label.SetHorizontalAlignment(LayoutAlignment.Fill);
        label.SetVerticalAlignment(LayoutAlignment.Fill);
        ApplySolidBackground(label, WhiteFill);
        return label;
    }

    /// <summary>
    /// Core label sized to its text and centered in the table cell (no fill background).
    /// </summary>
    private static SkUiCoreLabel CreateCoreAlignedLabel(string text)
    {
        var label = CreateCoreLabel(text, fontSize: 13);
        label.SetHorizontalTextAlignment(TextAlignment.Center);
        label.SetVerticalTextAlignment(TextAlignment.Center);
        label.SetHorizontalAlignment(LayoutAlignment.Center);
        label.SetVerticalAlignment(LayoutAlignment.Center);
        return label;
    }

    private static SkUiCoreLabel CreateCoreLabel(string text, double fontSize,
        SkUiTextRendering textRendering = SkUiTextRendering.Default, bool bold = false) =>
        new SkUiCoreLabel()
            .SetText(text)
            .SetFontFamily(MauiSkiaExtensions.RegularFontAlias)
            .SetFontAttributes(bold ? FontAttributes.Bold : FontAttributes.None)
            .SetFontSize(fontSize)
            .SetTextColor(Colors.Black)
            .SetTextRendering(textRendering);

    /// <summary>
    /// Shared file source for the avatar. SkiaUi caches decoded images by source key and applies a cache hit in the
    /// same frame; a stream source has no key, so each of the ~450 avatars would decode the PNG again in the background
    /// (Core avatars share one bitmap).
    /// </summary>
    private static readonly ImageSource AvatarSource = ImageSource.FromFile(MauiSkiaExtensions.NoPhotoFileName);

    private static SkUiImage CreateAvatarImage() =>
        new()
        {
            WidthRequest = 24,
            HeightRequest = 24,
            VerticalOptions = LayoutOptions.Center,
            Source = AvatarSource,
        };

    private static SkUiCoreImage CreateCoreAvatarImage()
    {
        var image = new SkUiCoreImage();
        image.SetWidth(24);
        image.SetHeight(24);
        image.SetVerticalAlignment(LayoutAlignment.Center);

        // One shared SKImage for every avatar: SKImage.FromBitmap on the (mutable) cached bitmap copied the pixels for each
        // avatar, and each copy needed its own GPU texture. Not owned, so a disposed node leaves the shared image alive.
        var shared = MauiSkiaExtensions.GetOrCreatePlatformImage(MauiSkiaExtensions.NoPhotoFileName);
        if (shared is not null)
            image.SetImage(shared, ownsImage: false);
        else
            image.SetSourceFile(MauiSkiaExtensions.NoPhotoFileName);

        return image;
    }

    /// <summary>
    /// Registers a solid fill painter on a Core node (Core has no MAUI <c>BackgroundColor</c>).
    /// </summary>
    private static void ApplySolidBackground(SkUiCoreNode node, SKColor color) =>
        node.SetPaintBackground(canvas =>
        {
            using var paint = new SKPaint { Color = color, IsAntialias = true, Style = SKPaintStyle.Fill };
            canvas.DrawRect(0, 0, (float)node.Frame.Width, (float)node.Frame.Height, paint);
        });
}
