using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace UiPerformanceTestAvalonia.Android;

/// <summary>
/// Android application entry point that configures and starts the Avalonia app builder.
/// Required by Avalonia 12+, which moved initialization off <see cref="AvaloniaMainActivity"/>.
/// </summary>
[Application]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    /// <summary>
    /// Creates the Android application instance from the JNI runtime handle.
    /// </summary>
    /// <param name="javaReference">JNI reference to the underlying Java application object.</param>
    /// <param name="transfer">Ownership transfer mode for the JNI handle.</param>
    protected AndroidApp(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    /// <summary>
    /// Applies shared Avalonia builder customizations used by this Android host.
    /// </summary>
    /// <param name="builder">The Avalonia application builder to customize.</param>
    /// <returns>The customized <see cref="AppBuilder"/>.</returns>
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
}
