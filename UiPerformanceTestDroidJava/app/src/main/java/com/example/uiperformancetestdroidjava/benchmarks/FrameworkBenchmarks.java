package com.example.uiperformancetestdroidjava.benchmarks;

import android.content.Context;

import com.example.uiperformancetestdroidjava.Extensions;
import com.example.uiperformancetestdroidjava.models.LocationsScheduleVm;
import com.google.gson.Gson;
import com.google.gson.reflect.TypeToken;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.lang.reflect.Type;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Locale;
import java.util.UUID;

/**
 * JVM / Android framework microbenchmarks covering collections, strings, allocation volume,
 * file I/O, and JSON deserialization of LocationSchedules.json.
 */
public final class FrameworkBenchmarks {
    public static final int COLLECTION_ELEMENT_COUNT = 2_000_000;
    public static final int DICTIONARY_ENTRY_COUNT = 500_000;
    public static final int STRING_CONCAT_ITERATIONS = 10_000;
    public static final int ALLOCATION_OBJECT_COUNT = 500_000;
    public static final int FILE_PAYLOAD_BYTES = 2 * 1024 * 1024;

    private FrameworkBenchmarks() {
    }

    public static void listAddAndEnumerate() {
        ArrayList<Integer> list = new ArrayList<>(COLLECTION_ELEMENT_COUNT);
        for (int i = 0; i < COLLECTION_ELEMENT_COUNT; i++) {
            list.add(i);
        }

        int sum = 0;
        for (int value : list) {
            sum += value;
        }

        BenchmarkSink.consume(sum);
        BenchmarkSink.consume(list);
    }

    public static void arrayResizeAndCopy() {
        int[] source = new int[0];
        for (int i = 0; i < COLLECTION_ELEMENT_COUNT; i++) {
            if (i == source.length) {
                int newLength = Math.max(4, source.length * 2);
                int[] resized = new int[newLength];
                System.arraycopy(source, 0, resized, 0, source.length);
                source = resized;
            }
            source[i] = i;
        }

        int[] trimmed = new int[COLLECTION_ELEMENT_COUNT];
        System.arraycopy(source, 0, trimmed, 0, COLLECTION_ELEMENT_COUNT);
        source = trimmed;

        int[] destination = new int[COLLECTION_ELEMENT_COUNT];
        System.arraycopy(source, 0, destination, 0, COLLECTION_ELEMENT_COUNT);

        int sum = 0;
        for (int value : destination) {
            sum += value;
        }

        BenchmarkSink.consume(sum);
        BenchmarkSink.consume(destination);
    }

    public static void dictionaryInsertAndLookup() {
        HashMap<Integer, Integer> map = new HashMap<>(DICTIONARY_ENTRY_COUNT);
        for (int i = 0; i < DICTIONARY_ENTRY_COUNT; i++) {
            map.put(i, i * 3);
        }

        int sum = 0;
        for (int i = 0; i < DICTIONARY_ENTRY_COUNT; i++) {
            Integer value = map.get(i);
            if (value != null) {
                sum += value;
            }
        }

        BenchmarkSink.consume(sum);
        BenchmarkSink.consume(map);
    }

    public static void stringConcatVsBuilder() {
        Extensions.logExecutionTime(FrameworkBenchmarks::naiveStringConcat, "Naive string concatenation");
        Extensions.logExecutionTime(FrameworkBenchmarks::stringBuilderAppend, "StringBuilder append");
    }

    public static void naiveStringConcat() {
        String text = "";
        for (int i = 0; i < STRING_CONCAT_ITERATIONS; i++) {
            text += "x";
        }
        BenchmarkSink.consume(text.length());
        BenchmarkSink.consume(text);
    }

    public static void stringBuilderAppend() {
        StringBuilder builder = new StringBuilder(STRING_CONCAT_ITERATIONS);
        for (int i = 0; i < STRING_CONCAT_ITERATIONS; i++) {
            builder.append('x');
        }
        String text = builder.toString();
        BenchmarkSink.consume(text.length());
        BenchmarkSink.consume(text);
    }

    public static void managedAllocationPressure() {
        Runtime runtime = Runtime.getRuntime();
        System.gc();
        long beforeBytes = runtime.totalMemory() - runtime.freeMemory();

        Object[] holders = new Object[ALLOCATION_OBJECT_COUNT];
        for (int i = 0; i < ALLOCATION_OBJECT_COUNT; i++) {
            holders[i] = new AllocationPayload(i, i * 2L, Integer.toString(i));
        }

        long afterBytes = runtime.totalMemory() - runtime.freeMemory();
        long allocatedApprox = Math.max(0, afterBytes - beforeBytes);
        Extensions.logPerf(String.format(Locale.US,
                "%s Approx allocated: %,d bytes",
                Extensions.LINE_PREFIX, allocatedApprox));

        int checksum = 0;
        for (Object holder : holders) {
            checksum += ((AllocationPayload) holder).id;
        }
        BenchmarkSink.consume(checksum);
        BenchmarkSink.consume(holders);
    }

    public static void fileWriteAndRead(Context context) throws IOException {
        File file = new File(context.getCacheDir(), "uiperf-bench-" + UUID.randomUUID().toString().replace("-", "") + ".bin");
        byte[] payload = new byte[FILE_PAYLOAD_BYTES];
        for (int i = 0; i < payload.length; i++) {
            payload[i] = (byte) (i & 0xFF);
        }

        try {
            Extensions.logExecutionTime(() -> writeBytes(file, payload), "File write (bytes)");

            byte[] roundTrip = Extensions.logExecutionTime(
                    () -> readBytes(file),
                    "File read (bytes)");

            if (roundTrip.length != payload.length) {
                throw new IllegalStateException("File round-trip length mismatch.");
            }

            BenchmarkSink.consume(roundTrip.length);
            BenchmarkSink.consume(roundTrip);
        } finally {
            if (file.exists() && !file.delete()) {
                Extensions.logPerf(Extensions.LINE_PREFIX + " Failed to delete temp file: " + file.getName());
            }
        }
    }

    public static void jsonDeserializeLocationSchedules(Context context) throws IOException {
        String json = Extensions.logExecutionTime(
                () -> {
                    try {
                        return Extensions.loadTextAsset(context, "LocationSchedules.json");
                    } catch (IOException e) {
                        throw new RuntimeException(e);
                    }
                },
                "Load LocationSchedules.json asset");

        Type listType = new TypeToken<List<LocationsScheduleVm>>() {}.getType();
        List<LocationsScheduleVm> schedules = Extensions.logExecutionTime(
                () -> new Gson().fromJson(json, listType),
                "Deserialize LocationSchedules.json");

        if (schedules == null) {
            throw new IllegalStateException("Deserialization returned null.");
        }

        int employeeCount = 0;
        for (LocationsScheduleVm schedule : schedules) {
            employeeCount += schedule.getEmployeeSchedules().size();
        }

        Extensions.logPerf(String.format(Locale.US,
                "%s Stores: %,d; Employees: %,d; JSON chars: %,d",
                Extensions.LINE_PREFIX, schedules.size(), employeeCount, json.length()));

        BenchmarkSink.consume(schedules.size());
        BenchmarkSink.consume(schedules);
    }

    private static void writeBytes(File file, byte[] payload) {
        try (FileOutputStream outputStream = new FileOutputStream(file)) {
            outputStream.write(payload);
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
    }

    private static byte[] readBytes(File file) {
        byte[] data = new byte[(int) file.length()];
        try (FileInputStream inputStream = new FileInputStream(file)) {
            int offset = 0;
            while (offset < data.length) {
                int read = inputStream.read(data, offset, data.length - offset);
                if (read < 0) {
                    throw new IllegalStateException("Unexpected end of file.");
                }
                offset += read;
            }
        } catch (IOException e) {
            throw new RuntimeException(e);
        }
        return data;
    }

    private static final class AllocationPayload {
        final int id;
        final long value;
        final String label;

        AllocationPayload(int id, long value, String label) {
            this.id = id;
            this.value = value;
            this.label = label;
        }
    }
}
