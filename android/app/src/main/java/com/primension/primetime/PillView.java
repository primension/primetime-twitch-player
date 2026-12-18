package com.primension.primetime;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RectF;
import android.graphics.Typeface;
import android.util.AttributeSet;
import android.view.View;

/** Vertical CHAT / FOLLOWING pill drawn like the desktop fullscreen chrome. */
public class PillView extends View {
    private final Paint fillPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint strokePaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint textPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint chevronPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final RectF rect = new RectF();
    private final Path chevron = new Path();

    private String label = "";
    private boolean open = false;
    private int pillHeightDp = 112;
    private float density;

    public PillView(Context context) {
        super(context);
        init();
    }

    public PillView(Context context, AttributeSet attrs) {
        super(context, attrs);
        init();
    }

    private void init() {
        density = getResources().getDisplayMetrics().density;
        setClickable(true);
        setFocusable(true);
        setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_YES);

        fillPaint.setStyle(Paint.Style.FILL);
        strokePaint.setStyle(Paint.Style.STROKE);
        strokePaint.setStrokeWidth(dp(1.2f));
        strokePaint.setColor(Color.parseColor("#9999A8"));

        chevronPaint.setStyle(Paint.Style.STROKE);
        chevronPaint.setStrokeWidth(dp(2.0f));
        chevronPaint.setStrokeCap(Paint.Cap.ROUND);
        chevronPaint.setStrokeJoin(Paint.Join.ROUND);
        chevronPaint.setColor(Color.parseColor("#9999A8"));

        textPaint.setColor(Color.parseColor("#9999A8"));
        textPaint.setTextSize(dp(11.0f));
        textPaint.setTypeface(Typeface.create("sans-serif-medium", Typeface.BOLD));
        textPaint.setTextAlign(Paint.Align.CENTER);
    }

    private float dp(float v) {
        return v * density;
    }

    public void configure(String label, int heightDp) {
        this.label = label == null ? "" : label.toUpperCase();
        this.pillHeightDp = heightDp;
        setContentDescription(this.label);
        requestLayout();
        invalidate();
    }

    public void setOpen(boolean value) {
        if (open != value) {
            open = value;
            invalidate();
        }
    }

    public boolean isOpen() {
        return open;
    }

    @Override
    protected void onMeasure(int widthMeasureSpec, int heightMeasureSpec) {
        int w = (int) dp(44f);
        int h = (int) dp(pillHeightDp);
        setMeasuredDimension(resolveSize(w, widthMeasureSpec), resolveSize(h, heightMeasureSpec));
    }

    @Override
    protected void drawableStateChanged() {
        super.drawableStateChanged();
        invalidate();
    }

    @Override
    protected void onDraw(Canvas canvas) {
        super.onDraw(canvas);
        float w = getWidth();
        float h = getHeight();
        float inset = dp(0.8f);
        rect.set(inset, inset, w - inset, h - inset);
        float radius = dp(10f);

        int bg = Color.parseColor("#0F0F12");
        if (isPressed()) {
            bg = Color.parseColor("#1E1E27");
        }
        fillPaint.setColor(bg);
        canvas.drawRoundRect(rect, radius, radius, fillPaint);
        canvas.drawRoundRect(rect, radius, radius, strokePaint);

        float cx = w / 2f;
        float chevronY = dp(21f);
        canvas.save();
        if (open) {
            canvas.rotate(180f, cx, chevronY);
        }
        chevron.reset();
        chevron.moveTo(cx - dp(3.6f), chevronY - dp(5.2f));
        chevron.lineTo(cx + dp(3.2f), chevronY);
        chevron.lineTo(cx - dp(3.6f), chevronY + dp(5.2f));
        canvas.drawPath(chevron, chevronPaint);
        canvas.restore();

        // Rotated label reading top-to-bottom, like the desktop pills.
        float labelTop = dp(36f);
        float labelBottom = h - dp(10f);
        float labelCenterY = (labelTop + labelBottom) / 2f;
        canvas.save();
        canvas.rotate(90f, cx, labelCenterY);
        Paint.FontMetrics fm = textPaint.getFontMetrics();
        float baseline = labelCenterY - (fm.ascent + fm.descent) / 2f;
        canvas.drawText(label, cx, baseline, textPaint);
        canvas.restore();
    }
}
