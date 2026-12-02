# MobileUiToolkitsPerformanceTest

Repository that contains Mobile UI toolkits performance comparison.

Cross-framework UI performance comparison suite (MAUI, Avalonia, Flutter, React Native, native Android).

Each app includes UI grid scenarios plus **language** and **framework** microbenchmark pages (loops, call overhead, collections, file I/O, `LocationSchedules.json` deserialize). Language workload sizes are shared via [`LanguageBenchmarks.json`](LanguageBenchmarks.json).

The React Native app ([`UiPerformanceTestReactNative`](UiPerformanceTestReactNative/README.md)) ships the language and framework pages and only the **Single Grid** UI scenario.

> **Scope of the UI comparison.** The UI part of this suite measures essentially one scenario: building a single
> static schedule table (`LocationSchedules.json`) from scratch and drawing its first frame on one device. It does not
> cover scrolling, virtualized lists, animations, re-layout or incremental updates, input handling, navigation, startup,
> memory use, other devices or OS versions, or iOS. One scenario is not enough to conclude that "toolkit X is faster
> than toolkit Y" in general — treat the numbers as a data point for this workload, not as a ranking of the frameworks.
> The language and framework microbenchmarks have the same limits: they time small synthetic loops, not real apps.

## Test page layout

Every app lays out its UI test page the same way, so the generated UI is built and drawn in a similar area on any
device: a **56dp** title bar (Avalonia: a 56dp back-button row), a **88dp** row of test buttons, the **test area**
filling the rest of the page (full width, clipped, with a vertical scroll view inside), and a **48dp one-line
summary** ("Test completed in …") with a **Details…** button at the bottom. The area is not pinned to a size, so it
differs between apps only by how each toolkit handles system bars and rounding.

Details… opens a popup (Avalonia: an overlay panel) with every log line of the last test — the sub-measurements that
used to be printed under the test area. Pages have no Close button; use the title-bar back arrow or the system back
button. Language / framework pages use the same one-line summary and Details… button.

Each UI page logs its test area once when it is laid out (`Test area: <width> x <height> dp`), so the sizes can be
compared across apps.

All apps share the same performance log event format so results can be collected from Android logcat and parsed with a single tool:

- `Starting application: <app name>`
- `Opening test page: <page title>`
- `Starting test <title>: <description>`
- `Test completed in <ms>ms`

See [UiPerformanceTestMaui/README.md](UiPerformanceTestMaui/README.md) for MAUI development and multi-version APK builds.

## Build Android APKs

Build every framework from the repo root:

```bash
./build_all.sh              # MAUI 10 + 11, Avalonia, Flutter, Compose, Java, React Native
./build_all.sh 10           # MAUI 10 only (+ other frameworks)
./build_all.sh --dry-run    # print each plan without building
./build_all.sh --continue-on-error
./build_all.sh -p:Profiling=true   # forward MSBuild props to MAUI + Avalonia
```

Each framework folder also has a `build-android-apk.sh` that produces a Release APK under `binaries/`:

| Project | Command | Output |
|---------|---------|--------|
| All | `./build_all.sh` | all APKs below |
| MAUI | `UiPerformanceTestMaui/build-android-apk.sh 10` (or `11`) | `binaries/UI_perf_test-Maui10.apk` |
| Avalonia | `UiPerformanceTestAvalonia/build-android-apk.sh` | `binaries/UI_perf_test-Avalonia.apk` |
| Flutter | `UiPerformanceTestFlutter/build-android-apk.sh` | `binaries/UI_perf_test-Flutter.apk` |
| Compose | `UiPerformanceTestDroid/build-android-apk.sh` | `binaries/UI_perf_test-Compose.apk` |
| Java | `UiPerformanceTestDroidJava/build-android-apk.sh` | `binaries/UI_perf_test-Java.apk` |
| React Native | `UiPerformanceTestReactNative/build-android-apk.sh` | `binaries/UI_perf_test-ReactNative.apk` |

All scripts accept `--dry-run` to print the plan without building. MAUI and Avalonia scripts also accept `-p:` / `/p:` MSBuild properties (for example `-p:Profiling=true`); `build_all.sh` forwards those only to MAUI and Avalonia.

## Install Android APKs

After building, install every `UI_perf_test-*.apk` from `binaries/` onto a connected device:

```bash
./install_all.sh
./install_all.sh --dry-run
./install_all.sh -s emulator-5554
./install_all.sh --continue-on-error
```

Uses `adb install -r`. Requires a single device in `device` state, or pass `--serial`.

Compose, Java, Flutter, React Native, and Avalonia Android scripts auto-select a standard JDK (Microsoft/Temurin/Zulu/OpenJDK 17 or 21). That avoids GraalVM (AGP’s `jlink`-based JDK image transform fails under it) and Android Studio’s newer bundled JBRs (e.g. Java 25), which are incompatible with Flutter’s Gradle 8.x wrapper.

Parse Android logcat dumps from any project with [`parse-perf-logcat.py`](parse-perf-logcat.py) (supports `DOTNET`, `flutter`, `Performance`, and `ReactNativeJS` logcat tags):

```bash
adb logcat -d > perf.log
python3 parse-perf-logcat.py perf.log -o binaries/Results.xlsx
python3 parse-perf-logcat.py perf.log -o binaries/Results.md --format md
python3 parse-perf-logcat.py perf.log -o binaries/Results --format all
# Pivoted averages (Scenario | Test | Description | <app> [ms] | …):
python3 parse-perf-logcat.py perf.log -o binaries/Results --summary
python3 parse-perf-logcat.py perf.log -o binaries/Results-summary.xlsx --summary-only --format xlsx
```

## Shared test data

[`LocationSchedules.json`](LocationSchedules.json) at the repository root is the single schedule dataset used by all frameworks:

| Project | How it is included |
|---------|--------------------|
| MAUI | `MauiAsset` link in `.csproj` |
| Avalonia | `AvaloniaResource` link in `.csproj` |
| Flutter | symlink under `assets/` |
| Android Compose | symlink under `app/src/main/assets/` |
| Android Java | symlink under `app/src/main/assets/` |
| React Native | symlink under `android/app/src/main/assets/` |

[`LanguageBenchmarks.json`](LanguageBenchmarks.json) configures language microbenchmark workload sizes (iteration / element counts) for all frameworks that ship those tests:

| Project | How it is included |
|---------|--------------------|
| MAUI | `MauiAsset` link in `.csproj` |
| Avalonia | `AvaloniaResource` link in `.csproj` |
| Flutter | symlink under `assets/` |
| Android Compose | symlink under `app/src/main/assets/` |
| Android Java | symlink under `app/src/main/assets/` |
| React Native | symlink under `android/app/src/main/assets/` |

## Results

See the scope note at the top: these numbers cover one UI scenario and a set of microbenchmarks on one device.

The Single Grid results below were re-measured on 2026-12-02 with the shared [test page layout](#test-page-layout)
(every app reported a 360 × 476 dp test area) and the display at its native resolution. The earlier UI tables further
down predate both.

All tests were executed on a Samsung Galaxy S9 (Octa-core Exynos 9810, 4GB RAM, 5.8-inch Quad HD+ Super AMOLED, 1440×2960, ~570 ppi).
The display ships set to 1080×2220; the Single Grid table uses the native 1440×2960 at 640 dpi (360 dp wide in both
modes, so layouts are the same but 1.78× more pixels are drawn). The language and framework microbenchmarks do not
draw and were not re-run.

Average time is the mean of timed attempts after the first attempt (first attempt is ignored as a warm-up).

Language workload sizes come from [`LanguageBenchmarks.json`](LanguageBenchmarks.json). Platform-specific file I/O API names are merged in the summary as **File write** / **File read**.

React Native columns were measured on 2026-12-02 (11 runs of each Run All, first excluded); the other columns are from the earlier runs.

### Language Benchmarks (average ms)

| Test | Java | Compose | Flutter | Avalonia | MAUI 10 | MAUI 11 | React Native |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Run All | 473 | 408 | 496 | 1006 | 1079 | 591 | 21248 ⁴ |
| Integer for-loop | 62 | 53 | 77 | 89 | 87 | 53 | 1008 |
| Floating-point ops | 209 | 199 | 23 | 320 | 332 | 196 | 444 |
| Direct method calls | 29 | 16 | 83 | 128 | 138 | 86 | 450 |
| Virtual method calls | 17 | 20 | 67 | 111 | 103 | 81 | 1283 |
| Array fill and sum | 6 | 10 | 4 | 30 | 34 | 2 | 360 |
| Buffer reuse | 138 | 122 | 195 | 291 | 281 | 135 | 17489 ⁴ |
| Memory fill and copy | 9 | 14 | 28 | 25 | 37 | 22 | 173 |

⁴ Buffer reuse reads the buffer's `length` in its inner loops, like the other apps; on Hermes each read costs ~20 ns
(about 204 M reads), so it dominates the React Native Run All.

### Framework Benchmarks (average ms)

| Test | Java | Compose | Flutter | Avalonia | MAUI 10 | MAUI 11 | React Native |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Run All | 1142 | 1492 | 425 | 852 | 970 | 377 | 1519 |
| List add and enumerate | 338 | 664 | 91 | 78 | 53 | 30 | 306 |
| Array resize and copy | 20 | 24 | 45 | 102 | 146 | 48 | 464 |
| Dictionary insert and lookup | 72 | 220 | 140 | 35 | 58 | 18 | 251 |
| Naive string concatenation | 563 | 377 | 15 | 305 | 382 | 38 | 1 |
| StringBuilder append | 0 | 0 | 0 | 0 | 0 | 0 | 2 |
| Managed allocation pressure | 132 | 196 | 52 | 272 | 268 | 209 | 399 |
| File write | 3 | 3 | 44 | 3 | 6 | 4 | 7 |
| File read | 2 | 2 | 11 | 9 | 38 | 12 | 38 |
| Load LocationSchedules.json asset | 1 | 5 | 0 | 8 | 16 | 16 | 51 |
| Deserialize LocationSchedules.json | 2 | 2 | 0 | 4 | 3 | 2 | 0 |

### Single Grid comparison (2026-12-02, native resolution)

"Generate Single Grid" — the whole `LocationSchedules.json` schedule as one table (2*,2*,1*,1* columns, 40px rows,
1px LightGray lines, OpenSans, avatar), built from scratch and attached to the page. Samsung Galaxy S9, Android 10,
display at 1440×2960 / 640 dpi, Release APKs; each page opened in a freshly started app, 11 runs per test, the first is
a warm-up and is excluded from average/median. Driven by [`run-single-grid.py`](run-single-grid.py) (uiautomator taps;
Avalonia, which ignores injected taps, with Tab / Enter).

Versions used to build the measured APKs:

| App | UI toolkit / packages | Toolchain and runtime |
| --- | --- | --- |
| Android native (Java) | Android Views, AppCompat 1.8.0, Material 1.14.0 | AGP 9.3.2, targetSdk 37, ART |
| Android native (Compose) | Compose BOM 2026.08.00, Activity Compose 1.13.0 | AGP 9.3.2, Kotlin 2.4.10, targetSdk 37, ART |
| Flutter | Flutter 3.47.5 (stable, engine af7e796e16) | Dart 3.13.4, AOT (release) |
| Avalonia | Avalonia 12.1.1 (Android, Fluent theme) | .NET SDK 10.0.404, .NET 10.0.11 runtime, Mono |
| MAUI 10 | Microsoft.Maui.Controls 10.0.130; DrawnUi.Maui 1.10.8.16; SkiaUi.Maui 1.18.0; SkiaSharp 4.157.0 | .NET SDK 10.0.404 (workload set 10.0.400.1, .NET for Android 36.1.69), .NET 10.0.11 runtime, Mono |
| React Native | React Native 0.88.1 (New Architecture / Fabric), React 19.3.0, @dr.pogodin/react-native-fs 2.41.0 | AGP 9.2.1, Kotlin 2.2.0, targetSdk 36, Hermes (hermes-v260318099.0.5, bytecode precompiled) |
| MAUI 11 | Microsoft.Maui.Controls 11.0.10; DrawnUi.Maui 1.10.8.16; SkiaUi.Maui 1.18.0; SkiaSharp 4.157.0 | .NET SDK 11.0.100 (maui-android workload 11.0.0, .NET for Android 37.2.31) ³, .NET 11.0.0 runtime, CoreCLR |

³ Built with the GA SDK. An earlier build had picked `11.0.100-preview.7` (`build-android-apk.sh` used `sort -V`, which
ranks a preview above the GA release; it now prefers released SDKs); its results were within run-to-run noise.

The clock starts when the test button handler begins and stops once the UI thread has built, measured, laid out and
drawn (recorded) the new content — after the first frame's traversal on Android Views / MAUI Controls / Java,
after `endOfFrame` on Flutter, after the first draw of the generated root on Compose, after the Render-priority
layout/commit job on Avalonia, and on React Native after the traversal of the frame that mounts the committed Fabric
tree (a Choreographer frame callback posted once React's `useLayoutEffect` has run). GPU rasterization on the render
thread is not included for these.
DrawnUi and SkiaUi lay out and/or record inside their own frame pipeline, so those pages wait for the first frame the
GPU canvas has composited; their times therefore also include rasterization.

| Framework | Implementation | Average (ms) | Median (ms) | First attempt (ms) |
| --- | --- | ---: | ---: | ---: |
| Android native (Java) | Views: custom `TableGridView` with `TextView`/`ImageView` cells | 127 | 127 | 153 |
| Android native (Compose) | `Column`/`Row`/`Box` + `BasicText` | 176 | 178 | 235 |
| Flutter 3.47 | `Column`/`Row`/`Container` + `Text` | 106 | 107 | 188 |
| Avalonia 12.1 | `Grid` + `TextBlock`/`Image` | 222 | 222 | 296 |
| React Native 0.88 | `View` + `Text`/`Image` ⁵ | 597 | 594 | 1181 |
| MAUI 10 (10.0.130) | MAUI Controls `Grid` ¹ | 922 | 920 | 835 |
| MAUI 11 (11.0.10) | MAUI Controls `Grid` ¹ | 485 | 477 | 1000 |
| MAUI 10 + DrawnUi 1.10.8.16 | `SkiaLayout` grid | 497 | 494 | 1317 |
| MAUI 11 + DrawnUi 1.10.8.16 | `SkiaLayout` grid ⁶ | 414 | 432 | 1758 |
| MAUI 10 + SkiaUi.Maui 1.18.0 | `SkUiGrid` (MAUI-compatible layer) ² | 334 | 328 | 824 |
| MAUI 11 + SkiaUi.Maui 1.18.0 | `SkUiGrid` (MAUI-compatible layer) ² | 189 | 176 | 1117 |
| MAUI 10 + SkiaUi.Maui 1.18.0 | `SkUiCoreGrid` (Core) | 90 | 89 | 154 |
| MAUI 11 + SkiaUi.Maui 1.18.0 | `SkUiCoreGrid` (Core) | 61 | 60 | 154 |
| MAUI 10 + SkiaUi.Maui 1.18.0 | `SkUiCoreGrid` (Core, Shaped text) | 95 | 94 | 105 |
| MAUI 11 + SkiaUi.Maui 1.18.0 | `SkUiCoreGrid` (Core, Shaped text) | 49 | 47 | 72 |
| MAUI 10 + SkiaUi.Maui 1.18.0 | `SkUiCoreGrid` (Core, Simple text) | 85 | 85 | 115 |
| MAUI 11 + SkiaUi.Maui 1.18.0 | `SkUiCoreGrid` (Core, Simple text) | 56 | 52 | 57 |
| MAUI 10 + SkiaUi.Maui 1.18.0 | `SkUiCoreTable` (Core) | 102 | 102 | 142 |
| MAUI 11 + SkiaUi.Maui 1.18.0 | `SkUiCoreTable` (Core) | 60 | 60 | 110 |
| MAUI 10 + SkiaSharp 4.157 | one `SKCanvasView` drawing the table ⁷ | 198 | 196 | 400 |
| MAUI 11 + SkiaSharp 4.157 | one `SKCanvasView` drawing the table ⁷ | 232 | 210 | 302 |

¹ Includes two MAUI app fixes (commit `9a7e353`): the avatar `Image` uses a shared `ImageSource.FromFile` (on Android
it resolves to the drawable resource and is set synchronously; the cached stream source used before has no cache key,
so every avatar decoded the PNG again through Glide), and the implicit `Label` style keeps only plain values (its
`AppThemeBinding` and `VisualStateGroups` setters were cloned for each of the ~2,000 labels). The pre-fix APKs measured
at native resolution in the same session: 1430 / 1422 ms (MAUI 10) and 798 / 790 ms (MAUI 11) average / median, close
to the earlier 1080×2220 run (1612 and 745 ms), so the drop comes from the fixes, not from the resolution.
² `SkUiGrid` also uses a file `ImageSource` (SkiaUi caches decoded images by source), and Release builds pin MAUI's
visual tree diagnostics off (`EnableMauiDiagnostics=false`). Most of its gap to Core is building ~2,000 MAUI
`BindableObject`s (~160 ms on MAUI 10, ~120 ms on MAUI 11, vs ~16 ms for Core nodes; measured 2026-11-29).

⁵ About 404 ms of the average is after React has committed the tree (Fabric creating, measuring and drawing the ~2,000
native views; measured 2026-12-02 at 1080×2220); the rest is React render, Yoga layout and commit on the JS thread. The
avatar bitmap is decoded asynchronously by Fresco and may appear after the measured frame.
⁶ Noisy: 255–545 ms across the 10 timed runs.
⁷ `SKCanvasView` rasterizes on the CPU, so it is the one result that scales with pixel count: 113 / 108 ms at
1080×2220, about 1.8–2.1× that at native resolution.

Compared with the 2026-11-29 run at 1080×2220, the other rows moved by run-to-run noise, except SkiaUi Core, which
measured 15–40% faster (MAUI 10 Core 110 → 90, MAUI 11 Core 86 → 61 ms). Higher resolution would not explain a speed-up,
so treat that difference as device state rather than a real change.

### UI Grid Scenarios — earlier run (average ms)

Earlier measurements, kept for reference. They predate the 2026-11 grid rework and timing fixes and are **not
comparable** with the table above (different grid implementations and versions; Avalonia's stopwatch stopped before its
layout pass).

| Framework | Scenario | Test | Average Time (ms) |
| --- | --- | --- | ---: |
| MAUI 9 | Create UI programmatically *(not using bindings or styles)* | Single Grid | 1074 |
| | | Grids Layout | 1111 |
| | | Absolute Layout | 1005 |
| | Create UI in XAML | Grids Layout using BindableLayout | 1342 |
| | | Single Grid created in code but using items defined is DataTemplate | 1292 |
| | Create UI using DrawnUI package *(controls are drawn using Skia)* | Single Grid | 1121 |
| | | Grids Layout | 1303 |
| | Create UI using WebView | Generate simple HTML in C# | 104 |
| MAUI 10 | Create UI programmatically *(not using bindings or styles)* | Single Grid | 1548 |
| | | Grids Layout | 1946 |
| | | Absolute Layout | 1753 |
| | Create UI in XAML | Grids Layout using BindableLayout | 2662 |
| | | Single Grid created in code but using items defined is DataTemplate | 2212 |
| | Create UI using DrawnUI package *(controls are drawn using Skia)* | Single Grid | 646 |
| | | Grids Layout | 1338 |
| | | Absolute Layout | — |
| | Create UI using SkiaSharp *(renders text and images with Skia)* | Single Grid | 126 |
| | | Grids Layout | 1320 |
| | | Absolute Layout | 1275 |
| | Create UI using WebView | Generate simple HTML in C# | 135 |
| MAUI 11 *(preview)* | Create UI programmatically *(not using bindings or styles)* | Single Grid | 1330 |
| | | Grids Layout | 1524 |
| | | Absolute Layout | 1507 |
| | Create UI in XAML | Grids Layout using BindableLayout | 3420 |
| | | Single Grid created in code but using items defined is DataTemplate | 1664 |
| | Create UI using DrawnUI package *(controls are drawn using Skia)* | Single Grid | 640 |
| | | Grids Layout | 756 |
| | | Absolute Layout | 414 |
| | Create UI using SkiaSharp *(renders text and images with Skia)* | Single Grid | 174 |
| | | Grids Layout | 1102 |
| | | Absolute Layout | 1045 |
| | Create UI using WebView | Generate simple HTML in C# | 163 |
| Avalonia | Create UI programmatically *(not using bindings or styles)* | Single Grid | 338 |
| | | Grids Layout | 364 |
| | | Absolute Layout | 336 |
| Flutter | Create UI programmatically | Single Grid | 134 |
| Java | Create UI programmatically | Single Grid | 226 |

MAUI 10 DrawnUI Absolute Layout has a first attempt only in the source log (no averaged attempts). WebView first attempts are much slower than the steady-state average (~600–1200 ms).
