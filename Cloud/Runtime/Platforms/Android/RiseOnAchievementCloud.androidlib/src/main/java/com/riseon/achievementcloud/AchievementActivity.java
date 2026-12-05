package com.riseon.achievementcloud;
import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;
public final class AchievementActivity extends Activity {
    private static AchievementBridge.Callback pending;
    static boolean reserve(AchievementBridge.Callback callback) { if (pending != null) return false; pending = callback; return true; }
    static void release() { pending = null; }
    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        if (pending == null) { finish(); return; }
        if (state != null) return;
        Intent achievements = getIntent().getParcelableExtra("achievements");
        try { startActivityForResult(achievements, 1); }
        catch (Exception error) { AchievementBridge.Callback callback = pending; release(); AchievementBridge.fail(callback, error); finish(); }
    }
    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request != 1) return;
        AchievementBridge.Callback callback = pending; release();
        if (callback != null) { if (result > 0) callback.complete(null, "PlayGames.ActivityResult", Integer.toString(result), "The native achievements activity returned an error."); else callback.complete(null, null, null, null); }
        finish();
    }
    @Override protected void onDestroy() {
        if (isFinishing() && pending != null) { AchievementBridge.Callback callback = pending; release(); callback.complete(null, "PlayGames.UI", "Canceled", "The native UI activity was destroyed before a close callback."); }
        super.onDestroy();
    }
}