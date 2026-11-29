package com.example.uiperformancetestdroid.ui

import android.view.Choreographer
import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.example.uiperformancetestdroid.utils.Extensions
import kotlinx.coroutines.launch
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlin.coroutines.resume

data class TestSpec(
    val title: String,
    val description: String,
    val testAction: suspend () -> Unit,
    val prepareAction: (suspend () -> Unit)? = null,
    val finalizeAction: (suspend () -> Unit)? = null
)

private const val RUN_ALL_TITLE = "Run All"

private suspend fun awaitNextFrame() {
    suspendCancellableCoroutine { continuation ->
        Choreographer.getInstance().postFrameCallback {
            if (continuation.isActive) {
                continuation.resume(Unit)
            }
        }
    }
}

@Composable
internal fun TestPageShell(
    tests: List<TestSpec>,
    onClose: () -> Unit,
    reportUiRenderingSplit: Boolean,
    maxOutputLines: Int,
    clearPreviousTestUi: () -> Unit = {},
    buttonsContent: @Composable ColumnScope.(
        lastExecutionTimes: Map<String, String>,
        isRunning: Boolean,
        onTestClick: (TestSpec) -> Unit
    ) -> Unit,
    bodyContent: (@Composable ColumnScope.() -> Unit)?,
) {
    var outputText by remember { mutableStateOf("") }
    var lastExecutionTimes by remember { mutableStateOf<Map<String, String>>(emptyMap()) }
    var executionStats by remember { mutableStateOf<Map<String, Pair<Long, Int>>>(emptyMap()) }
    var isRunning by remember { mutableStateOf(false) }
    val scope = rememberCoroutineScope()

    suspend fun runSingleTest(test: TestSpec) {
        test.prepareAction?.invoke()

        // Drop previous generated UI, then GC, before timing the next run.
        clearPreviousTestUi()
        collectGarbageBeforeTest()

        val startTime = System.currentTimeMillis()
        try {
            test.testAction()
        } catch (e: Exception) {
            Extensions.logPerf("${Extensions.LINE_PREFIX}EXCEPTION: ${e.message}")
            e.printStackTrace()
        }
        val prePaintTime = System.currentTimeMillis() - startTime

        awaitNextFrame()

        val totalTime = System.currentTimeMillis() - startTime
        val (sum, count) = executionStats[test.title] ?: (0L to 0)
        val newSum = sum + totalTime
        val newCount = count + 1
        val average = newSum / newCount
        executionStats = executionStats + (test.title to (newSum to newCount))
        lastExecutionTimes = lastExecutionTimes + (test.title to formatExecutionTimes(totalTime, average))

        val output = if (reportUiRenderingSplit) {
            "UI rendering: ${totalTime - prePaintTime}ms\n${Extensions.LINE_PREFIX}Test completed in ${totalTime}ms"
        } else {
            "Test completed in ${totalTime}ms"
        }
        outputText = appendOutputLine(outputText, output, maxOutputLines)
        Extensions.logPerf("${Extensions.LINE_PREFIX}$output\n${Extensions.LONG_LINE}")

        test.finalizeAction?.invoke()
    }

    suspend fun runAllChildTests() {
        for (test in tests) {
            if (test.title == RUN_ALL_TITLE) {
                continue
            }
            runSingleTest(test)
        }
    }

    fun onTestClick(test: TestSpec) {
        if (isRunning) {
            return
        }

        isRunning = true
        val output = "Starting test ${test.title}: ${test.description}"
        outputText = output
        Extensions.logPerf("${Extensions.LONG_LINE}\n${Extensions.LINE_PREFIX}$output")

        scope.launch {
            try {
                if (test.title == RUN_ALL_TITLE) {
                    test.prepareAction?.invoke()
                    runAllChildTests()
                } else {
                    runSingleTest(test)
                }
            } finally {
                isRunning = false
            }
        }
    }

    Column(
        modifier = Modifier.fillMaxSize()
    ) {
        buttonsContent(lastExecutionTimes, isRunning, ::onTestClick)

        HorizontalDivider()

        bodyContent?.invoke(this)

        Text(
            text = outputText,
            modifier = Modifier
                .fillMaxWidth()
                .padding(8.dp),
            style = MaterialTheme.typography.bodySmall
        )

        Button(
            onClick = onClose,
            modifier = Modifier
                .fillMaxWidth()
                .padding(8.dp)
        ) {
            Text("Close")
        }
    }
}

private fun appendOutputLine(current: String, line: String, maxLines: Int): String {
    val lines = if (current.isEmpty()) {
        mutableListOf<String>()
    } else {
        current.split('\n').toMutableList()
    }
    lines.add(line)
    if (lines.size > maxLines) {
        return lines.takeLast(maxLines).joinToString("\n")
    }
    return lines.joinToString("\n")
}

/** Forces a GC cycle after UI clear so prior allocations do not inflate the next timed run. */
private fun collectGarbageBeforeTest() {
    System.gc()
    System.runFinalization()
    System.gc()
}

/** Formats last and average durations shown under/beside each test launcher. */
private fun formatExecutionTimes(lastMilliseconds: Long, averageMilliseconds: Long): String =
    "last: $lastMilliseconds ms, avg: $averageMilliseconds ms"
