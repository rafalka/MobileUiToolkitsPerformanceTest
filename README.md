# MobileUiToolkitsPerformanceTest

Repository that contains Mobile UI toolkits performance comparison.

Cross-framework UI performance comparison suite (MAUI, Avalonia, Flutter, native Android).

Each app includes UI grid scenarios plus **language** and **framework** microbenchmark pages (loops, call overhead, collections, file I/O, `LocationSchedules.json` deserialize). Language workload sizes are shared via [`LanguageBenchmarks.json`](LanguageBenchmarks.json).

All apps share the same performance log event format so results can be collected from Android logcat and parsed with a single tool:

- `Starting application: <app name>`
- `Opening test page: <page title>`
- `Starting test <title>: <description>`
- `Test completed in <ms>ms`

See [UiPerformanceTestMaui/README.md](UiPerformanceTestMaui/README.md) for MAUI development and multi-version APK builds.

## Build Android APKs

Build every framework from the repo root:

```bash
./build_all.sh              # MAUI 10 + 11, Avalonia, Flutter, Compose, Java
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

Compose, Java, Flutter, and Avalonia Android scripts auto-select a standard JDK (Microsoft/Temurin/Zulu/OpenJDK 17 or 21). That avoids GraalVM (AGP’s `jlink`-based JDK image transform fails under it) and Android Studio’s newer bundled JBRs (e.g. Java 25), which are incompatible with Flutter’s Gradle 8.x wrapper.

Parse Android logcat dumps from any project with [`parse-perf-logcat.py`](parse-perf-logcat.py) (supports `DOTNET`, `flutter`, and `Performance` logcat tags):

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

[`LanguageBenchmarks.json`](LanguageBenchmarks.json) configures language microbenchmark workload sizes (iteration / element counts) for all frameworks that ship those tests:

| Project | How it is included |
|---------|--------------------|
| MAUI | `MauiAsset` link in `.csproj` |
| Avalonia | `AvaloniaResource` link in `.csproj` |
| Flutter | symlink under `assets/` |
| Android Compose | symlink under `app/src/main/assets/` |
| Android Java | symlink under `app/src/main/assets/` |

## Results

All tests were executed on a Samsung Galaxy S9 (Octa-core Exynos 9810, 4GB RAM, 5.8-inch Quad HD+ Super AMOLED, 1440×2960, ~570 ppi).

Average time is the mean of timed attempts after the first attempt (first attempt is ignored as a warm-up).

Language workload sizes come from [`LanguageBenchmarks.json`](LanguageBenchmarks.json). Platform-specific file I/O API names are merged in the summary as **File write** / **File read**.

### Language Benchmarks (average ms)

| Test | Java | Compose | Flutter | Avalonia | MAUI 10 | MAUI 11 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Run All | 473 | 408 | 496 | 1006 | 1079 | 591 |
| Integer for-loop | 62 | 53 | 77 | 89 | 87 | 53 |
| Floating-point ops | 209 | 199 | 23 | 320 | 332 | 196 |
| Direct method calls | 29 | 16 | 83 | 128 | 138 | 86 |
| Virtual method calls | 17 | 20 | 67 | 111 | 103 | 81 |
| Array fill and sum | 6 | 10 | 4 | 30 | 34 | 2 |
| Buffer reuse | 138 | 122 | 195 | 291 | 281 | 135 |
| Memory fill and copy | 9 | 14 | 28 | 25 | 37 | 22 |

### Framework Benchmarks (average ms)

| Test | Java | Compose | Flutter | Avalonia | MAUI 10 | MAUI 11 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Run All | 1142 | 1492 | 425 | 852 | 970 | 377 |
| List add and enumerate | 338 | 664 | 91 | 78 | 53 | 30 |
| Array resize and copy | 20 | 24 | 45 | 102 | 146 | 48 |
| Dictionary insert and lookup | 72 | 220 | 140 | 35 | 58 | 18 |
| Naive string concatenation | 563 | 377 | 15 | 305 | 382 | 38 |
| StringBuilder append | 0 | 0 | 0 | 0 | 0 | 0 |
| Managed allocation pressure | 132 | 196 | 52 | 272 | 268 | 209 |
| File write | 3 | 3 | 44 | 3 | 6 | 4 |
| File read | 2 | 2 | 11 | 9 | 38 | 12 |
| Load LocationSchedules.json asset | 1 | 5 | 0 | 8 | 16 | 16 |
| Deserialize LocationSchedules.json | 2 | 2 | 0 | 4 | 3 | 2 |

### UI Grid Scenarios (average ms)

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
