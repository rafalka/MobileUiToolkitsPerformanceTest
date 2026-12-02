package com.example.uiperformancetestdroidjava;

import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

/**
 * Host activity for non-UI (language / framework) benchmarks: vertical test buttons with
 * last-execution time beside each button and a one-line summary with a Details button, without
 * a content area for rendered views.
 */
public abstract class BenchmarkBaseActivity extends BaseActivity {

    @Override
    protected boolean reportUiRenderingSplit() {
        return false;
    }

    @Override
    protected View createTestLauncher(Button startButton, TextView lastExecutionLabel) {
        lastExecutionLabel.setGravity(Gravity.END | Gravity.CENTER_VERTICAL);
        lastExecutionLabel.setMinWidth((int) (110 * getResources().getDisplayMetrics().density));

        LinearLayout row = new LinearLayout(this);
        row.setOrientation(LinearLayout.HORIZONTAL);
        row.setGravity(Gravity.CENTER_VERTICAL);

        LinearLayout.LayoutParams buttonParams = new LinearLayout.LayoutParams(
                0, LinearLayout.LayoutParams.WRAP_CONTENT, 1.0f);
        startButton.setLayoutParams(buttonParams);

        LinearLayout.LayoutParams timeParams = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.WRAP_CONTENT,
                LinearLayout.LayoutParams.WRAP_CONTENT);
        timeParams.setMargins(
                (int) (12 * getResources().getDisplayMetrics().density), 0, 0, 0);
        lastExecutionLabel.setLayoutParams(timeParams);

        row.addView(startButton);
        row.addView(lastExecutionLabel);
        return row;
    }

    @Override
    protected LinearLayout.LayoutParams createLauncherLayoutParams() {
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                LinearLayout.LayoutParams.WRAP_CONTENT);
        params.bottomMargin = (int) (10 * getResources().getDisplayMetrics().density);
        return params;
    }

    @Override
    protected View createLayout() {
        int pad = (int) (12 * getResources().getDisplayMetrics().density);

        LinearLayout mainLayout = new LinearLayout(this);
        mainLayout.setOrientation(LinearLayout.VERTICAL);
        mainLayout.setPadding(pad, pad, pad, 0);

        ScrollView buttonsScroll = new ScrollView(this);
        buttonsScroll.setLayoutParams(new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT,
                0,
                1.0f));

        LinearLayout buttonsLayout = new LinearLayout(this);
        buttonsLayout.setOrientation(LinearLayout.VERTICAL);
        buttonsLayout.setId(R.id.testButtonsLayout);
        buttonsScroll.addView(buttonsLayout);
        mainLayout.addView(buttonsScroll);

        View summary = createSummaryBar(0);
        mainLayout.addView(summary);

        return mainLayout;
    }
}
