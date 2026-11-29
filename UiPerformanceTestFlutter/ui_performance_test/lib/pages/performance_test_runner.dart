import 'dart:async';

import 'package:flutter/material.dart';

import '../extensions.dart';
import '../models/test_spec.dart';

/// Shared timed-test runner: prepare/run/finalize, stopwatch logging, last-execution labels,
/// and "Run All" over child tests.
mixin PerformanceTestRunner<T extends StatefulWidget> on State<T> {
  String outputText = '';
  late List<TestSpec> tests;
  final Map<String, String> lastExecutionTimes = {};
  final Map<String, ({int sum, int count})> _executionStats = {};

  bool get reportUiRenderingSplit => true;

  int get maxOutputLines => 5;

  /// Clears any previous test UI. UI benchmark pages override this to null out [pageContent];
  /// language/framework pages leave it as a no-op.
  void clearPreviousTestUi() {}

  /// Best-effort GC after UI clear and before the timed test action begins.
  /// Dart has no public [GC.Collect]; yield so the runtime can reclaim after detach.
  Future<void> collectGarbageBeforeTest() async {
    await Future<void>.delayed(Duration.zero);
  }

  /// Formats last and average durations shown under/beside each test launcher.
  String formatExecutionTimes(int lastMilliseconds, int averageMilliseconds) =>
      'last: $lastMilliseconds ms, avg: $averageMilliseconds ms';

  void initPerformanceTests(List<TestSpec> testList) {
    tests = testList;
  }

  void reportLastExecutionTime(String testTitle, int elapsedMilliseconds) {
    final previous = _executionStats[testTitle] ?? (sum: 0, count: 0);
    final next = (
      sum: previous.sum + elapsedMilliseconds,
      count: previous.count + 1,
    );
    _executionStats[testTitle] = next;
    final average = next.sum ~/ next.count;
    setState(() {
      lastExecutionTimes[testTitle] =
          formatExecutionTimes(elapsedMilliseconds, average);
    });
  }

  Future<void> runAllChildTests({String runAllTitle = 'Run All'}) async {
    for (final test in tests) {
      if (test.title == runAllTitle) {
        continue;
      }

      if (test.prepareAction != null) {
        await test.prepareAction!();
      }

      clearPreviousTestUi();
      await collectGarbageBeforeTest();

      final stopwatch = Stopwatch()..start();
      await test.testAction();
      stopwatch.stop();

      if (mounted) {
        reportLastExecutionTime(test.title, stopwatch.elapsedMilliseconds);
      }
    }
  }

  Future<void> runTest(TestSpec test) async {
    final output = 'Starting test ${test.title}: ${test.description}';
    Extensions.logLine('${Extensions.longLine}\n${Extensions.linePrefix}$output');
    setState(() {
      outputText = output;
    });

    if (test.prepareAction != null) {
      await test.prepareAction!();
    }

    // Drop previous generated UI, then GC, before timing the next run.
    clearPreviousTestUi();
    await collectGarbageBeforeTest();

    await WidgetsBinding.instance.endOfFrame;

    final stopwatch = Stopwatch();
    try {
      stopwatch.start();
      await test.testAction();
    } catch (e) {
      Extensions.logLine(
          '${Extensions.longLine}\n${Extensions.linePrefix} EXCEPTION:\n${Extensions.linePrefix} $e\n${Extensions.shortLine}');
    } finally {
      final prePaintTime = stopwatch.elapsedMilliseconds;
      await WidgetsBinding.instance.endOfFrame;
      stopwatch.stop();
      final totalTime = stopwatch.elapsedMilliseconds;

      reportLastExecutionTime(test.title, totalTime);

      final output = reportUiRenderingSplit
          ? 'UI rendering: ${totalTime - prePaintTime}ms\n${Extensions.linePrefix}Test completed in ${totalTime}ms'
          : 'Test completed in ${totalTime}ms';
      Extensions.logLine('${Extensions.linePrefix}$output\n${Extensions.longLine}');
      setState(() {
        outputText = 'Test completed in ${totalTime}ms';
      });

      if (test.finalizeAction != null) {
        await test.finalizeAction!();
      }
    }
  }

  Widget buildOutputStrip() {
    // No Container.alignment: with it the strip grows to its max height even for one line of output.
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(16),
      constraints: BoxConstraints(
        maxHeight: 16.0 * 18 + 32,
      ),
      child: Text(
        outputText,
        maxLines: maxOutputLines,
        overflow: TextOverflow.ellipsis,
        style: const TextStyle(fontSize: 12),
      ),
    );
  }

  Widget buildCloseButton() {
    return Padding(
      padding: const EdgeInsets.all(16),
      child: ElevatedButton(
        onPressed: () => Navigator.of(context).pop(),
        child: const Text('Close'),
      ),
    );
  }

  Widget buildHorizontalTestLauncher(
    TestSpec test,
    VoidCallback onPressed,
  ) {
    return Padding(
      padding: const EdgeInsets.only(right: 16),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          ElevatedButton(
            onPressed: onPressed,
            child: Text(test.title),
          ),
          Text(
            lastExecutionTimes[test.title] ?? '',
            style: const TextStyle(fontSize: 11, color: Colors.grey),
            textAlign: TextAlign.center,
          ),
        ],
      ),
    );
  }

  Widget buildVerticalTestLauncher(
    TestSpec test,
    VoidCallback onPressed,
  ) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.center,
        children: [
          Expanded(
            child: ElevatedButton(
              onPressed: onPressed,
              child: Text(test.title),
            ),
          ),
          const SizedBox(width: 12),
          SizedBox(
            width: 110,
            child: Text(
              lastExecutionTimes[test.title] ?? '',
              style: const TextStyle(fontSize: 11, color: Colors.grey),
              textAlign: TextAlign.end,
            ),
          ),
        ],
      ),
    );
  }
}
