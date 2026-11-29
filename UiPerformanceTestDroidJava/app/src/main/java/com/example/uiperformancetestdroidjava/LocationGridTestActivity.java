package com.example.uiperformancetestdroidjava;

import android.graphics.Color;
import android.graphics.Typeface;
import android.util.Log;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

import androidx.core.content.res.ResourcesCompat;

import com.example.uiperformancetestdroidjava.models.LocationsScheduleVm;
import com.example.uiperformancetestdroidjava.models.ScheduleEmployeeVm;
import com.google.gson.Gson;
import com.google.gson.reflect.TypeToken;

import java.io.IOException;
import java.lang.reflect.Type;
import java.util.ArrayList;
import java.util.Collection;
import java.util.List;

/**
 * Test activity for creating location grid layouts based on schedule data.
 * Implements three different layout approaches: single grid, grid layout, and absolute layout.
 * All three render the same table as the MAUI Controls single grid: store, avatar + name, start and end time.
 */
public class LocationGridTestActivity extends BaseActivity {
    public static final String PAGE_TITLE = "Location Grid (Java)";

    private static final int ROW_HEIGHT_DP = 40;
    private List<LocationsScheduleVm> schedule;

    @Override
    protected String getPageTitle() {
        return PAGE_TITLE;
    }

    /**
     * Clears the content area before each timed run so prior grids do not remain attached.
     */
    @Override
    protected void clearPreviousTestUi() {
        if (contentContainer != null) {
            contentContainer.removeAllViews();
        }
    }

    @Override
    protected Collection<TestSpec> getTests() {
        return new ArrayList<TestSpec>() {{
            add(new TestSpec("Generate Single Grid", "Generate Single Grid", () -> generateSingleScheduleGrid(), () -> prepareTestEnvironment()));
            add(new TestSpec("Generate Grid layout", "Generate Grid layout", () -> generateScheduleGridLayout(), () -> prepareTestEnvironment()));
            add(new TestSpec("Generate AbsoluteLayout", "Generate AbsoluteLayout", () -> generateScheduleAbsoluteLayout(), () -> prepareTestEnvironment()));
        }};
    }

    public void prepareTestEnvironment() {
        if (schedule == null) {
            try {
                String json = Extensions.loadTextAsset(this, "LocationSchedules.json");
                Gson gson = new Gson();
                Type listType = new TypeToken<List<LocationsScheduleVm>>() {}.getType();
                List<LocationsScheduleVm> result = gson.fromJson(json, listType);
                schedule = result;
            } catch (IOException e) {
                Log.e("LocationGridTest", "Failed to load schedule data", e);
                schedule = new ArrayList<>();
            }
        }
        setPageContent(new LinearLayout(this));
    }

    private void generateSingleScheduleGrid() {
        Extensions.logExecutionTime(() -> {
            View grid = Extensions.logExecutionTime(() ->generateSingleGrid(),"generateSingleGrid");
            Extensions.logExecutionTime(() -> setPageContent(grid), "Adding generated view to page");
        }, "GenerateSingleGrid");
    }

    private void generateScheduleGridLayout() {
        Extensions.logExecutionTime(() -> {
            View layout = Extensions.logExecutionTime(() ->generateGridLayout(),"generateGridLayout");
            Extensions.logExecutionTime(() -> setPageContent(layout), "Adding generated view to page");
        }, "GenerateGridLayout");
    }

    private void generateScheduleAbsoluteLayout() {
        Extensions.logExecutionTime(() -> {
            View layout = Extensions.logExecutionTime(() ->generateAbsoluteLayout(),"generateAbsoluteLayout");
            Extensions.logExecutionTime(() -> setPageContent(layout), "Adding generated view to page");
        }, "GenerateAbsoluteLayout");
    }

    // Reference look (MAUI Controls "Generate Single Grid"): a table whose lines are the LightGray grid
    // background showing through 1dp padding/spacing around white cells; columns 2*,2*,1*,1*, rows 40dp.
    // Color.LTGRAY is #CCCCCC; MAUI's LightGray is #D3D3D3.
    private static final int LINE_COLOR = 0xFFD3D3D3;
    private static final float LINE_DP = 1f;
    private static final float[] COLUMN_STARS = {2f, 2f, 1f, 1f};

    private Typeface regularTypeface;
    private Typeface boldTypeface;

    private float dp(float px) {
        return px / getResources().getDisplayMetrics().density;
    }

    private int px(float dp) {
        return Math.round(dp * getResources().getDisplayMetrics().density);
    }

    /** OpenSans, as on MAUI; bold is synthesized from the regular face, as Android does for MAUI labels. */
    private void ensureTypefaces() {
        if (regularTypeface == null) {
            regularTypeface = ResourcesCompat.getFont(this, R.font.opensans_regular);
            boldTypeface = Typeface.create(regularTypeface, Typeface.BOLD);
        }
    }

    private TableGridView newTable() {
        TableGridView table = new TableGridView(this, COLUMN_STARS, ROW_HEIGHT_DP, LINE_DP);
        table.setBackgroundColor(LINE_COLOR);
        table.setClipChildren(false); // long names overflow their cell, see createNameContainer
        table.setGridPadding(LINE_DP, LINE_DP, LINE_DP, LINE_DP);
        return table;
    }

    /** Adds one store to {@code table} from {@code firstRow}; returns the row after it. */
    private int addStoreRows(TableGridView table, LocationsScheduleVm scheduleItem, int firstRow) {
        List<ScheduleEmployeeVm> employees = scheduleItem.getEmployeeSchedules();
        if (employees.isEmpty()) {
            return firstRow;
        }
        table.addCell(createStoreLabel(scheduleItem.getStore()), firstRow, 0, employees.size());
        for (int i = 0; i < employees.size(); i++) {
            ScheduleEmployeeVm employee = employees.get(i);
            int row = firstRow + i;
            table.addCell(createNameContainer(employee), row, 1, 1);
            table.addCell(createTimeLabel(employee.getStartTime()), row, 2, 1);
            table.addCell(createTimeLabel(employee.getEndTime()), row, 3, 1);
        }
        return firstRow + employees.size();
    }

    private View generateSingleGrid() {
        ensureTypefaces();
        TableGridView table = newTable();
        int row = 0;
        for (LocationsScheduleVm scheduleItem : schedule) {
            row = addStoreRows(table, scheduleItem, row);
        }
        return table;
    }

    private LinearLayout generateGridLayout() {
        ensureTypefaces();
        LinearLayout layout = new LinearLayout(this);
        layout.setOrientation(LinearLayout.VERTICAL);
        for (LocationsScheduleVm scheduleItem : schedule) {
            if (scheduleItem.getEmployeeSchedules().isEmpty()) {
                continue;
            }
            TableGridView table = newTable();
            // Grids after the first drop the top padding so the line between two stores stays 1dp thick.
            if (layout.getChildCount() > 0) {
                table.setGridPadding(LINE_DP, 0, LINE_DP, LINE_DP);
            }
            addStoreRows(table, scheduleItem, 0);
            layout.addView(table, new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT));
        }
        return layout;
    }

    private View generateAbsoluteLayout() {
        ensureTypefaces();
        FrameLayout layout = new FrameLayout(this);
        layout.setBackgroundColor(LINE_COLOR);
        layout.setClipChildren(false); // long names overflow their cell, see createNameContainer
        float totalWidth = dp(getResources().getDisplayMetrics().widthPixels);
        float positionY = LINE_DP;
        for (LocationsScheduleVm scheduleItem : schedule) {
            positionY = addEmployeeRowsAbsoluteLayout(layout, scheduleItem, totalWidth, positionY);
        }
        layout.setMinimumHeight(px(positionY));
        return layout;
    }

    /** Places one store's cells at absolute dp positions from {@code positionY}; returns the next store's Y. */
    private float addEmployeeRowsAbsoluteLayout(FrameLayout layout, LocationsScheduleVm scheduleItem,
                                                float totalWidth, float positionY) {
        List<ScheduleEmployeeVm> employees = scheduleItem.getEmployeeSchedules();
        int employeeCount = employees.size();
        if (employeeCount == 0) {
            return positionY;
        }

        // Column proportions: 2:2:1:1 (total = 6), after 1dp padding on both sides and 3 column spacers.
        float unit = (totalWidth - 2 * LINE_DP - 3 * LINE_DP) / 6f;
        float storeX = LINE_DP;
        float nameX = storeX + 2 * unit + LINE_DP;
        float startX = nameX + 2 * unit + LINE_DP;
        float endX = startX + unit + LINE_DP;
        float storeHeight = employeeCount * ROW_HEIGHT_DP + (employeeCount - 1) * LINE_DP;

        place(layout, createStoreLabel(scheduleItem.getStore()), storeX, positionY, 2 * unit, storeHeight);
        for (int i = 0; i < employeeCount; i++) {
            ScheduleEmployeeVm employee = employees.get(i);
            float rowY = positionY + i * (ROW_HEIGHT_DP + LINE_DP);
            place(layout, createNameContainer(employee), nameX, rowY, 2 * unit, ROW_HEIGHT_DP);
            place(layout, createTimeLabel(employee.getStartTime()), startX, rowY, unit, ROW_HEIGHT_DP);
            place(layout, createTimeLabel(employee.getEndTime()), endX, rowY, unit, ROW_HEIGHT_DP);
        }
        return positionY + storeHeight + LINE_DP;
    }

    /** Adds {@code view} at a dp rect, rounding each edge to pixels separately (as MAUI does). */
    private void place(FrameLayout layout, View view, float x, float y, float width, float height) {
        int left = px(x);
        int top = px(y);
        FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(px(x + width) - left, px(y + height) - top);
        lp.leftMargin = left;
        lp.topMargin = top;
        layout.addView(view, lp);
    }

    private TextView createStoreLabel(String text) {
        TextView label = new TextView(this);
        label.setText(text);
        label.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14);
        label.setTypeface(boldTypeface);
        label.setTextColor(Color.BLACK);
        label.setPadding(px(24), 0, 0, 0);
        label.setGravity(Gravity.CENTER);
        label.setBackgroundColor(Color.WHITE);
        return label;
    }

    private FrameLayout createNameContainer(ScheduleEmployeeVm employee) {
        // Avatar and name are offset from the cell edge (12dp padding, 24dp avatar, 12dp spacing).
        // As on MAUI, a long name is not clipped by its cell: it runs into the 1dp line and the start-time
        // cell, drawn later, covers the rest.
        FrameLayout container = new FrameLayout(this);
        container.setBackgroundColor(Color.WHITE);
        container.setClipChildren(false);

        ImageView avatar = new ImageView(this);
        avatar.setImageResource(R.drawable.no_photo);
        FrameLayout.LayoutParams avatarParams = new FrameLayout.LayoutParams(px(24), px(24),
                Gravity.START | Gravity.CENTER_VERTICAL);
        avatarParams.leftMargin = px(12);
        container.addView(avatar, avatarParams);

        TextView nameLabel = new TextView(this);
        nameLabel.setText(employee.getName());
        nameLabel.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13);
        nameLabel.setTypeface(boldTypeface);
        nameLabel.setTextColor(Color.BLACK);
        nameLabel.setSingleLine(true);
        // The negative right margin lifts the AT_MOST bound past the cell edge so the label keeps its full width.
        FrameLayout.LayoutParams nameParams = new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT,
                Gravity.START | Gravity.CENTER_VERTICAL);
        nameParams.leftMargin = px(48);
        nameParams.rightMargin = -px(1000);
        container.addView(nameLabel, nameParams);
        return container;
    }

    private TextView createTimeLabel(String text) {
        TextView label = new TextView(this);
        label.setText(text);
        label.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13);
        label.setTypeface(regularTypeface);
        label.setTextColor(Color.BLACK);
        label.setMaxLines(1);
        label.setGravity(Gravity.CENTER);
        label.setBackgroundColor(Color.WHITE);
        return label;
    }
}
