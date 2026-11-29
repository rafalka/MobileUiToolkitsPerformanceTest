namespace UiPerformanceTestMaui.TestPages;

public partial class LocationGridTextXaml
{
    protected override string PageTitle => "Location Grid (XAML)";

    private DataTemplate _storeLabelTemplate;
    private DataTemplate _employeeNameTemplate;
    private DataTemplate _startTimeTemplate;
    private DataTemplate _endTimeTemplate;
    private DataTemplate _bindableLayoutTemplate;

    public LocationGridTextXaml()
    {
        PrepareTestEnvironment().Forget();
        BindingContext = this;
        InitializeComponent();
        
        _storeLabelTemplate = (DataTemplate)Resources["StoreLabelTemplate"];
        _employeeNameTemplate = (DataTemplate)Resources["EmployeeNameTemplate"];
        _startTimeTemplate = (DataTemplate)Resources["StartTimeTemplate"];
        _endTimeTemplate = (DataTemplate)Resources["EndTimeTemplate"];
        _bindableLayoutTemplate = (DataTemplate)Resources["BindableLayoutTemplate"];
    }

    protected override ICollection<TestSpec> Tests => [
        new("Generate Bindable Layout", "Populates from DataTemplate a VerticalStackLayout that contains series of Grid per location which contains series or subgrids per employee schedule", 
            () => CreateViewFromTemplateAndAddToPage(_bindableLayoutTemplate), PrepareTestEnvironment),
        new("Generate Grid with elements from DataTemplate", "Single grid for all locations with elements generated from DataTemplates", 
            GenerateSingleScheduleGrid, PrepareTestEnvironment),
    ];

    private Task CreateViewFromTemplateAndAddToPage(DataTemplate template)
    {
        CreateAndAddViewToPage(() => (View)template.CreateContent());
        return Task.CompletedTask;
    }
    private Task GenerateSingleScheduleGrid()
    {
        CreateAndAddViewToPage(GenerateSingleGrid);
        return Task.CompletedTask;
    }
    
    private View GenerateSingleGrid()
    {
        var grid = CreateGrid();
        foreach (var schedule in Schedule!)
        {
            GenerateEmployeeRows(grid, schedule, RowHeight);
        }

        return new ScrollView { Content = grid};
    }
    
    private void GenerateEmployeeRows(Grid grid, LocationsScheduleVm schedule, int rowHeight)
    {
        var rowLenght = new GridLength(rowHeight, GridUnitType.Absolute);

        var row = grid.RowDefinitions.Count;

        var employeeCount = schedule.EmployeeSchedules.Count;

        // Store name label
        var storeNameLabel = (View)_storeLabelTemplate.CreateContent();
        storeNameLabel.BindingContext = schedule;

        // Create employee rows
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];

            // Add row definition for employee row
            grid.RowDefinitions.Add(new RowDefinition { Height = rowLenght });

            // Avatar and name container
            var nameContainer = (View)_employeeNameTemplate.CreateContent();
            nameContainer.BindingContext = employee;
            grid.Add(nameContainer, 1, row + i);

            // Start time
            var startTimeLabel = (View)_startTimeTemplate.CreateContent();
            startTimeLabel.HeightRequest = rowHeight;
            startTimeLabel.BindingContext = employee;
            grid.Add(startTimeLabel, 2, row + i);

            // End time
            var endTimeLabel = (View)_endTimeTemplate.CreateContent();
            endTimeLabel.HeightRequest = rowHeight;
            endTimeLabel.BindingContext = employee;
            grid.Add(endTimeLabel, 3, row + i);
        }

        grid.AddWithSpan(storeNameLabel, row, 0, employeeCount);
    }
}