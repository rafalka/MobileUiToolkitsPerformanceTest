package com.example.uiperformancetestdroidjava;

import android.graphics.Color;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.HorizontalScrollView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import androidx.appcompat.app.AppCompatActivity;

import java.util.Collection;
import java.util.HashMap;
import java.util.Map;

/**
 * Base activity for test pages: test buttons, an optional test area filling the rest of the page,
 * and a one-line summary with a Details button.
 * UI pages use a horizontal button strip with last-execution time below each button.
 */
public abstract class BaseActivity extends AppCompatActivity {
    public static final String PERFORMANCE_TAG = Extensions.PERFORMANCE_TAG;

    /** Height of the test buttons row, the same in every app of the suite. */
    protected static final int BUTTONS_ROW_HEIGHT_DP = 88;
    /** Height of the one-line summary row, the same in every app of the suite. */
    protected static final int SUMMARY_ROW_HEIGHT_DP = 48;

    protected LinearLayout testButtonsLayout;
    protected ScrollView contentContainer;
    protected TextView outputText;

    /** Log text of the last test run, shown by the "Details…" button. */
    private String lastDetails = "";

    /** True while a test runs; further taps are ignored so runs cannot overlap. */
    private boolean isRunning;

    protected final Map<String, TextView> lastExecutionLabels = new HashMap<>();
    private final Map<String, long[]> executionStats = new HashMap<>();

    protected abstract Collection<TestSpec> getTests();

    /** Title logged when navigating to this page from {@link MainActivity}. */
    protected abstract String getPageTitle();

    /** When true, completion logs include pre-paint vs UI rendering split. */
    protected boolean reportUiRenderingSplit() {
        return true;
    }

    protected int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }

    /**
     * UI pages stack the start button above the last-execution-time label.
     */
    protected View createTestLauncher(Button startButton, TextView lastExecutionLabel) {
        lastExecutionLabel.setGravity(Gravity.CENTER_HORIZONTAL);

        LinearLayout column = new LinearLayout(this);
        column.setOrientation(LinearLayout.VERTICAL);
        column.setGravity(Gravity.CENTER_HORIZONTAL);
        column.addView(startButton);
        column.addView(lastExecutionLabel);
        return column;
    }

    protected TextView createLastExecutionLabel() {
        TextView label = new TextView(this);
        label.setText("");
        label.setTextSize(11);
        label.setTextColor(Color.GRAY);
        label.setSingleLine(false);
        label.setMaxLines(2);
        label.setGravity(Gravity.CENTER_HORIZONTAL);
        return label;
    }

    /** Formats last and average durations shown under/beside each test launcher. */
    protected static String formatExecutionTimes(long lastMilliseconds, long averageMilliseconds) {
        return "last: " + lastMilliseconds + " ms, avg: " + averageMilliseconds + " ms";
    }

    protected LinearLayout.LayoutParams createLauncherLayoutParams() {
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.WRAP_CONTENT,
                LinearLayout.LayoutParams.WRAP_CONTENT);
        params.setMargins(0, 0, 16, 0);
        return params;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        View root = createLayout();
        setContentView(root);

        // Title bar like the other apps: page title and an Up (back) arrow.
        setTitle(getPageTitle());
        if (getSupportActionBar() != null) {
            getSupportActionBar().setDisplayHomeAsUpEnabled(true);
        }
        Extensions.applySystemBarInsets(root);

        testButtonsLayout = findViewById(R.id.testButtonsLayout);
        contentContainer = findViewById(R.id.contentContainer);
        outputText = findViewById(R.id.outputText);

        // No Close button (it took space from the test area): system back finishes the activity.
        Button detailsButton = findViewById(R.id.detailsButton);
        detailsButton.setOnClickListener(v -> showDetails());

        generateTestButtons();
    }

    @Override
    public boolean onSupportNavigateUp() {
        finish();
        return true;
    }

    protected View createLayout() {
        // Same layout in every app: 88dp test buttons, the test area filling the rest of the page,
        // and a 48dp one-line summary at the bottom.
        LinearLayout mainLayout = new LinearLayout(this);
        mainLayout.setOrientation(LinearLayout.VERTICAL);

        HorizontalScrollView buttonsScroll = new HorizontalScrollView(this);
        buttonsScroll.setHorizontalScrollBarEnabled(true);
        LinearLayout buttonsLayout = new LinearLayout(this);
        buttonsLayout.setOrientation(LinearLayout.HORIZONTAL);
        buttonsLayout.setId(R.id.testButtonsLayout);
        buttonsLayout.setPadding(16, 16, 16, 16);
        buttonsScroll.addView(buttonsLayout);
        mainLayout.addView(buttonsScroll, new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                dp(BUTTONS_ROW_HEIGHT_DP)));

        ScrollView contentScroll = new ScrollView(this);
        contentScroll.setId(R.id.contentContainer);
        contentScroll.setLayoutParams(new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                0,
                1.0f));
        contentScroll.addOnLayoutChangeListener(new View.OnLayoutChangeListener() {
            @Override
            public void onLayoutChange(View v, int l, int t, int r, int b, int ol, int ot, int or, int ob) {
                if (v.getWidth() <= 0 || v.getHeight() <= 0) {
                    return;
                }
                v.removeOnLayoutChangeListener(this);
                float density = getResources().getDisplayMetrics().density;
                Extensions.logPerf(Extensions.LINE_PREFIX + "Test area: "
                        + Math.round(v.getWidth() / density) + " x "
                        + Math.round(v.getHeight() / density) + " dp");
            }
        });
        mainLayout.addView(contentScroll);

        mainLayout.addView(createSummaryBar(8));

        return mainLayout;
    }

    /**
     * One-line summary of the current / last test, with a "Details…" button that shows every log
     * line of the last test in a dialog.
     */
    protected View createSummaryBar(int horizontalPaddingDp) {
        LinearLayout bar = new LinearLayout(this);
        bar.setOrientation(LinearLayout.HORIZONTAL);
        bar.setGravity(Gravity.CENTER_VERTICAL);
        bar.setPadding(dp(horizontalPaddingDp), 0, dp(horizontalPaddingDp), 0);
        bar.setLayoutParams(new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                dp(SUMMARY_ROW_HEIGHT_DP)));

        TextView output = new TextView(this);
        output.setId(R.id.outputText);
        output.setTextSize(12);
        output.setSingleLine(true);
        output.setEllipsize(android.text.TextUtils.TruncateAt.END);
        bar.addView(output, new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1.0f));

        Button details = new Button(this, null, android.R.attr.borderlessButtonStyle);
        details.setId(R.id.detailsButton);
        details.setText("Details…");
        details.setAllCaps(false);
        bar.addView(details, new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.WRAP_CONTENT,
                LinearLayout.LayoutParams.WRAP_CONTENT));
        return bar;
    }

    private void showDetails() {
        String text = Extensions.detailText(lastDetails);
        new androidx.appcompat.app.AlertDialog.Builder(this)
                .setTitle("Details")
                .setMessage(text.isEmpty() ? "No test has run yet." : text)
                .setPositiveButton("Close", null)
                .show();
    }

    protected void generateTestButtons() {
        lastExecutionLabels.clear();
        executionStats.clear();
        testButtonsLayout.removeAllViews();

        for (TestSpec test : getTests()) {
            Button button = new Button(this);
            button.setText(test.getTitle());
            button.setPadding(16, 8, 16, 8);
            button.setLayoutParams(new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.WRAP_CONTENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT));

            TextView lastExecutionLabel = createLastExecutionLabel();
            lastExecutionLabels.put(test.getTitle(), lastExecutionLabel);

            View launcher = createTestLauncher(button, lastExecutionLabel);
            launcher.setLayoutParams(createLauncherLayoutParams());

            button.setOnClickListener(v -> runTest(test));
            testButtonsLayout.addView(launcher);
        }
    }

    protected void runTest(TestSpec test) {
        // One run at a time: the log capture shown under "Details…" belongs to the current run.
        if (isRunning) {
            return;
        }
        isRunning = true;

        String output = "Starting test " + test.getTitle() + ": " + test.getDescription();
        Extensions.beginCapture();
        try {
            Extensions.logPerf(Extensions.LONG_LINE + "\n" + Extensions.LINE_PREFIX + output);
            outputText.setText(output);

            if (test.getPrepareAction() != null) {
                test.getPrepareAction().run();
            }

            // Drop previous generated UI, then GC, before timing the next run.
            clearPreviousTestUi();
            collectGarbageBeforeTest();
        } catch (RuntimeException e) {
            // Prepare failed: report it instead of timing anything.
            finishRun(e);
            return;
        }

        new Handler(Looper.getMainLooper()).post(() -> startTest(test));
    }

    /** Ends the current run: stops the log capture and accepts the next test tap. */
    private void finishRun(RuntimeException failure) {
        if (failure != null) {
            Extensions.logPerf(Extensions.LINE_PREFIX + "EXCEPTION: " + failure);
            android.util.Log.e(PERFORMANCE_TAG, "Test failed", failure);
            outputText.setText("Test failed: " + failure.getMessage());
        }
        lastDetails = Extensions.endCapture();
        isRunning = false;
    }

    /**
     * Clears any previous test UI from the page. UI pages override this to empty the content
     * container; language/framework benchmark pages leave it as a no-op.
     */
    protected void clearPreviousTestUi() {
    }

    /**
     * Forces a GC cycle after prepare / UI clear and before the timed test action begins,
     * so prior allocations do not inflate the next run.
     */
    private static void collectGarbageBeforeTest() {
        System.gc();
        System.runFinalization();
        System.gc();
    }

    protected void startTest(TestSpec test) {
        long startTime = System.currentTimeMillis();
        try {
            test.getTestAction().run();
        } catch (Exception e) {
            Extensions.logPerf(Extensions.LINE_PREFIX + "EXCEPTION: " + e.getMessage());
            android.util.Log.e(PERFORMANCE_TAG, "Test exception", e);
        } finally {
            long prePaintTime = System.currentTimeMillis() - startTime;
            new Handler(Looper.getMainLooper()).post(() -> {
                long totalTime = System.currentTimeMillis() - startTime;
                updateLastExecutionTime(test.getTitle(), totalTime);

                String completion;
                if (reportUiRenderingSplit()) {
                    completion = "UI rendering: " + (totalTime - prePaintTime) + "ms\n"
                            + Extensions.LINE_PREFIX + "Test completed in " + totalTime + "ms";
                } else {
                    completion = "Test completed in " + totalTime + "ms";
                }
                Extensions.logPerf(Extensions.LINE_PREFIX + completion + "\n" + Extensions.LONG_LINE);
                outputText.setText("Test completed in " + totalTime + "ms");

                RuntimeException failure = null;
                try {
                    if (test.getFinalizeAction() != null) {
                        test.getFinalizeAction().run();
                    }
                } catch (RuntimeException e) {
                    failure = e;
                }
                finishRun(failure);
            });
        }
    }

    private void updateLastExecutionTime(String testTitle, long elapsedMilliseconds) {
        long[] stats = executionStats.get(testTitle);
        if (stats == null) {
            stats = new long[]{0L, 0L};
        }
        stats[0] += elapsedMilliseconds;
        stats[1] += 1;
        executionStats.put(testTitle, stats);
        long average = stats[0] / stats[1];

        TextView label = lastExecutionLabels.get(testTitle);
        if (label != null) {
            label.setText(formatExecutionTimes(elapsedMilliseconds, average));
        }
    }

    protected void reportLastExecutionTime(String testTitle, long elapsedMilliseconds) {
        new Handler(Looper.getMainLooper()).post(
                () -> updateLastExecutionTime(testTitle, elapsedMilliseconds));
    }

    protected void runAllChildTests(String runAllTitle) {
        for (TestSpec test : getTests()) {
            if (runAllTitle.equals(test.getTitle())) {
                continue;
            }
            if (test.getPrepareAction() != null) {
                test.getPrepareAction().run();
            }
            clearPreviousTestUi();
            collectGarbageBeforeTest();
            long startTime = System.currentTimeMillis();
            test.getTestAction().run();
            long elapsed = System.currentTimeMillis() - startTime;
            reportLastExecutionTime(test.getTitle(), elapsed);
        }
    }

    protected void setPageContent(View view) {
        if (contentContainer == null) {
            return;
        }
        contentContainer.removeAllViews();
        contentContainer.addView(view);
    }
}
