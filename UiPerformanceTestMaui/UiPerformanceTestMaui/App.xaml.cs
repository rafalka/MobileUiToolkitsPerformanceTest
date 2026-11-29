namespace UiPerformanceTestMaui;

using static Extensions;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        LogLine($"{LongLine}\n{LinePrefix}Starting application: {AppInfo.Name}");
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(new MainPage()));
    }
}