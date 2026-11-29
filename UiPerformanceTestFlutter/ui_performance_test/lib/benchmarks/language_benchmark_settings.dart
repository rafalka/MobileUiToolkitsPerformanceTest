import 'dart:convert';

/// Workload sizes for language microbenchmarks, loaded from repository-root
/// [LanguageBenchmarks.json] (packaged as a Flutter asset).
class LanguageBenchmarkSettings {
  static const assetFileName = 'LanguageBenchmarks.json';

  final int integerLoopIterations;
  final int floatingPointIterations;
  final int methodCallIterations;
  final int arrayElementCount;
  final int spanElementCount;
  final int spanOuterIterations;
  final int unsafeElementCount;

  LanguageBenchmarkSettings({
    required this.integerLoopIterations,
    required this.floatingPointIterations,
    required this.methodCallIterations,
    required this.arrayElementCount,
    required this.spanElementCount,
    required this.spanOuterIterations,
    required this.unsafeElementCount,
  });

  factory LanguageBenchmarkSettings.fromJson(String json) {
    final decoded = jsonDecode(json);
    if (decoded is! Map<String, dynamic>) {
      throw FormatException('Failed to deserialize $assetFileName.');
    }

    final settings = LanguageBenchmarkSettings(
      integerLoopIterations:
          decoded['IntegerLoopIterations'] as int? ?? 50_000_000,
      floatingPointIterations:
          decoded['FloatingPointIterations'] as int? ?? 20_000_000,
      methodCallIterations:
          decoded['MethodCallIterations'] as int? ?? 30_000_000,
      arrayElementCount: decoded['ArrayElementCount'] as int? ?? 2_000_000,
      spanElementCount: decoded['SpanElementCount'] as int? ?? 512,
      spanOuterIterations: decoded['SpanOuterIterations'] as int? ?? 200_000,
      unsafeElementCount: decoded['UnsafeElementCount'] as int? ?? 2_000_000,
    );
    settings.validate();
    return settings;
  }

  void validate() {
    void checkPositive(int value, String name) {
      if (value <= 0) {
        throw ArgumentError.value(value, name, 'must be positive');
      }
    }

    checkPositive(integerLoopIterations, 'IntegerLoopIterations');
    checkPositive(floatingPointIterations, 'FloatingPointIterations');
    checkPositive(methodCallIterations, 'MethodCallIterations');
    checkPositive(arrayElementCount, 'ArrayElementCount');
    checkPositive(spanElementCount, 'SpanElementCount');
    checkPositive(spanOuterIterations, 'SpanOuterIterations');
    checkPositive(unsafeElementCount, 'UnsafeElementCount');
  }
}
