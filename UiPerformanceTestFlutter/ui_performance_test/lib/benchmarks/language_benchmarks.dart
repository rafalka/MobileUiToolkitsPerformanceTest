import 'dart:typed_data';

import '../extensions.dart';
import 'benchmark_sink.dart';
import 'language_benchmark_settings.dart';

/// Dart / VM language-level microbenchmarks. Workload sizes come from repository-root
/// [LanguageBenchmarkSettings.assetFileName].
class LanguageBenchmarks {
  LanguageBenchmarks._();

  static Future<void>? _loadFuture;
  static LanguageBenchmarkSettings? _settings;

  static LanguageBenchmarkSettings get settings {
    final value = _settings;
    if (value == null) {
      throw StateError(
          '${LanguageBenchmarkSettings.assetFileName} has not been loaded. Call ensureSettingsAsync first.');
    }
    return value;
  }

  static Future<void> ensureSettingsAsync() {
    if (_settings != null) {
      return Future.value();
    }
    return _loadFuture ??= _loadSettings();
  }

  static Future<void> _loadSettings() async {
    final json =
        await Extensions.loadTextAsset(LanguageBenchmarkSettings.assetFileName);
    _settings = LanguageBenchmarkSettings.fromJson(json);
    Extensions.logLine(
        '${Extensions.linePrefix} Loaded ${LanguageBenchmarkSettings.assetFileName}');
  }

  static void integerForLoop() {
    final iterations = settings.integerLoopIterations;
    var sum = 0;
    for (var i = 0; i < iterations; i++) {
      sum += i;
    }
    BenchmarkSink.consume(sum);
  }

  static void floatingPointOps() {
    final iterations = settings.floatingPointIterations;
    var acc = 1.0;
    for (var i = 1; i <= iterations; i++) {
      acc = acc * 1.0000001 + i * 0.0000001;
      acc /= 1.00000005;
    }
    BenchmarkSink.consumeDouble(acc);
  }

  static void directMethodCalls() {
    final iterations = settings.methodCallIterations;
    var sum = 0;
    for (var i = 0; i < iterations; i++) {
      sum = nonInlineAdd(sum, 1);
    }
    BenchmarkSink.consume(sum);
  }

  static void virtualMethodCalls() {
    final iterations = settings.methodCallIterations;
    final IAdder adder = _Adder();
    var sum = 0;
    for (var i = 0; i < iterations; i++) {
      sum = adder.add(sum, 1);
    }
    BenchmarkSink.consume(sum);
  }

  static void arrayFillAndSum() {
    final count = settings.arrayElementCount;
    final data = Int32List(count);
    for (var i = 0; i < data.length; i++) {
      data[i] = i;
    }

    var sum = 0;
    for (var i = 0; i < data.length; i++) {
      sum += data[i];
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(data);
  }

  /// Reuses one heap buffer across outer iterations (same algorithm on every framework).
  static void bufferReuseOps() {
    final outerIterations = settings.spanOuterIterations;
    final elementCount = settings.spanElementCount;
    final buffer = Int32List(elementCount);
    var total = 0;

    for (var outer = 0; outer < outerIterations; outer++) {
      for (var i = 0; i < buffer.length; i++) {
        buffer[i] = i + outer;
      }

      var sum = 0;
      for (var i = 0; i < buffer.length; i++) {
        sum += buffer[i];
      }
      total ^= sum;
    }

    BenchmarkSink.consume(total);
    BenchmarkSink.consumeObject(buffer);
  }

  /// Element-wise fill, copy, and sum of two heap int buffers (same algorithm everywhere).
  static void memoryFillAndCopy() {
    final count = settings.unsafeElementCount;
    final source = Int32List(count);
    final destination = Int32List(count);

    for (var i = 0; i < count; i++) {
      source[i] = i;
    }

    for (var i = 0; i < count; i++) {
      destination[i] = source[i];
    }

    var sum = 0;
    for (var i = 0; i < count; i++) {
      sum += destination[i];
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(destination);
  }

  @pragma('vm:never-inline')
  static int nonInlineAdd(int a, int b) => a + b;
}

abstract interface class IAdder {
  int add(int a, int b);
}

class _Adder implements IAdder {
  @override
  @pragma('vm:never-inline')
  int add(int a, int b) => a + b;
}
