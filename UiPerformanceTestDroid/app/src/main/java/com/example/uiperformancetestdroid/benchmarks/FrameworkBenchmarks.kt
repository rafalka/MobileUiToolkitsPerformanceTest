package com.example.uiperformancetestdroid.benchmarks

import android.content.Context
import com.example.uiperformancetestdroid.data.LocationsScheduleVm
import com.example.uiperformancetestdroid.utils.Extensions
import com.google.gson.Gson
import com.google.gson.reflect.TypeToken
import java.io.File
import java.util.UUID

/**
 * JVM / Android framework microbenchmarks covering collections, strings, allocation volume,
 * file I/O, and JSON deserialization of the shared LocationSchedules.json asset.
 */
object FrameworkBenchmarks {
    const val COLLECTION_ELEMENT_COUNT = 2_000_000
    const val DICTIONARY_ENTRY_COUNT = 500_000
    const val STRING_CONCAT_ITERATIONS = 10_000
    const val ALLOCATION_OBJECT_COUNT = 500_000
    const val FILE_PAYLOAD_BYTES = 2 * 1024 * 1024

    fun listAddAndEnumerate() {
        val list = ArrayList<Int>(COLLECTION_ELEMENT_COUNT)
        for (i in 0 until COLLECTION_ELEMENT_COUNT) {
            list.add(i)
        }

        var sum = 0
        for (value in list) {
            sum += value
        }

        BenchmarkSink.consume(sum)
        BenchmarkSink.consume(list)
    }

    fun arrayResizeAndCopy() {
        var source = IntArray(0)
        for (i in 0 until COLLECTION_ELEMENT_COUNT) {
            if (i == source.size) {
                val newSize = maxOf(4, source.size * 2)
                source = source.copyOf(newSize)
            }
            source[i] = i
        }

        source = source.copyOf(COLLECTION_ELEMENT_COUNT)

        val destination = IntArray(COLLECTION_ELEMENT_COUNT)
        System.arraycopy(source, 0, destination, 0, COLLECTION_ELEMENT_COUNT)

        var sum = 0
        for (value in destination) {
            sum += value
        }

        BenchmarkSink.consume(sum)
        BenchmarkSink.consume(destination)
    }

    fun dictionaryInsertAndLookup() {
        val map = HashMap<Int, Int>(DICTIONARY_ENTRY_COUNT)
        for (i in 0 until DICTIONARY_ENTRY_COUNT) {
            map[i] = i * 3
        }

        var sum = 0
        for (i in 0 until DICTIONARY_ENTRY_COUNT) {
            sum += map.getValue(i)
        }

        BenchmarkSink.consume(sum)
        BenchmarkSink.consume(map)
    }

    fun stringConcatVsBuilder() {
        Extensions.logExecutionTime("Naive string concatenation") {
            naiveStringConcat()
        }
        Extensions.logExecutionTime("StringBuilder append") {
            stringBuilderAppend()
        }
    }

    fun naiveStringConcat() {
        var text = ""
        for (i in 0 until STRING_CONCAT_ITERATIONS) {
            text += "x"
        }
        BenchmarkSink.consume(text.length)
        BenchmarkSink.consume(text)
    }

    fun stringBuilderAppend() {
        val builder = StringBuilder(STRING_CONCAT_ITERATIONS)
        for (i in 0 until STRING_CONCAT_ITERATIONS) {
            builder.append('x')
        }
        val text = builder.toString()
        BenchmarkSink.consume(text.length)
        BenchmarkSink.consume(text)
    }

    fun managedAllocationPressure() {
        System.gc()

        val runtime = Runtime.getRuntime()
        val beforeBytes = runtime.totalMemory() - runtime.freeMemory()
        val beforeGen0Hint = runtime.totalMemory()

        val holders = arrayOfNulls<Any>(ALLOCATION_OBJECT_COUNT)
        for (i in holders.indices) {
            holders[i] = AllocationPayload(i, i * 2L, i.toString())
        }

        val afterBytes = runtime.totalMemory() - runtime.freeMemory()
        val allocatedApprox = maxOf(0, afterBytes - beforeBytes)
        Extensions.logPerf(
            "${Extensions.LINE_PREFIX} Approx allocated: ${"%,d".format(allocatedApprox)} bytes; " +
                "heap delta hint: ${"%,d".format(afterBytes - beforeGen0Hint)} bytes"
        )

        var checksum = 0
        for (holder in holders) {
            checksum += (holder as AllocationPayload).id
        }
        BenchmarkSink.consume(checksum)
        BenchmarkSink.consume(holders)
    }

    fun fileWriteAndRead(context: Context) {
        val path = File(context.cacheDir, "uiperf-bench-${UUID.randomUUID().toString().replace("-", "")}.bin")
        val payload = ByteArray(FILE_PAYLOAD_BYTES) { i -> (i and 0xFF).toByte() }

        try {
            Extensions.logExecutionTime("File.writeBytes") {
                path.writeBytes(payload)
            }

            val roundTrip = Extensions.logExecutionTime("File.readBytes") {
                path.readBytes()
            }

            check(roundTrip.size == payload.size) { "File round-trip length mismatch." }

            BenchmarkSink.consume(roundTrip.size)
            BenchmarkSink.consume(roundTrip)
        } finally {
            path.delete()
        }
    }

    suspend fun jsonDeserializeLocationSchedules(context: Context) {
        Extensions.logPerf(
            "${Extensions.LONG_LINE}\n${Extensions.LINE_PREFIX} Executing \"Load LocationSchedules.json asset\"..."
        )
        val loadStart = System.currentTimeMillis()
        val json = try {
            Extensions.loadAssetText(context, "LocationSchedules.json")
        } finally {
            val elapsed = System.currentTimeMillis() - loadStart
            Extensions.logPerf(
                "${Extensions.SHORT_LINE}\n${Extensions.LINE_PREFIX} \"Load LocationSchedules.json asset\" execution completed in $elapsed ms\n${Extensions.LONG_LINE}"
            )
        }

        val type = object : TypeToken<List<LocationsScheduleVm>>() {}.type
        val schedules = Extensions.logExecutionTime("Deserialize LocationSchedules.json") {
            Gson().fromJson<List<LocationsScheduleVm>>(json, type)
                ?: throw IllegalStateException("Deserialization returned null.")
        }

        val employeeCount = schedules.sumOf { it.EmployeeSchedules.size }
        Extensions.logPerf(
            "${Extensions.LINE_PREFIX} Stores: ${schedules.size}; " +
                "Employees: $employeeCount; JSON chars: ${"%,d".format(json.length)}"
        )

        BenchmarkSink.consume(schedules.size)
        BenchmarkSink.consume(schedules)
    }

    private data class AllocationPayload(val id: Int, val value: Long, val label: String)
}
