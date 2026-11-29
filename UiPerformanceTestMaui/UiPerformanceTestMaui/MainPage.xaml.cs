namespace UiPerformanceTestMaui;

using static Extensions;

public partial class MainPage
{
    public MainPage()
    {
        InitializeComponent();
        Title = AppInfo.Name;
        GenerateNavigationButtons();
    }

    private void GenerateNavigationButtons()
    {
        var hostPageType = typeof(PerformanceTestPage);
        var pageAssembly = hostPageType.Assembly;
        foreach (var pageType in pageAssembly.GetTypes())
        {
            if (pageType.IsAbstract || !pageType.IsSubclassOf(hostPageType))
                continue;
            // Skip intermediate hosts; only leaf pages.
            if (pageType == typeof(UiBenchmarkBasePage) || pageType == typeof(BenchmarkBasePage))
                continue;

            var button = (Button)ButtonTemplate.CreateContent();
            button.Text = PerformanceTestPage.GetPageTitleForType(pageType);
            button.Clicked += (_, _) => OpenPage(pageType);
            ContentLayout.Add(button);
        }
    }

    private void OpenPage(Type pageType)
    {
        var pageTitle = PerformanceTestPage.GetPageTitleForType(pageType);
        LogLine($"{LongLine}\n{LinePrefix}Opening test page: {pageTitle}");
        var page = (ContentPage)Activator.CreateInstance(pageType)!;
        Navigation.PushAsync(new NavigationPage(page));
    }
}
