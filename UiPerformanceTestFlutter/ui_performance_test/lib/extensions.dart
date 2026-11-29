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

  static void logLine(String message) {
    print(message);
  }

  /// Loads a text asset from the app's assets folder.
  static Future<String> loadTextAsset(String name) async {
    return rootBundle.loadString('assets/$name');
  }

  static T logExecutionTime<T>(T Function() action, String name) {
    print('$longLine\n$linePrefix Executing "$name"...');
    final stopwatch = Stopwatch();
    try {
      stopwatch.start();
      return action();
    } finally {
      stopwatch.stop();
      print(
          '$shortLine\n$linePrefix "$name" execution completed in ${stopwatch.elapsedMilliseconds} ms\n$longLine');
    }
  }

  static Future<T> logExecutionTimeAsync<T>(
    Future<T> Function() action,
    String name,
  ) async {
    print('$longLine\n$linePrefix Executing "$name"...');
    final stopwatch = Stopwatch();
    try {
      stopwatch.start();
      return await action();
    } finally {
      stopwatch.stop();
      print(
          '$shortLine\n$linePrefix "$name" execution completed in ${stopwatch.elapsedMilliseconds} ms\n$longLine');
    }
  }
}
