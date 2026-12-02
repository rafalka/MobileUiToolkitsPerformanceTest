package com.example.uiperformancetestdroid.utils

import android.content.Context
import android.util.Log
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.IOException

object Extensions {
    const val LINE_CHAR = '\u25ac'
    const val SHORT_LINE = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac"
    const val LONG_LINE = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac"
    const val LINE_PREFIX = "\u2588 "

    /** Logcat tag used for performance events (parsed by parse-perf-logcat.py). */
    const val PERFORMANCE_TAG = "Performance"

    /**
     * Writes a performance log line under [PERFORMANCE_TAG].
     */
    fun logPerf(message: String) {
        Log.d(PERFORMANCE_TAG, message)
        synchronized(this) { capture?.append(message)?.append('\n') }
    }

    /** Log text of the running test, shown by the page's "Details…" button; null when not capturing. */
    private var capture: StringBuilder? = null

    /** Starts copying log output into a fresh buffer (one test run). */
    fun beginCapture() {
        synchronized(this) { capture = StringBuilder() }
    }

    /** Stops copying log output and returns what was captured. */
    fun endCapture(): String = synchronized(this) {
        val text = capture?.toString().orEmpty()
        capture = null
        text
    }

    /** Log lines of a captured run without the decorative separators and prefixes. */
    fun detailLines(captured: String): List<String> =
        captured.split('\n')
            .map { line ->
                var text = line.trim()
                if (text.isEmpty() || text.all { it == LINE_CHAR }) {
                    ""
                } else {
                    if (text.startsWith(LINE_PREFIX)) {
                        text = text.substring(LINE_PREFIX.length).trimStart()
                    }
                    text
                }
            }
            .filter { it.isNotEmpty() }

    suspend fun loadAssetText(context: Context, fileName: String): String {
        return withContext(Dispatchers.IO) {
            try {
                context.assets.open(fileName).bufferedReader().use { it.readText() }
            } catch (e: IOException) {
                Log.e("Extensions", "Error loading asset: $fileName", e)
                throw e
            }
        }
    }

    /**
     * Times [action] and logs duration under [PERFORMANCE_TAG].
     * Prefer this single generic overload so call sites that return a value are not
     * resolved to a discarding `() -> Unit` overload.
     */
    fun <T> logExecutionTime(name: String, action: () -> T): T {
        logPerf("$LONG_LINE\n$LINE_PREFIX Executing \"$name\"...")
        val startTime = System.currentTimeMillis()
        try {
            return action()
        } finally {
            val elapsed = System.currentTimeMillis() - startTime
            logPerf("$SHORT_LINE\n$LINE_PREFIX \"$name\" execution completed in $elapsed ms\n$LONG_LINE")
        }
    }

    suspend fun <T> logExecutionTimeAsync(name: String, action: suspend () -> T): T {
        logPerf("$LONG_LINE\n$LINE_PREFIX Executing \"$name\"...")
        val startTime = System.currentTimeMillis()
        try {
            return action()
        } finally {
            val elapsed = System.currentTimeMillis() - startTime
            logPerf("$SHORT_LINE\n$LINE_PREFIX \"$name\" execution completed in $elapsed ms\n$LONG_LINE")
        }
    }
}
