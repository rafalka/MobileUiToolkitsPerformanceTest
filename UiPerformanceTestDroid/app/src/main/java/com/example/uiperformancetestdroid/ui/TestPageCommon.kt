package com.example.uiperformancetestdroid.ui

import android.os.Handler
import android.os.Looper
import android.view.Choreographer
import androidx.activity.compose.BackHandler
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.example.uiperformancetestdroid.utils.Extensions
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.launch
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withTimeoutOrNull
import kotlin.coroutines.resume

data class TestSpec(
    val title: String,
    val description: String,
    val testAction: suspend () -> Unit,
    val prepareAction: (suspend () -> Unit)? = null,
    val finalizeAction: (suspend () -> Unit)? = null
)

private const val RUN_ALL_TITLE = "Run All"

/** How long a UI test waits for its generated content to be drawn before giving up. */
private const val FIRST_DRAW_TIMEOUT_MS = 10_000L

private val mainHandler = Handler(Looper.getMainLooper())

private suspend fun awaitNextFrame() {
    suspendCancellableCoroutine { continuation ->
        Choreographer.getInstance().postFrameCallback {
            if (continuation.isActive) {
                continuation.resume(Unit)
            }
        }
    }
}

/**
 * Waits until the next frame has been fully processed (composition, measure, layout and draw):
 * a message posted from a frame callback runs after that frame's traversal.
 */
private suspend fun awaitFrameCompleted() {
    suspendCancellableCoroutine { continuation ->
        Choreographer.getInstance().postFrameCallback {
            mainHandler.post {
                if (continuation.isActive) {
                    continuation.resume(Unit)
                }
            }
        }
    }
}

/**
 * Reports the end of the first draw of generated test UI, so UI tests stop their clock at the same
 * point as the Java/MAUI apps: after the frame that measures, lays out and draws the new content.
 *
 * Compose composes, measures and draws in a later Choreographer frame than the state change that
 * requests it, so a plain frame callback can fire before any of that work has happened.
 */
internal object FirstDrawSignal {
    private var pending: CompletableDeferred<Long>? = null

    /** Signal armed for the test that is about to run, or `null`. Captured by [reportFirstDraw]. */
    val current: CompletableDeferred<Long>? get() = pending

    fun arm(): CompletableDeferred<Long> = CompletableDeferred<Long>().also { pending = it }

    fun disarm() {
        pending = null
    }

    /** Completes [signal] once the traversal that is drawing it has finished. */
    fun onDrawn(signal: CompletableDeferred<Long>?) {
        if (signal == null || signal !== pending) {
            return
        }
        pending = null
        // Runs right after this frame's traversal, like the Java app's Handler.post after addView.
        mainHandler.post { signal.complete(System.currentTimeMillis()) }
    }
}

/**
 * Marks the root of generated test UI. Its first draw completes the [FirstDrawSignal] armed when the
 * content was composed; content composed for an earlier run never completes a later run's signal.
 */
@Composable
internal fun Modifier.reportFirstDraw(): Modifier {
    val signal = remember { FirstDrawSignal.current }
    return this.drawWithContent {
        drawContent()
        FirstDrawSignal.onDrawn(signal)
    }
}

@Composable
internal fun TestPageShell(
    tests: List<TestSpec>,
    onClose: () -> Unit,
    reportUiRenderingSplit: Boolean,
    clearPreviousTestUi: () -> Unit = {},
    buttonsContent: @Composable ColumnScope.(
        lastExecutionTimes: Map<String, String>,
        isRunning: Boolean,
        onTestClick: (TestSpec) -> Unit
    ) -> Unit,
    bodyContent: (@Composable ColumnScope.() -> Unit)?,
) {
    var outputText by remember { mutableStateOf("") }
    var details by remember { mutableStateOf("") }
    var showDetails by remember { mutableStateOf(false) }
    var lastExecutionTimes by remember { mutableStateOf<Map<String, String>>(emptyMap()) }
    var executionStats by remember { mutableStateOf<Map<String, Pair<Long, Int>>>(emptyMap()) }
    var isRunning by remember { mutableStateOf(false) }
    val scope = rememberCoroutineScope()

    suspend fun runSingleTest(test: TestSpec) {
        test.prepareAction?.invoke()

        // Drop previous generated UI, then GC, before timing the next run.
        clearPreviousTestUi()
        if (reportUiRenderingSplit) {
            // Compose removes the old content only when it next recomposes: let that happen now instead
            // of inside the timed frame (other apps remove the old UI synchronously).
            awaitFrameCompleted()
            awaitFrameCompleted()
        }
        collectGarbageBeforeTest()

        val firstDraw = if (reportUiRenderingSplit) FirstDrawSignal.arm() else null
        val startTime = System.currentTimeMillis()
        try {
            test.testAction()
        } catch (e: Exception) {
            Extensions.logPerf("${Extensions.LINE_PREFIX}EXCEPTION: ${e.message}")
            e.printStackTrace()
        }
        val prePaintTime = System.currentTimeMillis() - startTime

        val endTime = if (firstDraw != null) {
            withTimeoutOrNull(FIRST_DRAW_TIMEOUT_MS) { firstDraw.await() } ?: run {
                FirstDrawSignal.disarm()
                Extensions.logPerf("${Extensions.LINE_PREFIX}Generated UI was not drawn within ${FIRST_DRAW_TIMEOUT_MS / 1000}s")
                System.currentTimeMillis()
            }
        } else {
            awaitNextFrame()
            System.currentTimeMillis()
        }

        val totalTime = endTime - startTime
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
        outputText = "Test completed in ${totalTime}ms"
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
        Extensions.beginCapture()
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
                details = Extensions.endCapture()
                isRunning = false
            }
        }
    }

    // No Close button (it took space from the test area): system back returns to the main page.
    BackHandler(onBack = onClose)

    Column(
        modifier = Modifier.fillMaxSize()
    ) {
        buttonsContent(lastExecutionTimes, isRunning, ::onTestClick)

        bodyContent?.invoke(this)

        // One-line summary; every log line of the last test is under "Details…".
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .height(SUMMARY_ROW_HEIGHT)
                .padding(horizontal = 8.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Text(
                text = outputText,
                modifier = Modifier.weight(1f),
                style = MaterialTheme.typography.bodySmall,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            TextButton(onClick = { showDetails = true }) {
                Text("Details…")
            }
        }
    }

    if (showDetails) {
        val lines = Extensions.detailLines(details)
        AlertDialog(
            onDismissRequest = { showDetails = false },
            confirmButton = {
                TextButton(onClick = { showDetails = false }) { Text("Close") }
            },
            title = { Text("Details") },
            text = {
                Text(
                    text = if (lines.isEmpty()) "No test has run yet." else lines.joinToString("\n"),
                    modifier = Modifier.verticalScroll(rememberScrollState()),
                    style = MaterialTheme.typography.bodySmall
                )
            }
        )
    }
}

/** Height of the test buttons row, the same in every app of the suite. */
internal val BUTTONS_ROW_HEIGHT = 88.dp

/** Height of the one-line summary row, the same in every app of the suite. */
internal val SUMMARY_ROW_HEIGHT = 48.dp

/** Forces a GC cycle after UI clear so prior allocations do not inflate the next timed run. */
private fun collectGarbageBeforeTest() {
    System.gc()
    System.runFinalization()
    System.gc()
}

/** Formats last and average durations shown under/beside each test launcher. */
private fun formatExecutionTimes(lastMilliseconds: Long, averageMilliseconds: Long): String =
    "last: $lastMilliseconds ms, avg: $averageMilliseconds ms"
