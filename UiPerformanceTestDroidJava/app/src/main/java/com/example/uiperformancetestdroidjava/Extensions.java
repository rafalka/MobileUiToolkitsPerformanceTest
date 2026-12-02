package com.example.uiperformancetestdroidjava;

import android.content.Context;
import android.view.View;

import androidx.core.graphics.Insets;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowInsetsCompat;
import android.util.Log;

import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;

public class Extensions {
    public static final char LINE_CHAR = '\u25ac';
    public static final String SHORT_LINE = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac";
    public static final String LONG_LINE = "\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac\u25ac";
    public static final String LINE_PREFIX = "\u2588 ";

    /** Logcat tag used for performance events (parsed by parse-perf-logcat.py). */
    public static final String PERFORMANCE_TAG = "Performance";

    /**
     * Writes a performance log line under {@link #PERFORMANCE_TAG}.
     *
     * @param message The message to log.
     */
    public static void logPerf(String message) {
        Log.d(PERFORMANCE_TAG, message);
        synchronized (Extensions.class) {
            if (capture != null) {
                capture.append(message).append('\n');
            }
        }
    }

    /** Log text of the running test, shown by the page's "Details…" button; null when not capturing. */
    private static StringBuilder capture;

    /** Starts copying log output into a fresh buffer (one test run). */
    public static synchronized void beginCapture() {
        capture = new StringBuilder();
    }

    /** Stops copying log output and returns what was captured. */
    public static synchronized String endCapture() {
        String text = capture == null ? "" : capture.toString();
        capture = null;
        return text;
    }

    /** Log lines of a captured run without the decorative separators and prefixes. */
    public static String detailText(String captured) {
        StringBuilder result = new StringBuilder();
        for (String line : captured.split("\n")) {
            String text = line.trim();
            if (text.isEmpty() || text.replace(String.valueOf(LINE_CHAR), "").isEmpty()) {
                continue;
            }
            if (text.startsWith(LINE_PREFIX)) {
                text = text.substring(LINE_PREFIX.length()).trim();
            }
            if (result.length() > 0) {
                result.append('\n');
            }
            result.append(text);
        }
        return result.toString();
    }

    /**
     * Loads a text asset from the app's assets folder.
     * 
     * @param context The application context
     * @param name The name of the asset file
     * @return The contents of the file as a string
     * @throws IOException If the file cannot be read
     */
    public static String loadTextAsset(Context context, String name) throws IOException {
        InputStream inputStream = context.getAssets().open(name);
        BufferedReader reader = new BufferedReader(new InputStreamReader(inputStream));
        StringBuilder stringBuilder = new StringBuilder();
        String line;
        while ((line = reader.readLine()) != null) {
            stringBuilder.append(line).append("\n");
        }
        reader.close();
        inputStream.close();
        return stringBuilder.toString();
    }

    /**
     * Logs the execution time of an action to the console.
     * 
     * @param action The action to execute
     * @param name The name of the action for logging
     */
    public static void logExecutionTime(Runnable action, String name) {
        logPerf(LONG_LINE + "\n" + LINE_PREFIX + " Executing \"" + name + "\"...");
        long startTime = System.currentTimeMillis();
        try {
            action.run();
        } finally {
            long elapsed = System.currentTimeMillis() - startTime;
            logPerf(SHORT_LINE + "\n" + LINE_PREFIX + " \"" + name + "\" execution completed in " + elapsed + " ms\n" + LONG_LINE);
        }
    }

    /**
     * Logs the execution time of a function to the console and returns the result.
     * 
     * @param action The function to execute
     * @param name The name of the function for logging
     * @return The result of the function
     */
    public static <T> T logExecutionTime(java.util.function.Supplier<T> action, String name) {
        logPerf(LONG_LINE + "\n" + LINE_PREFIX + " Executing \"" + name + "\"...");
        long startTime = System.currentTimeMillis();
        try {
            return action.get();
        } finally {
            long elapsed = System.currentTimeMillis() - startTime;
            logPerf(SHORT_LINE + "\n" + LINE_PREFIX + " \"" + name + "\" execution completed in " + elapsed + " ms\n" + LONG_LINE);
        }
    }

    /**
     * Pads {@code root} so it stays clear of the system bars and display cutout (the top inset the content
     * receives also covers the action bar). Apps targeting SDK 35+ are always drawn edge-to-edge, so
     * without this the content starts under the action bar.
     */
    public static void applySystemBarInsets(View root) {
        ViewCompat.setOnApplyWindowInsetsListener(root, (view, windowInsets) -> {
            Insets bars = windowInsets.getInsets(
                    WindowInsetsCompat.Type.systemBars() | WindowInsetsCompat.Type.displayCutout());
            view.setPadding(bars.left, bars.top, bars.right, bars.bottom);
            return WindowInsetsCompat.CONSUMED;
        });
    }
}

