import 'package:flutter/material.dart';

import '../benchmarks/language_benchmarks.dart';
import '../extensions.dart';
import '../models/test_spec.dart';
import 'benchmark_base_page.dart';

/// Hosts Dart / VM language microbenchmarks (loops, floating point, call overhead, direct memory).
/// Workload sizes are read from LanguageBenchmarks.json.
class LanguageBenchmarksPage extends BenchmarkBasePage {
  const LanguageBenchmarksPage({super.key});

  static const title = 'Language Benchmarks (Dart / VM)';

  @override
  String get pageTitle => title;

  @override
  State<LanguageBenchmarksPage> createState() => _LanguageBenchmarksPageState();
}

class _LanguageBenchmarksPageState extends BenchmarkBasePageState<LanguageBenchmarksPage> {
  @override
  void initState() {
    super.initState();
    initPerformanceTests([
      TestSpec(
        'Run All',
        'Runs every language microbenchmark (sizes from LanguageBenchmarks.json)',
        () => runAllChildTests(),
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Integer Loop',
        'Sum integers; iteration count from LanguageBenchmarks.json',
        integerLoopAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Floating Point',
        'Multiply/add/divide; iteration count from LanguageBenchmarks.json',
        floatingPointAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Direct Calls',
        'Non-inlined static calls; count from LanguageBenchmarks.json',
        directCallsAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Virtual Calls',
        'Interface virtual calls; count from LanguageBenchmarks.json',
        virtualCallsAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Array Memory',
        'Fill and sum Int32List; size from LanguageBenchmarks.json',
        arrayMemoryAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Buffer Reuse',
        'Reuse one Int32List across outer iterations; sizes from LanguageBenchmarks.json',
        bufferReuseAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
      TestSpec(
        'Memory Fill/Copy',
        'Element-wise Int32List fill and copy; size from LanguageBenchmarks.json',
        memoryFillCopyAsync,
        prepareAction: LanguageBenchmarks.ensureSettingsAsync,
      ),
    ]);
  }

  Future<void> integerLoopAsync() async {
    final n = LanguageBenchmarks.settings.integerLoopIterations;
    Extensions.logExecutionTime(
      LanguageBenchmarks.integerForLoop,
      'Integer for-loop ($n iterations)',
    );
  }

  Future<void> floatingPointAsync() async {
    final n = LanguageBenchmarks.settings.floatingPointIterations;
    Extensions.logExecutionTime(
      LanguageBenchmarks.floatingPointOps,
      'Floating-point ops ($n iterations)',
    );
  }

  Future<void> directCallsAsync() async {
    final n = LanguageBenchmarks.settings.methodCallIterations;
    Extensions.logExecutionTime(
      LanguageBenchmarks.directMethodCalls,
      'Direct method calls ($n)',
    );
  }

  Future<void> virtualCallsAsync() async {
    final n = LanguageBenchmarks.settings.methodCallIterations;
    Extensions.logExecutionTime(
      LanguageBenchmarks.virtualMethodCalls,
      'Virtual method calls ($n)',
    );
  }

  Future<void> arrayMemoryAsync() async {
    final n = LanguageBenchmarks.settings.arrayElementCount;
    Extensions.logExecutionTime(
      LanguageBenchmarks.arrayFillAndSum,
      'Array fill and sum ($n ints)',
    );
  }

  Future<void> bufferReuseAsync() async {
    final s = LanguageBenchmarks.settings;
    Extensions.logExecutionTime(
      LanguageBenchmarks.bufferReuseOps,
      'Buffer reuse (${s.spanOuterIterations} x ${s.spanElementCount})',
    );
  }

  Future<void> memoryFillCopyAsync() async {
    final n = LanguageBenchmarks.settings.unsafeElementCount;
    Extensions.logExecutionTime(
      LanguageBenchmarks.memoryFillAndCopy,
      'Memory fill and copy ($n ints)',
    );
  }
}
