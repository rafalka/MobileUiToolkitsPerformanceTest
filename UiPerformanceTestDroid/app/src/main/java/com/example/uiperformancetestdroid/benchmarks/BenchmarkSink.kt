package com.example.uiperformancetestdroid.benchmarks

/**
 * Holds values produced by microbenchmarks so the JVM cannot eliminate the measured work
 * as dead code.
 */
object BenchmarkSink {
    @JvmField
    @Volatile
    var intValue: Int = 0

    @JvmField
    var doubleValue: Double = 0.0

    @JvmField
    var objectValue: Any? = null

    fun consume(value: Int) {
        intValue = value
    }

    fun consume(value: Double) {
        doubleValue = value
        intValue = value.hashCode()
    }

    fun consume(value: Any?) {
        objectValue = value
    }
}
