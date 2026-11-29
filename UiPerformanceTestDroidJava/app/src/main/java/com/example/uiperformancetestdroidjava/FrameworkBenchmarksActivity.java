package com.example.uiperformancetestdroidjava;

import com.example.uiperformancetestdroidjava.benchmarks.FrameworkBenchmarks;

import java.io.IOException;
import java.util.ArrayList;
import java.util.Collection;
import java.util.Locale;

/**
 * Hosts JVM / Android framework microbenchmarks (collections, strings, allocation, file I/O, JSON).
 */
public class FrameworkBenchmarksActivity extends BenchmarkBaseActivity {
    public static final String PAGE_TITLE = "Framework Benchmarks (JVM)";

    @Override
    protected String getPageTitle() {
        return PAGE_TITLE;
    }

    @Override
    protected Collection<TestSpec> getTests() {
        return new ArrayList<TestSpec>() {{
            add(new TestSpec(
                    "Run All",
                    "Runs every framework microbenchmark in sequence",
                    () -> runAllChildTests("Run All")));
            add(new TestSpec(
                    "List<>",
                    String.format(Locale.US, "Add and enumerate %,d ints",
                            FrameworkBenchmarks.COLLECTION_ELEMENT_COUNT),
                    () -> Extensions.logExecutionTime(
                            FrameworkBenchmarks::listAddAndEnumerate,
                            "List add and enumerate")));
            add(new TestSpec(
                    "Array Resize/Copy",
                    String.format(Locale.US, "Grow and copy %,d ints",
                            FrameworkBenchmarks.COLLECTION_ELEMENT_COUNT),
                    () -> Extensions.logExecutionTime(
                            FrameworkBenchmarks::arrayResizeAndCopy,
                            "Array resize and copy")));
            add(new TestSpec(
                    "Dictionary",
                    String.format(Locale.US, "Insert and lookup %,d entries",
                            FrameworkBenchmarks.DICTIONARY_ENTRY_COUNT),
                    () -> Extensions.logExecutionTime(
                            FrameworkBenchmarks::dictionaryInsertAndLookup,
                            "Dictionary insert and lookup")));
            add(new TestSpec(
                    "Strings",
                    "Naive concatenation vs StringBuilder",
                    FrameworkBenchmarks::stringConcatVsBuilder));
            add(new TestSpec(
                    "Memory Allocation",
                    String.format(Locale.US, "Allocate %,d objects; log approx bytes",
                            FrameworkBenchmarks.ALLOCATION_OBJECT_COUNT),
                    () -> Extensions.logExecutionTime(
                            FrameworkBenchmarks::managedAllocationPressure,
                            "Managed allocation pressure")));
            add(new TestSpec(
                    "File I/O",
                    String.format(Locale.US, "Write/read %d MiB in cache directory",
                            FrameworkBenchmarks.FILE_PAYLOAD_BYTES / (1024 * 1024)),
                    () -> fileIo()));
            add(new TestSpec(
                    "JSON LocationSchedules",
                    "Load asset and deserialize LocationSchedules.json",
                    () -> jsonLocationSchedules()));
        }};
    }

    private void fileIo() {
        try {
            FrameworkBenchmarks.fileWriteAndRead(this);
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    private void jsonLocationSchedules() {
        try {
            FrameworkBenchmarks.jsonDeserializeLocationSchedules(this);
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }
}
