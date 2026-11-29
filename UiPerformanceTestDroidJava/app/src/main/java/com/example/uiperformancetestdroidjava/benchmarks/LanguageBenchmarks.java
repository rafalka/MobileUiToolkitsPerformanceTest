package com.example.uiperformancetestdroidjava.benchmarks;

import android.content.Context;

import com.example.uiperformancetestdroidjava.Extensions;

import java.io.IOException;

/**
 * JVM language-level microbenchmarks. Workload sizes come from LanguageBenchmarks.json.
 */
public final class LanguageBenchmarks {
    private static final Object LOAD_LOCK = new Object();
    private static LanguageBenchmarkSettings settings;

    private LanguageBenchmarks() {
    }

    public static LanguageBenchmarkSettings getSettings() {
        if (settings == null) {
            throw new IllegalStateException(
                    LanguageBenchmarkSettings.ASSET_FILE_NAME + " has not been loaded. Call ensureSettings first.");
        }
        return settings;
    }

    public static void ensureSettings(Context context) throws IOException {
        if (settings != null) {
            return;
        }
        synchronized (LOAD_LOCK) {
            if (settings != null) {
                return;
            }
            String json = Extensions.loadTextAsset(context, LanguageBenchmarkSettings.ASSET_FILE_NAME);
            settings = LanguageBenchmarkSettings.fromJson(json);
            Extensions.logPerf(Extensions.LINE_PREFIX + " Loaded " + LanguageBenchmarkSettings.ASSET_FILE_NAME);
        }
    }

    public static void integerForLoop() {
        int iterations = getSettings().integerLoopIterations;
        int sum = 0;
        for (int i = 0; i < iterations; i++) {
            sum += i;
        }
        BenchmarkSink.consume(sum);
    }

    public static void floatingPointOps() {
        int iterations = getSettings().floatingPointIterations;
        double acc = 1.0;
        for (int i = 1; i <= iterations; i++) {
            acc = acc * 1.0000001 + i * 0.0000001;
            acc /= 1.00000005;
        }
        BenchmarkSink.consume(acc);
    }

    public static void directMethodCalls() {
        int iterations = getSettings().methodCallIterations;
        int sum = 0;
        for (int i = 0; i < iterations; i++) {
            sum += nonInlineAdd(sum, 1);
        }
        BenchmarkSink.consume(sum);
    }

    public static void virtualMethodCalls() {
        int iterations = getSettings().methodCallIterations;
        IAdder adder = new Adder();
        int sum = 0;
        for (int i = 0; i < iterations; i++) {
            sum = adder.add(sum, 1);
        }
        BenchmarkSink.consume(sum);
    }

    public static void arrayFillAndSum() {
        int count = getSettings().arrayElementCount;
        int[] data = new int[count];
        for (int i = 0; i < data.length; i++) {
            data[i] = i;
        }

        int sum = 0;
        for (int i = 0; i < data.length; i++) {
            sum += data[i];
        }

        BenchmarkSink.consume(sum);
        BenchmarkSink.consume(data);
    }

    /** Reuses one heap buffer across outer iterations (same algorithm on every framework). */
    public static void bufferReuseOps() {
        int outerIterations = getSettings().spanOuterIterations;
        int elementCount = getSettings().spanElementCount;
        int[] buffer = new int[elementCount];
        int total = 0;
        for (int outer = 0; outer < outerIterations; outer++) {
            for (int i = 0; i < buffer.length; i++) {
                buffer[i] = i + outer;
            }

            int sum = 0;
            for (int value : buffer) {
                sum += value;
            }
            total ^= sum;
        }
        BenchmarkSink.consume(total);
        BenchmarkSink.consume(buffer);
    }

    /** Element-wise fill, copy, and sum of two heap int[] buffers (same algorithm everywhere). */
    public static void memoryFillAndCopy() {
        int count = getSettings().unsafeElementCount;
        int[] source = new int[count];
        int[] destination = new int[count];

        for (int i = 0; i < count; i++) {
            source[i] = i;
        }
        for (int i = 0; i < count; i++) {
            destination[i] = source[i];
        }

        int sum = 0;
        for (int i = 0; i < count; i++) {
            sum += destination[i];
        }
        BenchmarkSink.consume(sum);
        BenchmarkSink.consume(destination);
    }

    private static int nonInlineAdd(int a, int b) {
        return a + b;
    }

    private interface IAdder {
        int add(int a, int b);
    }

    private static final class Adder implements IAdder {
        @Override
        public int add(int a, int b) {
            return a + b;
        }
    }
}
