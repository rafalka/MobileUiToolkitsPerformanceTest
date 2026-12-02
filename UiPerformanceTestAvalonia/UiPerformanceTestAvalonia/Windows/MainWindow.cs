#nullable enable

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using UiPerformanceTestAvalonia.Views;
using static UiPerformanceTestAvalonia.NavigationContainer;
using static UiPerformanceTestAvalonia.Extensions;

namespace UiPerformanceTestAvalonia.Windows;

public class MainWindow : Window
{
    private ContentControl? _contentControl;

    public MainWindow()
    {
        Title = AppTitle;
        Width = 800;
        Height = 600;

        _contentControl = new ContentControl
        {
            Content = CreateMainContentView()
        };
        Content = _contentControl;
    }

    public static UserControl CreateMainContentView()
    {
        var mainPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 12,
            Margin = new Thickness(16)
        };

        var title = new TextBlock
        {
            Text = "Select a test to run:",
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Margin = new Thickness(0, 0, 0, 16)
        };
        mainPanel.Children.Add(title);

        // Location Grid Test button
        var locationGridTestButton = new Button
        {
            Content = "Location Grid (Avalonia)",
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(16, 8),
            Margin = new Thickness(0, 0, 0, 8)
        };
        locationGridTestButton.Click += (_, _) => NavigateToView(new LocationGridTestView());
        mainPanel.Children.Add(locationGridTestButton);

        var languageBenchButton = new Button
        {
            Content = "Language Benchmarks (C# / CLR)",
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(16, 8),
            Margin = new Thickness(0, 0, 0, 8)
        };
        languageBenchButton.Click += (_, _) => NavigateToView(new LanguageBenchmarksView());
        mainPanel.Children.Add(languageBenchButton);

        var frameworkBenchButton = new Button
        {
            Content = "Framework Benchmarks (.NET BCL)",
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(16, 8),
            Margin = new Thickness(0, 0, 0, 8)
        };
        frameworkBenchButton.Click += (_, _) => NavigateToView(new FrameworkBenchmarksView());
        mainPanel.Children.Add(frameworkBenchButton);

        var scrollViewer = new ScrollViewer
        {
            Content = mainPanel
        };

        var userControl = new UserControl
        {
            Content = scrollViewer
        };
        return userControl;
    }

    public static void NavigateToView(UserControl view)
    {
        if (view is PerformanceTestView perfView)
            Console.WriteLine($"{LongLine}\n{LinePrefix}Opening test page: {perfView.PageTitle}");

        // Find the main window and update its content
        if (Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (desktop.MainWindow is MainWindow mainWindow && mainWindow._contentControl != null)
            {
                // Wrap the view in a container with back button
                var container = CreateViewContainer(view);
                mainWindow._contentControl.Content = container;
            }
        }
        else if (Current != null)
        {
            // For single view platforms, use the navigation container
            var container = CreateViewContainer(view);
            Current.Content = container;
        }
    }

    private static UserControl CreateViewContainer(UserControl contentView)
    {
        var container = new Grid
        {
            RowDefinitions = new RowDefinitions
            {
                // Title bar row: 56dp, like the title bars of the other apps (keeps test areas similar).
                new RowDefinition { Height = new GridLength(56) },
                new RowDefinition { Height = GridLength.Star }  // Content
            }
        };

        // Title bar: back button and page title
        var backButton = new Button
        {
            Content = "← Back",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0),
            Padding = new Thickness(12, 6)
        };
        backButton.Click += (sender, args) =>
        {
            NavigateBack();
        };

        var titleBar = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(backButton, Dock.Left);
        titleBar.Children.Add(backButton);
        titleBar.Children.Add(new TextBlock
        {
            Text = (contentView as PerformanceTestView)?.PageTitle ?? string.Empty,
            FontSize = 20,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(8, 0),
        });
        Grid.SetRow(titleBar, 0);
        container.Children.Add(titleBar);

        // Content
        Grid.SetRow(contentView, 1);
        container.Children.Add(contentView);

        return new UserControl { Content = container };
    }

    public static void NavigateBack()
    {
        if (Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (desktop.MainWindow is MainWindow mainWindow && mainWindow._contentControl != null)
            {
                mainWindow._contentControl.Content = CreateMainContentView();
            }
        }
        else if (Current != null)
        {
            Current.Content = CreateMainContentView();
        }
    }
}
