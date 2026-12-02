# UI Perf Test React Native

React Native (0.88, New Architecture, Hermes) member of the cross-framework UI performance suite.
It ships:

- **Location Grid (React Native)** — only the *Generate Single Grid* scenario: the whole
  [`LocationSchedules.json`](../LocationSchedules.json) schedule as one table (2*,2*,1*,1* columns, 40px rows,
  1px LightGray lines, OpenSans, avatar), built from `View` / `Text` / `Image`.
- **Language Benchmarks (JavaScript / Hermes)** — loops, floating point, call overhead and typed-array memory;
  sizes from [`LanguageBenchmarks.json`](../LanguageBenchmarks.json).
- **Framework Benchmarks (JavaScript)** — `Array`, `Int32Array` resize/copy, `Map`, strings, allocation,
  file I/O and loading / parsing `LocationSchedules.json`.

Logs use the suite's shared format and go to logcat under the `ReactNativeJS` tag, which
[`parse-perf-logcat.py`](../parse-perf-logcat.py) reads.

## Build

```bash
./build-android-apk.sh            # npm ci if needed, then gradlew assembleRelease
./build-android-apk.sh --dry-run
```

Output: `../binaries/UI_perf_test-ReactNative.apk` (Release, JS bundle precompiled to Hermes bytecode).
Requires Node.js >= 22.11 and a JDK 17/21 (auto-selected like the other Android scripts).

For development: `npm start` and `npm run android`.

## Page layout

The grid page uses the suite's shared layout (see the main README): 56dp app bar, 88dp test buttons, the test area
filling the rest of the page, and a 48dp summary row with a **Details…** button that opens every log line of the last
test in a modal. Use the
app-bar back arrow or the Android back button to return to the main page.

## How the grid test is timed

The clock starts in the test button handler (after the previous grid was removed and that removal drawn) and stops
once the UI thread has mounted, measured, laid out and drawn the new content:

1. `setPageContent(<grid/>)`; React renders, Yoga lays out and Fabric commits the tree on the JS thread.
   `useLayoutEffect` of the generated root marks the end of that step (logged as `UI rendering` = total − this).
2. The app-local TurboModule `PerfFrame.awaitFrameDrawn()` ([`specs/NativePerfFrame.ts`](specs/NativePerfFrame.ts),
   [`PerfFrameModule.kt`](android/app/src/main/java/com/example/uiperformancetestreactnative/perf/PerfFrameModule.kt))
   posts a Choreographer frame callback and resolves from a message posted inside it, i.e. right after that
   frame's traversal — the frame in which Fabric mounts the committed views. Same end point as the Compose app.

The avatar `Image` is decoded asynchronously by Fresco, so (as for other async image pipelines) its bitmap may appear
after the measured frame.

## Notes on the benchmarks

- JavaScript has one number type (double), so integer sums are doubles; all sums stay exact.
- *Direct calls* call an exported module-level function; JavaScript cannot mark a function as never-inline.
- *Buffer reuse* reads `buffer.length` in the inner loop conditions, like the other apps. On Hermes that property
  read dominates (~20 ns each, 204 M reads), so this test is far slower than *Memory fill and copy*, which loops to a
  local count.
- *StringBuilder append* collects parts in an array and joins once (no StringBuilder in JS).
- *Memory Allocation* logs the Hermes heap allocation delta (`HermesInternal.getInstrumentedStats`) instead of RSS.
- *File I/O* uses [`@dr.pogodin/react-native-fs`](https://github.com/birdofpreyru/react-native-fs) with `ArrayBuffer`
  data (no base64), logged as `RNFS.writeFile` / `RNFS.readFile` (merged into *File write* / *File read* in summaries).
- Assets (`LocationSchedules.json`, `LanguageBenchmarks.json`) are symlinked into `android/app/src/main/assets/`
  and read with `readFileAssets`.

## iOS

The iOS project from the template is kept but not wired up: `PerfFrame` has no iOS implementation (the app falls back
to two `requestAnimationFrame`s), and the font and JSON files are not added to the app bundle. Only Android was built
and measured.
