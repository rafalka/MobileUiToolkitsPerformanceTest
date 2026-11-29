#nullable enable

using Newtonsoft.Json;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

public abstract class LocationGridTestBasePage : UiBenchmarkBasePage
{
    protected const int RowHeight = 40;

    public List<LocationsScheduleVm>? Schedule
    {
        get;
        protected set
        {
            if (Equals(value, field)) return;
            field = value;
            OnPropertyChanged();
        }
    }

    protected async Task PrepareTestEnvironment()
    {
        PageContent = null;
        MauiSkiaExtensions.PreloadPlatformImage(MauiSkiaExtensions.NoPhotoFileName);
        if (Schedule is null)
        {
            var json = await Extensions.LoadMauiTextAsset("LocationSchedules.json");
            var list = JsonConvert.DeserializeObject<List<LocationsScheduleVm>>(json)!;
            Schedule = list;
        }
    }

    protected static Grid CreateGrid()
    {
        var grid = new Grid
        {
            Padding = 1,
            RowSpacing = 1,
            ColumnSpacing = 1,
            BackgroundColor = Colors.LightGray,
            ColumnDefinitions =
            {
                //new ColumnDefinition { Width = new GridLength(190, GridUnitType.Absolute) },
                // new ColumnDefinition { Width = new GridLength(1, GridUnitType.Absolute) },
                new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
            }
        };
        return grid;
    }
}