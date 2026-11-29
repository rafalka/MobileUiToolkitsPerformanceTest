#nullable enable

using Avalonia.Controls;

namespace UiPerformanceTestAvalonia;

public static class NavigationContainer
{
    public static ContentControl? Current { get; set; }
}
