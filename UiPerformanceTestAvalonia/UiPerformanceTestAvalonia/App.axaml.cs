using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using UiPerformanceTestAvalonia.Windows;

namespace UiPerformanceTestAvalonia;

using static Extensions;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avalonia 12 disables DataAnnotations validation by default (avoids conflicts
            // with CommunityToolkit.Mvvm). BindingPlugins are no longer public/configurable.
            desktop.MainWindow = new Windows.MainWindow();
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activityLifetime)
        {
            // Avalonia 12+ Android creates activities dynamically; supply a factory instead of one view.
            activityLifetime.MainViewFactory = CreateNavigationContainer;
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            // iOS, browser, and other single-view hosts still use a fixed MainView instance.
            singleViewPlatform.MainView = CreateNavigationContainer();
        }

        base.OnFrameworkInitializationCompleted();
        Console.WriteLine($"{LongLine}\n{LinePrefix}Starting application: {AppTitle}");
    }

    /// <summary>
    /// Creates the root navigation host for single-view platforms and stores it for page navigation.
    /// </summary>
    /// <returns>A <see cref="ContentControl"/> whose content is the main test menu.</returns>
    private static ContentControl CreateNavigationContainer()
    {
        var navigationContainer = new ContentControl
        {
            Content = Windows.MainWindow.CreateMainContentView()
        };
        NavigationContainer.Current = navigationContainer;
        return navigationContainer;
    }
}