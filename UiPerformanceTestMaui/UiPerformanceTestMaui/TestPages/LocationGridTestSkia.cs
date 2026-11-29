#nullable enable

using Microsoft.Maui.Layouts;
using Newtonsoft.Json;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

using static Extensions;

/// <summary>
/// Test page for location grid layouts using SkiaSharp rendering.
/// Single-grid mode paints the full schedule on one canvas; grid and absolute-layout modes
/// use MAUI layout containers with <see cref="SkiaTextView"/> and <see cref="SkiaImageView"/> cells.
/// </summary>
public class LocationGridTestSkia : UiBenchmarkBasePage
{
    private const int RowHeight = 40;
    private List<LocationsScheduleVm>? _schedule;

    protected override string PageTitle => "Location Grid (SkiaSharp)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate Single Grid", "Generate Single Grid", GenerateSingleScheduleGrid, PrepareTestEnvironment),
        new("Generate Grid layout", "VerticalStackLayout with one Grid per location; SkiaSharp renders text and images", GenerateScheduleGridLayout, PrepareTestEnvironment),
        new("Generate AbsoluteLayout", "AbsoluteLayout positions cells; SkiaSharp renders text and images", GenerateScheduleAbsoluteLayout, PrepareTestEnvironment)
    };

    private async Task PrepareTestEnvironment()
    {
        if (_schedule is null)
        {
            var json = await LoadMauiTextAsset("LocationSchedules.json");
            _schedule = JsonConvert.DeserializeObject<List<LocationsScheduleVm>>(json)!;
        }

        PageContent = null;
        MauiSkiaExtensions.PreloadPlatformImage(MauiSkiaExtensions.NoPhotoFileName);
    }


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

    /// <summary>
    /// Wraps content in a platform <see cref="ScrollView"/>.
    /// Static Skia content is rasterized once at full content height; native scrolling
    /// composes the bitmap without per-frame Skia redraws. In-canvas Skia scrolling would
    /// require <see cref="SKCanvasView.InvalidateSurface"/> on every pan frame (CPU repaint),
    /// and SKGLView/DrawnUi SkiaScroll is covered separately by <see cref="LocationGridTestDrawn"/>.
    /// </summary>
    private static ScrollView WrapInScrollView(View content) =>
        new()
        {
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Default,
        };
    
    private View GenerateSingleGrid()
    {
        var canvasView = new LocationGridCanvasView(_schedule!, RowHeight);
        canvasView.HorizontalOptions = LayoutOptions.Fill;
        canvasView.VerticalOptions = LayoutOptions.Start;
        return WrapInScrollView(canvasView);
    }

    private View GenerateGridLayout()
    {
        var layout = new VerticalStackLayout();
        foreach (var schedule in _schedule!)
        {
            var grid = GenerateScheduleSkiaGrid(schedule);
            // Adjacent grids share one border line, as rows do in a single grid.
            if (layout.Children.Count > 0)
                grid.Padding = new Thickness(1, 0, 1, 1);
            layout.Children.Add(grid);
        }

        return WrapInScrollView(layout);
    }

    private View GenerateAbsoluteLayout()
    {
        var totalWidth = Width > 0 ? Width : 400d;
        var absoluteLayout = new AbsoluteLayout
        {
            WidthRequest = totalWidth,
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.LightGray
        };

        // 1px outer border, like the grid padding.
        var positionY = 1;
        foreach (var schedule in _schedule!)
        {
            var height = AddSkiaAbsoluteLayoutRow(absoluteLayout, positionY, schedule, RowHeight, totalWidth);
            if (height > 0)
            {
                positionY += height + 1;
            }
        }

        absoluteLayout.HeightRequest = positionY;
        return WrapInScrollView(absoluteLayout);
    }

    private static Grid CreateGrid() =>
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

    private static Grid GenerateScheduleSkiaGrid(LocationsScheduleVm schedule)
    {
        var grid = CreateGrid();
        GenerateSkiaEmployeeRows(grid, schedule, RowHeight);
        return grid;
    }

    private static void GenerateSkiaEmployeeRows(Grid grid, LocationsScheduleVm schedule, int rowHeight)
    {
        var rowLength = new GridLength(rowHeight, GridUnitType.Absolute);
        var row = grid.RowDefinitions.Count;
        var employeeCount = schedule.EmployeeSchedules.Count;

        var storeNameView = new SkiaTextView
        {
            Text = schedule.Store,
            FontSize = 14,
            IsBold = true,
            BackgroundColor = Colors.White,
            Padding = new Thickness(24, 0, 0, 0),
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            WrapText = true,
        };

        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            grid.RowDefinitions.Add(new RowDefinition { Height = rowLength });

            var nameContainer = new HorizontalStackLayout
            {
                HeightRequest = rowHeight,
                Spacing = 12,
                Padding = new Thickness(12, 0, 4, 0),
                VerticalOptions = LayoutOptions.Fill,
                BackgroundColor = Colors.White
            };

            nameContainer.Children.Add(new SkiaImageView
            {
                WidthRequest = 24,
                HeightRequest = 24,
                VerticalOptions = LayoutOptions.Center,
                Source = MauiSkiaExtensions.NoPhotoFileName,
            });

            nameContainer.Children.Add(new SkiaTextView
            {
                Text = employee.Name,
                FontSize = 13,
                IsBold = true,
                TextColor = Colors.Black,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Center,
                ClipText = true,
            });

            grid.Add(nameContainer, 1, row + i);
            grid.Add(CreateSkiaTimeLabel(employee.StartTime, rowHeight), 2, row + i);
            grid.Add(CreateSkiaTimeLabel(employee.EndTime, rowHeight), 3, row + i);
        }

        grid.AddWithSpan(storeNameView, row, 0, employeeCount);
    }

    private static SkiaTextView CreateSkiaTimeLabel(string text, int rowHeight) =>
        new()
        {
            Text = text,
            FontSize = 13,
            HeightRequest = rowHeight,
            BackgroundColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
        };

    private static int AddSkiaAbsoluteLayoutRow(
        AbsoluteLayout absoluteLayout,
        int positionY,
        LocationsScheduleVm schedule,
        int rowHeight,
        double totalWidth)
    {
        var employeeCount = schedule.EmployeeSchedules.Count;
        if (employeeCount == 0)
        {
            return 0;
        }

        var totalHeight = employeeCount * rowHeight + (employeeCount - 1);
        var availableWidth = totalWidth - 2 - 3; // 1px border on each side + 3 column spacers
        var col0Width = availableWidth * 2.0 / 6.0;
        var col1Width = availableWidth * 2.0 / 6.0;
        var col2Width = availableWidth * 1.0 / 6.0;
        var col3Width = availableWidth * 1.0 / 6.0;

        var storeNameView = new SkiaTextView
        {
            Text = schedule.Store,
            FontSize = 14,
            IsBold = true,
            BackgroundColor = Colors.White,
            Padding = new Thickness(24, 0, 0, 0),
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            WrapText = true,
        };
        AbsoluteLayout.SetLayoutFlags(storeNameView, AbsoluteLayoutFlags.None);
        AbsoluteLayout.SetLayoutBounds(storeNameView, new Rect(1, positionY, col0Width, totalHeight));
        absoluteLayout.Children.Add(storeNameView);

        var col1StartX = 1 + col0Width + 1;
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            var rowY = positionY + i * (rowHeight + 1);

            var nameContainer = new HorizontalStackLayout
            {
                HeightRequest = rowHeight,
                Spacing = 12,
                Padding = new Thickness(12, 0, 4, 0),
                BackgroundColor = Colors.White
            };

            nameContainer.Children.Add(new SkiaImageView
            {
                WidthRequest = 24,
                HeightRequest = 24,
                VerticalOptions = LayoutOptions.Center,
                Source = MauiSkiaExtensions.NoPhotoFileName,
            });

            nameContainer.Children.Add(new SkiaTextView
            {
                Text = employee.Name,
                FontSize = 13,
                IsBold = true,
                TextColor = Colors.Black,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Center,
                ClipText = true,
            });

            AbsoluteLayout.SetLayoutFlags(nameContainer, AbsoluteLayoutFlags.None);
            AbsoluteLayout.SetLayoutBounds(nameContainer, new Rect(col1StartX, rowY, col1Width, rowHeight));
            absoluteLayout.Children.Add(nameContainer);

            var startTimeView = CreateSkiaTimeLabel(employee.StartTime, rowHeight);
            var col2StartX = col1StartX + col1Width + 1;
            AbsoluteLayout.SetLayoutFlags(startTimeView, AbsoluteLayoutFlags.None);
            AbsoluteLayout.SetLayoutBounds(startTimeView, new Rect(col2StartX, rowY, col2Width, rowHeight));
            absoluteLayout.Children.Add(startTimeView);

            var endTimeView = CreateSkiaTimeLabel(employee.EndTime, rowHeight);
            var col3StartX = col2StartX + col2Width + 1;
            AbsoluteLayout.SetLayoutFlags(endTimeView, AbsoluteLayoutFlags.None);
            AbsoluteLayout.SetLayoutBounds(endTimeView, new Rect(col3StartX, rowY, col3Width, rowHeight));
            absoluteLayout.Children.Add(endTimeView);
        }

        return totalHeight;
    }
}

/// <summary>
/// SkiaSharp canvas view that draws the whole schedule as one table matching <see cref="LocationGridTest"/>'s
/// single MAUI <see cref="Grid"/>: light gray background with 1px padding/spacing visible between white cells,
/// 2*,2*,1*,1* columns, store names spanning their employee rows.
/// Scrolling is handled by a parent MAUI <see cref="ScrollView"/> (see <see cref="LocationGridTestSkia.WrapInScrollView"/>).
/// </summary>
public class LocationGridCanvasView : SKCanvasView
{
    private const float GridPadding = 1;
    private const float Spacing = 1;
    private const float StorePaddingLeft = 24;
    private const float NamePaddingLeft = 12;
    private const float AvatarSize = 24;
    private const float NameSpacing = 12;

    private static readonly SKColor LineColor = SkiaViewHelpers.ToSkColor(Colors.LightGray);

    private readonly List<LocationsScheduleVm> _schedules;
    private readonly int _rowHeight;
    private readonly SKBitmap? _noPhotoBitmap;

    public LocationGridCanvasView(List<LocationsScheduleVm> schedules, int rowHeight)
    {
        _schedules = schedules;
        _rowHeight = rowHeight;
        _noPhotoBitmap = MauiSkiaExtensions.GetOrLoadPlatformImageBitmap(MauiSkiaExtensions.NoPhotoFileName);

        // SkiaSharp 4 will not paint a 0x0 surface, so the full content height is requested up front.
        HeightRequest = CalculateContentHeight();
        SizeChanged += OnSizeChanged;
        InvalidateSurface();
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (Width > 0)
        {
            InvalidateSurface();
        }
    }

    private float CalculateContentHeight()
    {
        var rows = _schedules.Sum(s => s.EmployeeSchedules.Count);
        return rows == 0 ? 2 * GridPadding : 2 * GridPadding + rows * _rowHeight + (rows - 1) * Spacing;
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var info = e.Info;
        // Scale from MAUI logical units to surface pixels, so 40pt rows and 13pt text match native views.
        var scale = SkiaViewHelpers.GetDrawingScale(info, Width);
        var totalWidth = SkiaViewHelpers.GetLogicalWidth(info, scale, Width);

        canvas.Clear(LineColor);
        canvas.Save();
        try
        {
            canvas.Scale(scale);
            DrawContent(canvas, totalWidth);
        }
        finally
        {
            canvas.Restore();
        }
    }

    private void DrawContent(SKCanvas canvas, float totalWidth)
    {
        using var storeFont = MauiSkiaExtensions.CreateLabelFont(14, bold: true);
        using var nameFont = MauiSkiaExtensions.CreateLabelFont(13, bold: true);
        using var timeFont = MauiSkiaExtensions.CreateLabelFont(13, bold: false);
        using var cellPaint = new SKPaint { Color = SKColors.White, Style = SKPaintStyle.Fill };
        using var textPaint = new SKPaint { Color = SKColors.Black, IsAntialias = true };

        // Same column math as Grid: star unit from the width left after padding and 3 column gaps.
        var unit = (totalWidth - 2 * GridPadding - 3 * Spacing) / 6f;
        var storeX = GridPadding;
        var storeWidth = 2 * unit;
        var nameX = storeX + storeWidth + Spacing;
        var nameWidth = 2 * unit;
        var startX = nameX + nameWidth + Spacing;
        var endX = startX + unit + Spacing;
        var rowStep = _rowHeight + Spacing;

        var y = GridPadding;
        foreach (var schedule in _schedules)
        {
            var employeeCount = schedule.EmployeeSchedules.Count;
            if (employeeCount == 0)
            {
                continue;
            }

            var storeRect = new SKRect(storeX, y, storeX + storeWidth, y + employeeCount * rowStep - Spacing);
            canvas.DrawRect(storeRect, cellPaint);
            SkiaTextBlock.Draw(canvas, schedule.Store,
                new SKRect(storeRect.Left + StorePaddingLeft, storeRect.Top, storeRect.Right, storeRect.Bottom),
                storeFont, textPaint, TextAlignment.Center, TextAlignment.Center, wrap: true);

            for (var i = 0; i < employeeCount; i++, y += rowStep)
            {
                var employee = schedule.EmployeeSchedules[i];
                var rowBottom = y + _rowHeight;

                var nameRect = new SKRect(nameX, y, nameX + nameWidth, rowBottom);
                canvas.DrawRect(nameRect, cellPaint);
                var avatarX = nameX + NamePaddingLeft;
                DrawAvatar(canvas, avatarX, y + (_rowHeight - AvatarSize) / 2f);

                // Names are clipped at the cell edge, like the Label overflowing its HorizontalStackLayout.
                canvas.Save();
                canvas.ClipRect(nameRect);
                SkiaTextBlock.Draw(canvas, employee.Name,
                    new SKRect(avatarX + AvatarSize + NameSpacing, y, float.MaxValue / 4, rowBottom),
                    nameFont, textPaint, TextAlignment.Start, TextAlignment.Center, wrap: false);
                canvas.Restore();

                var startRect = new SKRect(startX, y, startX + unit, rowBottom);
                canvas.DrawRect(startRect, cellPaint);
                SkiaTextBlock.Draw(canvas, employee.StartTime, startRect, timeFont, textPaint,
                    TextAlignment.Center, TextAlignment.Center, wrap: false);

                var endRect = new SKRect(endX, y, endX + unit, rowBottom);
                canvas.DrawRect(endRect, cellPaint);
                SkiaTextBlock.Draw(canvas, employee.EndTime, endRect, timeFont, textPaint,
                    TextAlignment.Center, TextAlignment.Center, wrap: false);
            }
        }
    }

    private void DrawAvatar(SKCanvas canvas, float avatarX, float avatarY)
    {
        var avatarRect = new SKRect(avatarX, avatarY, avatarX + AvatarSize, avatarY + AvatarSize);
        if (_noPhotoBitmap is not null)
        {
            canvas.DrawBitmap(_noPhotoBitmap, avatarRect, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            return;
        }

        using var paint = new SKPaint { Color = SKColor.Parse("#9A9EAD"), IsAntialias = true };
        canvas.DrawCircle(avatarRect.MidX, avatarRect.MidY, AvatarSize / 2f, paint);
    }
}
