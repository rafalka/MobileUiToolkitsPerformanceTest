package com.example.uiperformancetestdroidjava.benchmarks;

import com.google.gson.Gson;

/**
 * Workload sizes for language microbenchmarks, loaded from LanguageBenchmarks.json.
 */
public final class LanguageBenchmarkSettings {
    public static final String ASSET_FILE_NAME = "LanguageBenchmarks.json";

    public int integerLoopIterations = 50_000_000;
    public int floatingPointIterations = 20_000_000;
    public int methodCallIterations = 30_000_000;
    public int arrayElementCount = 2_000_000;
    public int spanElementCount = 512;
    public int spanOuterIterations = 200_000;
    public int unsafeElementCount = 2_000_000;

    public static LanguageBenchmarkSettings fromJson(String json) {
        if (json == null || json.trim().isEmpty()) {
            throw new IllegalArgumentException("JSON payload is empty.");
        }
        LanguageBenchmarkSettings settings = new Gson().fromJson(json, LanguageBenchmarkSettings.class);
        if (settings == null) {
            throw new IllegalStateException("Failed to deserialize " + ASSET_FILE_NAME + ".");
        }
        settings.validate();
        return settings;
    }

    public void validate() {
        requirePositive(integerLoopIterations, "integerLoopIterations");
        requirePositive(floatingPointIterations, "floatingPointIterations");
        requirePositive(methodCallIterations, "methodCallIterations");
        requirePositive(arrayElementCount, "arrayElementCount");
        requirePositive(spanElementCount, "spanElementCount");
        requirePositive(spanOuterIterations, "spanOuterIterations");
        requirePositive(unsafeElementCount, "unsafeElementCount");
    }

    private static void requirePositive(int value, String name) {
        if (value <= 0) {
            throw new IllegalArgumentException(name + " must be positive.");
        }
    }
}
