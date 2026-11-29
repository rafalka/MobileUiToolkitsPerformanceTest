package com.example.uiperformancetestdroid.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.platform.LocalContext
import com.example.uiperformancetestdroid.benchmarks.FrameworkBenchmarks
import com.example.uiperformancetestdroid.utils.Extensions

@Composable
fun FrameworkBenchmarksScreen(onClose: () -> Unit) {
    val context = LocalContext.current

    val tests = remember(context) {
        listOf(
            TestSpec(
                title = "Run All",
                description = "Runs every framework microbenchmark in sequence",
                testAction = { }
            ),
            TestSpec(
                title = "List<>",
                description = "Add and enumerate ${"%,d".format(FrameworkBenchmarks.COLLECTION_ELEMENT_COUNT)} ints",
                testAction = {
                    Extensions.logExecutionTime("List add and enumerate") {
                        FrameworkBenchmarks.listAddAndEnumerate()
                    }
                }
            ),
            TestSpec(
                title = "Array Resize/Copy",
                description = "Grow and copy ${"%,d".format(FrameworkBenchmarks.COLLECTION_ELEMENT_COUNT)} ints",
                testAction = {
                    Extensions.logExecutionTime("Array resize and copy") {
                        FrameworkBenchmarks.arrayResizeAndCopy()
                    }
                }
            ),
            TestSpec(
                title = "Dictionary",
                description = "Insert and lookup ${"%,d".format(FrameworkBenchmarks.DICTIONARY_ENTRY_COUNT)} entries",
                testAction = {
                    Extensions.logExecutionTime("Dictionary insert and lookup") {
                        FrameworkBenchmarks.dictionaryInsertAndLookup()
                    }
                }
            ),
            TestSpec(
                title = "Strings",
                description = "Naive concatenation vs StringBuilder",
                testAction = {
                    FrameworkBenchmarks.stringConcatVsBuilder()
                }
            ),
            TestSpec(
                title = "Memory Allocation",
                description = "Allocate ${"%,d".format(FrameworkBenchmarks.ALLOCATION_OBJECT_COUNT)} objects; log approx bytes",
                testAction = {
                    Extensions.logExecutionTime("Managed allocation pressure") {
                        FrameworkBenchmarks.managedAllocationPressure()
                    }
                }
            ),
            TestSpec(
                title = "File I/O",
                description = "Write/read ${FrameworkBenchmarks.FILE_PAYLOAD_BYTES / (1024 * 1024)} MiB in cache directory",
                testAction = {
                    FrameworkBenchmarks.fileWriteAndRead(context)
                }
            ),
            TestSpec(
                title = "JSON LocationSchedules",
                description = "Load asset and deserialize LocationSchedules.json",
                testAction = {
                    FrameworkBenchmarks.jsonDeserializeLocationSchedules(context)
                }
            ),
        )
    }

    BenchmarkBasePage(
        tests = tests,
        onClose = onClose
    )
}
