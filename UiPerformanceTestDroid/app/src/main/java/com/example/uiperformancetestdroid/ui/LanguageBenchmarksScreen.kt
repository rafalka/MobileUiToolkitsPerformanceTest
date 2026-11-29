package com.example.uiperformancetestdroid.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.platform.LocalContext
import com.example.uiperformancetestdroid.benchmarks.LanguageBenchmarks
import com.example.uiperformancetestdroid.utils.Extensions

@Composable
fun LanguageBenchmarksScreen(onClose: () -> Unit) {
    val context = LocalContext.current

    val tests = remember {
        listOf(
            TestSpec(
                title = "Run All",
                description = "Runs every language microbenchmark (sizes from LanguageBenchmarks.json)",
                testAction = { },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Integer Loop",
                description = "Sum integers; iteration count from LanguageBenchmarks.json",
                testAction = {
                    val n = LanguageBenchmarks.currentSettings.integerLoopIterations
                    Extensions.logExecutionTime("Integer for-loop (${"%,d".format(n)} iterations)") {
                        LanguageBenchmarks.integerForLoop()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Floating Point",
                description = "Multiply/add/divide; iteration count from LanguageBenchmarks.json",
                testAction = {
                    val n = LanguageBenchmarks.currentSettings.floatingPointIterations
                    Extensions.logExecutionTime("Floating-point ops (${"%,d".format(n)} iterations)") {
                        LanguageBenchmarks.floatingPointOps()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Direct Calls",
                description = "Non-inlined static calls; count from LanguageBenchmarks.json",
                testAction = {
                    val n = LanguageBenchmarks.currentSettings.methodCallIterations
                    Extensions.logExecutionTime("Direct method calls (${"%,d".format(n)})") {
                        LanguageBenchmarks.directMethodCalls()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Virtual Calls",
                description = "Interface virtual calls; count from LanguageBenchmarks.json",
                testAction = {
                    val n = LanguageBenchmarks.currentSettings.methodCallIterations
                    Extensions.logExecutionTime("Virtual method calls (${"%,d".format(n)})") {
                        LanguageBenchmarks.virtualMethodCalls()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Array Memory",
                description = "Fill and sum IntArray; size from LanguageBenchmarks.json (no ArrayList)",
                testAction = {
                    val n = LanguageBenchmarks.currentSettings.arrayElementCount
                    Extensions.logExecutionTime("Array fill and sum (${"%,d".format(n)} ints)") {
                        LanguageBenchmarks.arrayFillAndSum()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Buffer Reuse",
                description = "Reuse one IntArray across outer iterations; sizes from LanguageBenchmarks.json",
                testAction = {
                    val settings = LanguageBenchmarks.currentSettings
                    Extensions.logExecutionTime(
                        "Buffer reuse (${"%,d".format(settings.spanOuterIterations)} × ${settings.spanElementCount})"
                    ) {
                        LanguageBenchmarks.bufferReuseOps()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
            TestSpec(
                title = "Memory Fill/Copy",
                description = "Element-wise IntArray fill and copy; size from LanguageBenchmarks.json",
                testAction = {
                    val n = LanguageBenchmarks.currentSettings.unsafeElementCount
                    Extensions.logExecutionTime("Memory fill and copy (${"%,d".format(n)} ints)") {
                        LanguageBenchmarks.memoryFillAndCopy()
                    }
                },
                prepareAction = { LanguageBenchmarks.ensureSettings(context) }
            ),
        )
    }

    BenchmarkBasePage(
        tests = tests,
        onClose = onClose
    )
}
