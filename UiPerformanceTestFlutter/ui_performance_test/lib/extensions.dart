import 'package:flutter/services.dart';

/// Extension class providing utility methods for performance testing.
/// Includes constants for logging formatting and methods for loading assets
/// and measuring execution time.
class Extensions {
  /// Display / log name used for app-start events and launcher titles.
  static const String appTitle = 'UI Perf Test Flutter';

  static const String lineChar = '\u25ac';
  static const String shortLine = '\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac';
  static const String longLine =
      '\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac';
  static const String linePrefix = '\u2588 ';

  /// Log text of the running test, shown by the page's "Details…" button; null when not capturing.
  static StringBuffer? _capture;

  /// Starts copying log output into a fresh buffer (one test run).
  static void beginCapture() {
    _capture = StringBuffer();
  }

  /// Stops copying log output and returns what was captured.
  static String endCapture() {
    final text = _capture?.toString() ?? '';
    _capture = null;
    return text;
  }

  static void logLine(String message) {
    print(message);
    _capture?.writeln(message);
  }

  /// Log lines of a captured run without the decorative separators and prefixes.
  static List<String> detailLines(String captured) {
    return captured
        .split('\n')
        .map((line) {
          var text = line.trim();
          if (text.isEmpty || text.split('').every((c) => c == lineChar)) {
            return '';
          }
          if (text.startsWith(linePrefix)) {
            text = text.substring(linePrefix.length).trimLeft();
          }
          return text;
        })
        .where((line) => line.isNotEmpty)
        .toList();
  }

  /// Loads a text asset from the app's assets folder.
  static Future<String> loadTextAsset(String name) async {
    return rootBundle.loadString('assets/$name');
  }

  static T logExecutionTime<T>(T Function() action, String name) {
    logLine('$longLine\n$linePrefix Executing "$name"...');
    final stopwatch = Stopwatch();
    try {
      stopwatch.start();
      return action();
    } finally {
      stopwatch.stop();
      logLine(
          '$shortLine\n$linePrefix "$name" execution completed in ${stopwatch.elapsedMilliseconds} ms\n$longLine');
    }
  }

  static Future<T> logExecutionTimeAsync<T>(
    Future<T> Function() action,
    String name,
  ) async {
    logLine('$longLine\n$linePrefix Executing "$name"...');
    final stopwatch = Stopwatch();
    try {
      stopwatch.start();
      return await action();
    } finally {
      stopwatch.stop();
      logLine(
          '$shortLine\n$linePrefix "$name" execution completed in ${stopwatch.elapsedMilliseconds} ms\n$longLine');
    }
  }
}
