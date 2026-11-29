package com.example.uiperformancetestdroidjava;

import android.content.Intent;
import android.os.Bundle;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;

import androidx.appcompat.app.AppCompatActivity;

import java.util.ArrayList;
import java.util.List;

/**
 * Main activity that displays a list of buttons to navigate to different test pages.
 */
public class MainActivity extends AppCompatActivity {

    private static final class NavEntry {
        final Class<? extends BaseActivity> activityClass;
        final String pageTitle;

        NavEntry(Class<? extends BaseActivity> activityClass, String pageTitle) {
            this.activityClass = activityClass;
            this.pageTitle = pageTitle;
        }
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        Extensions.logPerf(Extensions.LONG_LINE + "\n"
                + Extensions.LINE_PREFIX + "Starting application: " + getString(R.string.app_name));
        View root = createLayout();
        setContentView(root);
        Extensions.applySystemBarInsets(root);
        generateNavigationButtons();
    }

    private View createLayout() {
        ScrollView scrollView = new ScrollView(this);
        LinearLayout mainLayout = new LinearLayout(this);
        mainLayout.setOrientation(LinearLayout.VERTICAL);
        mainLayout.setPadding(30, 30, 30, 30);
        mainLayout.setId(R.id.mainContent);
        scrollView.addView(mainLayout);
        return scrollView;
    }

    private void generateNavigationButtons() {
        LinearLayout contentLayout = findViewById(R.id.mainContent);

        List<NavEntry> testActivities = new ArrayList<>();
        testActivities.add(new NavEntry(LocationGridTestActivity.class, LocationGridTestActivity.PAGE_TITLE));
        testActivities.add(new NavEntry(LanguageBenchmarksActivity.class, LanguageBenchmarksActivity.PAGE_TITLE));
        testActivities.add(new NavEntry(FrameworkBenchmarksActivity.class, FrameworkBenchmarksActivity.PAGE_TITLE));

        for (NavEntry entry : testActivities) {
            Button button = new Button(this);
            button.setText(entry.pageTitle);
            button.setLayoutParams(new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT));
            LinearLayout.LayoutParams params = (LinearLayout.LayoutParams) button.getLayoutParams();
            params.setMargins(0, 0, 0, 25);
            button.setLayoutParams(params);

            button.setOnClickListener(v -> openPage(entry));
            contentLayout.addView(button);
        }
    }

    private void openPage(NavEntry entry) {
        Extensions.logPerf(Extensions.LONG_LINE + "\n"
                + Extensions.LINE_PREFIX + "Opening test page: " + entry.pageTitle);
        Intent intent = new Intent(this, entry.activityClass);
        startActivity(intent);
    }
}
