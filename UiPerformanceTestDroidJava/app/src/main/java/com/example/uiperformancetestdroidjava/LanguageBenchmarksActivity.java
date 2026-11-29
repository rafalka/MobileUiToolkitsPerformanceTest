package com.example.uiperformancetestdroidjava;

import com.example.uiperformancetestdroidjava.benchmarks.LanguageBenchmarks;
import com.example.uiperformancetestdroidjava.benchmarks.LanguageBenchmarkSettings;

import java.io.IOException;
import java.util.ArrayList;
import java.util.Collection;
import java.util.Locale;

/**
 * Hosts JVM language microbenchmarks. Workload sizes are read from LanguageBenchmarks.json.
 */
public class LanguageBenchmarksActivity extends BenchmarkBaseActivity {
    public static final String PAGE_TITLE = "Language Benchmarks (JVM)";

    @Override
    protected String getPageTitle() {
        return PAGE_TITLE;
    }

    @Override
    protected Collection<TestSpec> getTests() {
        return new ArrayList<TestSpec>() {{
            add(new TestSpec(
                    "Run All",
                    "Runs every language microbenchmark (sizes from LanguageBenchmarks.json)",
                    () -> runAllChildTests("Run All"),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Integer Loop",
                    "Sum integers; iteration count from LanguageBenchmarks.json",
                    () -> integerLoop(),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Floating Point",
                    "Multiply/add/divide; iteration count from LanguageBenchmarks.json",
                    () -> floatingPoint(),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Direct Calls",
                    "Non-inlined static calls; count from LanguageBenchmarks.json",
                    () -> directCalls(),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Virtual Calls",
                    "Interface virtual calls; count from LanguageBenchmarks.json",
                    () -> virtualCalls(),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Array Memory",
                    "Fill and sum int[]; size from LanguageBenchmarks.json (no ArrayList)",
                    () -> arrayMemory(),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Buffer Reuse",
                    "Reuse one int[] across outer iterations; sizes from LanguageBenchmarks.json",
                    () -> bufferReuse(),
                    () -> ensureSettings()));
            add(new TestSpec(
                    "Memory Fill/Copy",
                    "Element-wise int[] fill and copy; size from LanguageBenchmarks.json",
                    () -> memoryFillCopy(),
                    () -> ensureSettings()));
        }};
    }

    private void ensureSettings() {
        try {
            LanguageBenchmarks.ensureSettings(this);
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    private void integerLoop() {
        int n = LanguageBenchmarks.getSettings().integerLoopIterations;
        Extensions.logExecutionTime(
                LanguageBenchmarks::integerForLoop,
                String.format(Locale.US, "Integer for-loop (%,d iterations)", n));
    }

    private void floatingPoint() {
        int n = LanguageBenchmarks.getSettings().floatingPointIterations;
        Extensions.logExecutionTime(
                LanguageBenchmarks::floatingPointOps,
                String.format(Locale.US, "Floating-point ops (%,d iterations)", n));
    }

    private void directCalls() {
        int n = LanguageBenchmarks.getSettings().methodCallIterations;
        Extensions.logExecutionTime(
                LanguageBenchmarks::directMethodCalls,
                String.format(Locale.US, "Direct method calls (%,d)", n));
    }

    private void virtualCalls() {
        int n = LanguageBenchmarks.getSettings().methodCallIterations;
        Extensions.logExecutionTime(
                LanguageBenchmarks::virtualMethodCalls,
                String.format(Locale.US, "Virtual method calls (%,d)", n));
    }

    private void arrayMemory() {
        int n = LanguageBenchmarks.getSettings().arrayElementCount;
        Extensions.logExecutionTime(
                LanguageBenchmarks::arrayFillAndSum,
                String.format(Locale.US, "Array fill and sum (%,d ints)", n));
    }

    private void bufferReuse() {
        LanguageBenchmarkSettings settings = LanguageBenchmarks.getSettings();
        Extensions.logExecutionTime(
                LanguageBenchmarks::bufferReuseOps,
                String.format(Locale.US, "Buffer reuse (%,d × %,d)",
                        settings.spanOuterIterations, settings.spanElementCount));
    }

    private void memoryFillCopy() {
        int n = LanguageBenchmarks.getSettings().unsafeElementCount;
        Extensions.logExecutionTime(
                LanguageBenchmarks::memoryFillAndCopy,
                String.format(Locale.US, "Memory fill and copy (%,d ints)", n));
    }
}
