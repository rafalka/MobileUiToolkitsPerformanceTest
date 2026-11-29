/// Holds values produced by microbenchmarks so the VM cannot eliminate the measured work
/// as dead code.
class BenchmarkSink {
  BenchmarkSink._();

  static int intValue = 0;
  static double doubleValue = 0;
  static Object? objectValue;

  static void consume(int value) {
    intValue = value;
  }

  static void consumeDouble(double value) {
    doubleValue = value;
    intValue = value.hashCode;
  }

  static void consumeObject(Object? value) {
    objectValue = value;
  }
}
