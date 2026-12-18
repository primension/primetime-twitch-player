package com.primension.primetime;

import android.app.Activity;
import android.content.Context;
import android.graphics.Color;
import android.graphics.drawable.GradientDrawable;
import android.view.View;
import android.view.inputmethod.InputMethodManager;

import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

final class UiKit {
    private static final int[] CHAT_PALETTE = new int[] {
            0xFFFF6B6B, 0xFF4ECDC4, 0xFFFFD93D, 0xFFA78BFA, 0xFFFF9F43,
            0xFF6EE7B7, 0xFF60A5FA, 0xFFF472B6, 0xFF34D399, 0xFFFBBF24
    };

    private UiKit() {
    }

    static float dp(Context c, float v) {
        return v * c.getResources().getDisplayMetrics().density;
    }

    static int dpi(Context c, float v) {
        return Math.round(dp(c, v));
    }

    static GradientDrawable roundBg(int fillColor, float radiusDp, int strokeColor, float strokeDp, Context c) {
        GradientDrawable d = new GradientDrawable();
        d.setShape(GradientDrawable.RECTANGLE);
        d.setColor(fillColor);
        d.setCornerRadius(dp(c, radiusDp));
        if (strokeColor != 0) {
            d.setStroke(Math.max(1, dpi(c, strokeDp)), strokeColor);
        }
        return d;
    }

    static String formatViewers(long viewers) {
        if (viewers >= 1000000L) {
            double v = viewers / 1000000.0;
            return trimDecimal(v) + "M";
        }
        if (viewers >= 1000L) {
            double v = viewers / 1000.0;
            return trimDecimal(v) + "K";
        }
        return Long.toString(Math.max(0L, viewers));
    }

    private static String trimDecimal(double v) {
        String s = String.format(Locale.US, "%.1f", v);
        if (s.endsWith(".0")) {
            s = s.substring(0, s.length() - 2);
        }
        return s;
    }

    static String sanitizeChannel(String raw) {
        if (raw == null) {
            return "";
        }
        String v = raw.trim();
        if (v.startsWith("#") || v.startsWith("@")) {
            v = v.substring(1);
        }
        v = v.toLowerCase(Locale.US);
        if (v.length() < 2 || v.length() > 25) {
            return "";
        }
        for (int i = 0; i < v.length(); i++) {
            char ch = v.charAt(i);
            boolean ok = (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_';
            if (!ok) {
                return "";
            }
        }
        return v;
    }

    static int parseHexColor(String raw, int fallback) {
        if (raw == null) {
            return fallback;
        }
        String s = raw.trim();
        if (s.isEmpty()) {
            return fallback;
        }
        if (!s.startsWith("#")) {
            s = "#" + s;
        }
        try {
            return Color.parseColor(s);
        } catch (Exception e) {
            return fallback;
        }
    }

    static int colorForUser(String name) {
        if (name == null) {
            return CHAT_PALETTE[0];
        }
        int h = 0;
        for (int i = 0; i < name.length(); i++) {
            h = 31 * h + Character.toLowerCase(name.charAt(i));
        }
        return CHAT_PALETTE[Math.abs(h) % CHAT_PALETTE.length];
    }

    static String currentTime() {
        return new SimpleDateFormat("HH:mm", Locale.US).format(new Date());
    }

    static void hideKeyboard(Activity activity, View view) {
        try {
            InputMethodManager imm = (InputMethodManager) activity.getSystemService(Context.INPUT_METHOD_SERVICE);
            if (imm != null) {
                if (view != null) {
                    imm.hideSoftInputFromWindow(view.getWindowToken(), 0);
                }
            }
        } catch (Exception ignored) {
        }
    }

    static void showKeyboard(View view) {
        try {
            view.requestFocus();
            InputMethodManager imm = (InputMethodManager) view.getContext().getSystemService(Context.INPUT_METHOD_SERVICE);
            if (imm != null) {
                imm.showSoftInput(view, InputMethodManager.SHOW_IMPLICIT);
            }
        } catch (Exception ignored) {
        }
    }
}
