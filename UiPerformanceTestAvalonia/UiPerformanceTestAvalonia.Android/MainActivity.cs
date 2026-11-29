using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace UiPerformanceTestAvalonia.Android;

/// <summary>
/// Primary Android activity hosting the Avalonia single-view UI.
/// App initialization lives on <see cref="AndroidApp"/> (Avalonia 12+).
/// </summary>
[Activity(
    Label = "UI Perf Test Avalonia",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}
