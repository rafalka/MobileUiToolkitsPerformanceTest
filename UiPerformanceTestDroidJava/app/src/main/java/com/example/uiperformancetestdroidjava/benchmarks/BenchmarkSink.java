package com.example.uiperformancetestdroidjava.benchmarks;

/**
 * Holds values produced by microbenchmarks so the JVM cannot eliminate the measured work
 * as dead code.
 */
public final class BenchmarkSink {
    public static volatile int intValue;
    public static double doubleValue;
    public static Object objectValue;

    private BenchmarkSink() {
    }

    public static void consume(int value) {
        intValue = value;
    }

    public static void consume(double value) {
        doubleValue = value;
        intValue = Double.hashCode(value);
    }

    public static void consume(Object value) {
        objectValue = value;
    }
}
