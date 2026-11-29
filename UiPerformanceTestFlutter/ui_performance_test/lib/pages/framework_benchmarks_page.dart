import 'package:flutter/material.dart';

import '../benchmarks/framework_benchmarks.dart';
import '../extensions.dart';
import '../models/test_spec.dart';
import 'benchmark_base_page.dart';

/// Hosts Dart / Flutter framework microbenchmarks (collections, strings, allocation, file I/O, JSON).
class FrameworkBenchmarksPage extends BenchmarkBasePage {
  const FrameworkBenchmarksPage({super.key});

  static const title = 'Framework Benchmarks (Dart)';

  @override
  String get pageTitle => title;

  @override
  State<FrameworkBenchmarksPage> createState() => _FrameworkBenchmarksPageState();
}

class _FrameworkBenchmarksPageState extends BenchmarkBasePageState<FrameworkBenchmarksPage> {
  @override
  void initState() {
    super.initState();
    initPerformanceTests([
      TestSpec(
        'Run All',
        'Runs every framework microbenchmark in sequence',
        () => runAllChildTests(),
      ),
      TestSpec(
        'List<>',
        'Add and enumerate ${FrameworkBenchmarks.collectionElementCount} ints',
        listAsync,
      ),
      TestSpec(
        'Array Resize/Copy',
        'Grow and copy ${FrameworkBenchmarks.collectionElementCount} ints',
        arrayAsync,
      ),
      TestSpec(
        'Dictionary',
        'Insert and lookup ${FrameworkBenchmarks.dictionaryEntryCount} entries',
        dictionaryAsync,
      ),
      TestSpec(
        'Strings',
        'Naive concatenation vs StringBuffer',
        stringsAsync,
      ),
      TestSpec(
        'Memory Allocation',
        'Allocate ${FrameworkBenchmarks.allocationObjectCount} objects; log RSS delta',
        memoryAsync,
      ),
      TestSpec(
        'File I/O',
        'Write/read ${FrameworkBenchmarks.filePayloadBytes ~/ (1024 * 1024)} MiB in temp directory',
        fileIoAsync,
      ),
      TestSpec(
        'JSON LocationSchedules',
        'Load asset and deserialize LocationSchedules.json',
        jsonAsync,
      ),
    ]);
  }

  Future<void> listAsync() async {
    Extensions.logExecutionTime(
      FrameworkBenchmarks.listAddAndEnumerate,
      'List add and enumerate',
    );
  }

  Future<void> arrayAsync() async {
    Extensions.logExecutionTime(
      FrameworkBenchmarks.arrayResizeAndCopy,
      'Array resize and copy',
    );
  }

  Future<void> dictionaryAsync() async {
    Extensions.logExecutionTime(
      FrameworkBenchmarks.dictionaryInsertAndLookup,
      'Dictionary insert and lookup',
    );
  }

  Future<void> stringsAsync() async {
    FrameworkBenchmarks.stringConcatVsBuilder();
  }

  Future<void> memoryAsync() async {
    Extensions.logExecutionTime(
      FrameworkBenchmarks.allocationPressure,
      'Managed allocation pressure',
    );
  }

  Future<void> fileIoAsync() => FrameworkBenchmarks.fileWriteAndRead();

  Future<void> jsonAsync() => FrameworkBenchmarks.jsonDeserializeLocationSchedules();
}
