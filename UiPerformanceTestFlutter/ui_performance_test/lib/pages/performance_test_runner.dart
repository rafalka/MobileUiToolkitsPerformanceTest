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

  /// Height of the one-line summary row, the same in every app of the suite.
  static const double summaryRowHeight = 48;

  /// Log text of the last test run, shown by the "Details…" button.
  String _lastDetails = '';

  bool _testAreaSizeLogged = false;

  /// Logs the size of the test area once, so the suite can check it is the same in every app.
  void logTestAreaSize(double width, double height) {
    if (_testAreaSizeLogged) return;
    _testAreaSizeLogged = true;
    Extensions.logLine(
        '${Extensions.linePrefix}Test area: ${width.toStringAsFixed(0)} x ${height.toStringAsFixed(0)} dp');
  }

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

  /// True while a test runs; further taps are ignored so runs cannot overlap (the log capture
  /// shown under "Details…" belongs to one run).
  bool _isRunning = false;

  Future<void> runTest(TestSpec test) async {
    if (_isRunning) return;
    _isRunning = true;

    final output = 'Starting test ${test.title}: ${test.description}';
    Extensions.beginCapture();
    try {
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
        _logException(e);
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
      }

      if (test.finalizeAction != null) {
        await test.finalizeAction!();
      }
    } catch (e) {
      // Prepare or finalize failed: report it instead of timing anything.
      _logException(e);
      if (mounted) {
        setState(() {
          outputText = 'Test failed: $e';
        });
      }
    } finally {
      _lastDetails = Extensions.endCapture();
      _isRunning = false;
    }
  }

  void _logException(Object e) {
    Extensions.logLine(
        '${Extensions.longLine}\n${Extensions.linePrefix} EXCEPTION:\n${Extensions.linePrefix} $e\n${Extensions.shortLine}');
  }

  /// One-line summary of the current / last test, with a "Details…" button that shows every log
  /// line of the last test in a dialog.
  Widget buildSummaryBar() {
    return SizedBox(
      height: summaryRowHeight,
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 8),
        child: Row(
          children: [
            Expanded(
              child: Text(
                outputText,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(fontSize: 12),
              ),
            ),
            const SizedBox(width: 8),
            TextButton(
              onPressed: showDetails,
              child: const Text('Details…'),
            ),
          ],
        ),
      ),
    );
  }

  void showDetails() {
    final lines = Extensions.detailLines(_lastDetails);
    showDialog<void>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Details'),
        scrollable: true,
        content: Text(
          lines.isEmpty ? 'No test has run yet.' : lines.join('\n'),
          style: const TextStyle(fontSize: 12),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(),
            child: const Text('Close'),
          ),
        ],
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
