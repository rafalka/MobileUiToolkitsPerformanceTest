# ui_performance_test

Flutter UI performance test app mirroring the MAUI benchmark harness.

## Test pages

- **Location Grid (Flutter)** — UI layout generation from `LocationSchedules.json`
- **Language Benchmarks (Dart / VM)** — VM microbenchmarks; workload sizes from repo-root `LanguageBenchmarks.json`
- **Framework Benchmarks (Dart)** — collections, strings, allocation, file I/O, JSON

Logs use the same format as other projects (`Starting test`, `Test completed in Nms`, sub-step `execution completed in N ms`) for `parse-perf-logcat.py`.

## Run

```bash
flutter run
```

## Analyze

```bash
dart analyze
```
