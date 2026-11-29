#nullable enable

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Newtonsoft.Json;
using UiPerformanceTestAvalonia.Models;

namespace UiPerformanceTestAvalonia.Views;

using static Extensions;

public class LocationGridTestView : BaseView
{
    private const int RowHeight = 40;
    private List<LocationsScheduleVm>? _schedule;

    public override string PageTitle => "Location Grid (Avalonia)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate Single Grid", "Generate Single Grid", GenerateSingleScheduleGrid, PrepareTestEnvironment),
        new("Generate Grid layout", "Generate Grid layout", GenerateScheduleGridLayout, PrepareTestEnvironment),
        new("Generate AbsoluteLayout", "Generate AbsoluteLayout", GenerateScheduleAbsoluteLayout, PrepareTestEnvironment)
    };

    private async Task PrepareTestEnvironment()
    {
        if (_schedule is null)
        {
            var json = await LoadAvaloniaTextAsset("LocationSchedules.json");
            _schedule = JsonConvert.DeserializeObject<List<LocationsScheduleVm>>(json)!;
        }

        PageContent = null;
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

    // Reference look (MAUI Controls "Generate Single Grid"): a table whose lines are the LightGray grid
    // background showing through 1px padding/spacing around white cells; columns 2*,2*,1*,1*, rows 40.
    private const double Line = 1;
    private static readonly IBrush LineBrush = Brushes.LightGray; // #D3D3D3, as on MAUI

    // Same font as the MAUI reference; only the regular face is embedded, so bold is synthesized, as on MAUI.
    private static readonly FontFamily OpenSans =
        new($"avares://{typeof(Extensions).Assembly.GetName().Name}/Assets/Fonts#Open Sans");

    private static Bitmap? _avatarBitmap;

    private static Bitmap? AvatarBitmap
    {
        get
        {
            if (_avatarBitmap is null)
            {
                try
                {
                    var assembly = typeof(Extensions).Assembly.GetName().Name;
                    _avatarBitmap = new Bitmap(AssetLoader.Open(new Uri($"avares://{assembly}/Assets/no_photo.png")));
                }
                catch
                {
                    // Leave the avatar empty if the image is missing.
                }
            }

            return _avatarBitmap;
        }
    }

    private Control GenerateSingleGrid()
    {
        var grid = CreateGrid();
        foreach (var schedule in _schedule!)
        {
            GenerateEmployeeRows(grid, schedule, RowHeight);
        }

        return new ScrollViewer { Content = WrapGrid(grid, isFirst: true) };
    }

    private Control GenerateGridLayout()
    {
        var layout = new StackPanel { Orientation = Orientation.Vertical };
        foreach (var schedule in _schedule!)
        {
            if (schedule.EmployeeSchedules.Count == 0)
                continue;
            var grid = CreateGrid();
            GenerateEmployeeRows(grid, schedule, RowHeight);
            // Grids after the first drop the top padding so the line between two stores stays 1px thick.
            layout.Children.Add(WrapGrid(grid, isFirst: layout.Children.Count == 0));
        }

        return new ScrollViewer { Content = layout };
    }

    private Control GenerateAbsoluteLayout()
    {
        var totalWidth = ContentContainer.Bounds.Width > 0 ? ContentContainer.Bounds.Width : 400.0;
        var canvas = new Canvas
        {
            Width = totalWidth,
            Background = LineBrush
        };

        var positionY = Line;
        foreach (var schedule in _schedule!)
        {
            var height = AddEmployeeAbsoluteLayoutRow(canvas, positionY, schedule, RowHeight, totalWidth);
            if (height > 0)
                positionY += height + Line;
        }

        canvas.Height = positionY;
        return new ScrollViewer { Content = canvas };
    }

    public static Grid GenerateScheduleGrid(LocationsScheduleVm schedule)
    {
        var grid = CreateGrid();
        GenerateEmployeeRows(grid, schedule, RowHeight);
        return grid;
    }

    public static Grid CreateGrid()
    {
        var grid = new Grid
        {
            Background = LineBrush,
            RowSpacing = Line,
            ColumnSpacing = Line,
        };

        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        return grid;
    }

    /// <summary>Gives <paramref name="grid"/> the 1px LightGray outer border (Avalonia's Grid has no Padding).</summary>
    private static Border WrapGrid(Grid grid, bool isFirst) => new()
    {
        Background = LineBrush,
        Padding = isFirst ? new Thickness(Line) : new Thickness(Line, 0, Line, Line),
        Child = grid,
    };

    public static void GenerateEmployeeRows(Grid grid, LocationsScheduleVm schedule, int rowHeight)
    {
        var row = grid.RowDefinitions.Count;
        var employeeCount = schedule.EmployeeSchedules.Count;
        if (employeeCount == 0)
            return;

        var storeCell = CreateStoreCell(schedule.Store);
        Grid.SetRow(storeCell, row);
        Grid.SetRowSpan(storeCell, employeeCount);
        Grid.SetColumn(storeCell, 0);
        grid.Children.Add(storeCell);

        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(rowHeight, GridUnitType.Pixel) });

            AddToGrid(grid, CreateNameCell(employee.Name), row + i, 1);
            AddToGrid(grid, CreateTimeCell(employee.StartTime), row + i, 2);
            AddToGrid(grid, CreateTimeCell(employee.EndTime), row + i, 3);
        }
    }

    private static void AddToGrid(Grid grid, Control cell, int row, int column)
    {
        Grid.SetRow(cell, row);
        Grid.SetColumn(cell, column);
        grid.Children.Add(cell);
    }

    private static Border CreateStoreCell(string store) => new()
    {
        Background = Brushes.White,
        Padding = new Thickness(24, 0, 0, 0),
        Child = new TextBlock
        {
            Text = store,
            FontFamily = OpenSans,
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.Black,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        },
    };

    /// <summary>
    /// Avatar and name; as on MAUI, a long name is not clipped by its cell: it runs into the 1px line and
    /// the start-time cell, rendered later, covers the rest.
    /// </summary>
    private static Border CreateNameCell(string name)
    {
        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Margin = new Thickness(12, 0, 0, 0),
        };
        content.Children.Add(new Image
        {
            Width = 24,
            Height = 24,
            VerticalAlignment = VerticalAlignment.Center,
            Source = AvatarBitmap,
        });
        content.Children.Add(new TextBlock
        {
            Text = name,
            FontFamily = OpenSans,
            FontSize = 13,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.Black,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return new Border { Background = Brushes.White, Child = content };
    }

    private static Border CreateTimeCell(string text) => new()
    {
        Background = Brushes.White,
        Child = new TextBlock
        {
            Text = text,
            FontFamily = OpenSans,
            FontSize = 13,
            Foreground = Brushes.Black,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        },
    };

    public static double AddEmployeeAbsoluteLayoutRow(Canvas canvas,
        double positionY,
        LocationsScheduleVm schedule, int rowHeight,
        double totalWidth)
    {
        var employeeCount = schedule.EmployeeSchedules.Count;
        if (employeeCount == 0)
            return 0;

        var totalHeight = employeeCount * rowHeight + (employeeCount - 1) * Line;

        // Column proportions: 2:2:1:1 (total = 6), after 1px padding on both sides and 3 column spacers.
        var unit = (totalWidth - 2 * Line - 3 * Line) / 6.0;
        var storeX = Line;
        var nameX = storeX + 2 * unit + Line;
        var startX = nameX + 2 * unit + Line;
        var endX = startX + unit + Line;

        Place(canvas, CreateStoreCell(schedule.Store), storeX, positionY, 2 * unit, totalHeight);
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            var rowY = positionY + i * (rowHeight + Line);
            Place(canvas, CreateNameCell(employee.Name), nameX, rowY, 2 * unit, rowHeight);
            Place(canvas, CreateTimeCell(employee.StartTime), startX, rowY, unit, rowHeight);
            Place(canvas, CreateTimeCell(employee.EndTime), endX, rowY, unit, rowHeight);
        }

        return totalHeight;
    }

    private static void Place(Canvas canvas, Control cell, double x, double y, double width, double height)
    {
        cell.Width = width;
        cell.Height = height;
        Canvas.SetLeft(cell, x);
        Canvas.SetTop(cell, y);
        canvas.Children.Add(cell);
    }
}
