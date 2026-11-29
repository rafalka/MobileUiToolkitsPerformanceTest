package com.example.uiperformancetestdroid.benchmarks

import android.content.Context
import com.example.uiperformancetestdroid.utils.Extensions
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock

/**
 * JVM language-level microbenchmarks that avoid collection types such as [ArrayList].
 * Workload sizes come from repository-root [LanguageBenchmarkSettings.ASSET_FILE_NAME].
 */
object LanguageBenchmarks {
    private val loadGate = Mutex()
    private var settings: LanguageBenchmarkSettings? = null

    val currentSettings: LanguageBenchmarkSettings
        get() = settings ?: throw IllegalStateException(
            "${LanguageBenchmarkSettings.ASSET_FILE_NAME} has not been loaded. Call ensureSettings first."
        )

    suspend fun ensureSettings(context: Context) {
        if (settings != null) {
            return
        }

        loadGate.withLock {
            if (settings != null) {
                return
            }

            val json = Extensions.loadAssetText(context, LanguageBenchmarkSettings.ASSET_FILE_NAME)
            settings = LanguageBenchmarkSettings.fromJson(json)
            Extensions.logPerf(
                "${Extensions.LINE_PREFIX} Loaded ${LanguageBenchmarkSettings.ASSET_FILE_NAME}"
            )
        }
    }

    fun integerForLoop() {
        val iterations = currentSettings.integerLoopIterations
        var sum = 0
        for (i in 0 until iterations) {
            sum += i
        }
        BenchmarkSink.consume(sum)
    }

    fun floatingPointOps() {
        val iterations = currentSettings.floatingPointIterations
        var acc = 1.0
        for (i in 1..iterations) {
            acc = acc * 1.0000001 + i * 0.0000001
            acc /= 1.00000005
        }
        BenchmarkSink.consume(acc)
    }

    fun directMethodCalls() {
        val iterations = currentSettings.methodCallIterations
        var sum = 0
        for (i in 0 until iterations) {
            sum = nonInlineAdd(sum, 1)
        }
        BenchmarkSink.consume(sum)
    }

    fun virtualMethodCalls() {
        val iterations = currentSettings.methodCallIterations
        val adder: IAdder = Adder()
        var sum = 0
        for (i in 0 until iterations) {
            sum = adder.add(sum, 1)
        }
        BenchmarkSink.consume(sum)
    }

    fun arrayFillAndSum() {
        val count = currentSettings.arrayElementCount
        val data = IntArray(count)
        for (i in data.indices) {
            data[i] = i
        }

        var sum = 0
        for (value in data) {
            sum += value
        }

        BenchmarkSink.consume(sum)
        BenchmarkSink.consume(data)
    }

    fun bufferReuseOps() {
        val outerIterations = currentSettings.spanOuterIterations
        val elementCount = currentSettings.spanElementCount
        val buffer = IntArray(elementCount)
        var total = 0
        for (outer in 0 until outerIterations) {
            for (i in buffer.indices) {
                buffer[i] = i + outer
            }

            var sum = 0
            for (value in buffer) {
                sum += value
            }
            total = total xor sum
        }

        BenchmarkSink.consume(total)
        BenchmarkSink.consume(buffer)
    }

    fun memoryFillAndCopy() {
        val count = currentSettings.unsafeElementCount
        val source = IntArray(count)
        val destination = IntArray(count)

        for (i in 0 until count) {
            source[i] = i
        }

        for (i in 0 until count) {
            destination[i] = source[i]
        }

        var sum = 0
        for (i in 0 until count) {
            sum += destination[i]
        }
        BenchmarkSink.consume(sum)
        BenchmarkSink.consume(destination)
    }

    private fun nonInlineAdd(a: Int, b: Int): Int = addUncached(a, b)

    private fun addUncached(a: Int, b: Int): Int = a + b

    private interface IAdder {
        fun add(a: Int, b: Int): Int
    }

    private class Adder : IAdder {
        override fun add(a: Int, b: Int): Int = addUncached(a, b)
    }
}
