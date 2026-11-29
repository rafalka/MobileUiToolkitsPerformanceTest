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
 * Base activity for test pages: test buttons, optional content area, and output strip.
 * UI pages use a horizontal button strip with last-execution time below each button.
 */
public abstract class BaseActivity extends AppCompatActivity {
    public static final String PERFORMANCE_TAG = Extensions.PERFORMANCE_TAG;

    protected LinearLayout testButtonsLayout;
    protected ScrollView contentContainer;
    protected TextView outputText;

    protected final Map<String, TextView> lastExecutionLabels = new HashMap<>();
    private final Map<String, long[]> executionStats = new HashMap<>();

    protected abstract Collection<TestSpec> getTests();

    /** Title logged when navigating to this page from {@link MainActivity}. */
    protected abstract String getPageTitle();

    /** When true, completion logs include pre-paint vs UI rendering split. */
    protected boolean reportUiRenderingSplit() {
        return true;
    }

    protected int getMaxOutputLines() {
        return 5;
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
        Extensions.applySystemBarInsets(root);

        testButtonsLayout = findViewById(R.id.testButtonsLayout);
        contentContainer = findViewById(R.id.contentContainer);
        outputText = findViewById(R.id.outputText);

        Button closeButton = findViewById(R.id.closeButton);
        closeButton.setOnClickListener(v -> finish());

        generateTestButtons();
    }

    protected View createLayout() {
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
                LinearLayout.LayoutParams.WRAP_CONTENT));

        ScrollView contentScroll = new ScrollView(this);
        contentScroll.setId(R.id.contentContainer);
        contentScroll.setLayoutParams(new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                0,
                1.0f));
        mainLayout.addView(contentScroll);

        TextView output = new TextView(this);
        output.setId(R.id.outputText);
        output.setPadding(16, 8, 16, 8);
        output.setTextSize(12);
        mainLayout.addView(output, new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                LinearLayout.LayoutParams.WRAP_CONTENT));

        Button closeBtn = new Button(this);
        closeBtn.setId(R.id.closeButton);
        closeBtn.setText("Close");
        LinearLayout.LayoutParams closeParams = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.WRAP_CONTENT,
                LinearLayout.LayoutParams.WRAP_CONTENT);
        closeParams.gravity = Gravity.CENTER;
        closeBtn.setLayoutParams(closeParams);
        mainLayout.addView(closeBtn);

        return mainLayout;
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
        String output = "Starting test " + test.getTitle() + ": " + test.getDescription();
        Extensions.logPerf(Extensions.LONG_LINE + "\n" + Extensions.LINE_PREFIX + output);
        outputText.setText(output);

        if (test.getPrepareAction() != null) {
            test.getPrepareAction().run();
        }

        // Drop previous generated UI, then GC, before timing the next run.
        clearPreviousTestUi();
        collectGarbageBeforeTest();

        new Handler(Looper.getMainLooper()).post(() -> startTest(test));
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

                if (test.getFinalizeAction() != null) {
                    test.getFinalizeAction().run();
                }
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
