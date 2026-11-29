package com.example.uiperformancetestdroidjava;

import android.content.Context;
import android.view.View;
import android.view.ViewGroup;

/**
 * Minimal star-column grid with fixed-height rows, row spans, padding and spacing, laid out like the
 * MAUI Grid: positions are computed in dp and each cell edge is rounded to pixels on its own, so 1dp
 * lines alternate between 2 and 3 pixels at 2.625x instead of all being rounded up.
 */
public class TableGridView extends ViewGroup {
    private final float density;
    private final float[] columnStars;
    private final float rowHeightDp;
    private final float spacingDp;
    private float paddingLeftDp;
    private float paddingTopDp;
    private float paddingRightDp;
    private float paddingBottomDp;
    private int rowCount;

    public TableGridView(Context context, float[] columnStars, float rowHeightDp, float spacingDp) {
        super(context);
        this.density = context.getResources().getDisplayMetrics().density;
        this.columnStars = columnStars;
        this.rowHeightDp = rowHeightDp;
        this.spacingDp = spacingDp;
    }

    /** Grid padding in dp (a separate setter because {@link View#setPadding} takes pixels). */
    public void setGridPadding(float left, float top, float right, float bottom) {
        paddingLeftDp = left;
        paddingTopDp = top;
        paddingRightDp = right;
        paddingBottomDp = bottom;
        requestLayout();
    }

    public void addCell(View child, int row, int column, int rowSpan) {
        rowCount = Math.max(rowCount, row + rowSpan);
        addView(child, new LayoutParams(row, column, rowSpan));
    }

    public float getContentHeightDp() {
        return paddingTopDp + rowCount * rowHeightDp + Math.max(0, rowCount - 1) * spacingDp + paddingBottomDp;
    }

    private int px(float dp) {
        return Math.round(dp * density);
    }

    private float columnX(int column, float unit) {
        float x = paddingLeftDp;
        for (int i = 0; i < column; i++) {
            x += columnStars[i] * unit + spacingDp;
        }
        return x;
    }

    private float rowY(int row) {
        return paddingTopDp + row * (rowHeightDp + spacingDp);
    }

    private float starUnit(int widthPx) {
        float stars = 0;
        for (float star : columnStars) {
            stars += star;
        }
        float available = widthPx / density - paddingLeftDp - paddingRightDp - (columnStars.length - 1) * spacingDp;
        return available / stars;
    }

    /** Child rect in pixels: {left, top, right, bottom}. */
    private int[] cellRect(LayoutParams lp, float unit) {
        float x = columnX(lp.column, unit);
        float y = rowY(lp.row);
        float w = columnStars[lp.column] * unit;
        float h = lp.rowSpan * rowHeightDp + (lp.rowSpan - 1) * spacingDp;
        return new int[]{px(x), px(y), px(x + w), px(y + h)};
    }

    @Override
    protected void onMeasure(int widthMeasureSpec, int heightMeasureSpec) {
        int width = MeasureSpec.getSize(widthMeasureSpec);
        float unit = starUnit(width);
        for (int i = 0; i < getChildCount(); i++) {
            View child = getChildAt(i);
            int[] r = cellRect((LayoutParams) child.getLayoutParams(), unit);
            child.measure(
                    MeasureSpec.makeMeasureSpec(r[2] - r[0], MeasureSpec.EXACTLY),
                    MeasureSpec.makeMeasureSpec(r[3] - r[1], MeasureSpec.EXACTLY));
        }
        setMeasuredDimension(width, px(getContentHeightDp()));
    }

    @Override
    protected void onLayout(boolean changed, int l, int t, int r, int b) {
        float unit = starUnit(r - l);
        for (int i = 0; i < getChildCount(); i++) {
            View child = getChildAt(i);
            int[] rect = cellRect((LayoutParams) child.getLayoutParams(), unit);
            child.layout(rect[0], rect[1], rect[2], rect[3]);
        }
    }

    @Override
    protected boolean checkLayoutParams(ViewGroup.LayoutParams p) {
        return p instanceof LayoutParams;
    }

    public static class LayoutParams extends ViewGroup.LayoutParams {
        final int row;
        final int column;
        final int rowSpan;

        LayoutParams(int row, int column, int rowSpan) {
            super(MATCH_PARENT, MATCH_PARENT);
            this.row = row;
            this.column = column;
            this.rowSpan = rowSpan;
        }
    }
}
