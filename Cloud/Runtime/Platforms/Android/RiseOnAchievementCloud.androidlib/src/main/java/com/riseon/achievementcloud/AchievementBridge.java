package com.riseon.achievementcloud;
import android.app.Activity;
import android.content.Intent;
import com.google.android.gms.common.api.ApiException;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.achievement.Achievement;
import com.google.android.gms.games.achievement.AchievementBuffer;
import com.google.android.gms.games.AnnotatedData;
import com.google.android.gms.tasks.Task;
import org.json.JSONArray;
import org.json.JSONObject;

public final class AchievementBridge {
    public interface Callback { void complete(String json, String domain, String code, String message); }
    private AchievementBridge() { }
    static void fail(Callback callback, Exception error) {
        callback.complete(null, error.getClass().getName(), error instanceof ApiException ? Integer.toString(((ApiException)error).getStatusCode()) : null, error.getMessage());
    }
    private static boolean failed(Task<?> task, Callback callback) {
        if (task.isCanceled()) { callback.complete(null, "PlayGames.Task", "Canceled", "Native task canceled."); return true; }
        if (!task.isSuccessful()) { fail(callback, task.getException()); return true; }
        return false;
    }
    public static void report(Activity activity, String id, int steps, int target, Callback callback) {
        activity.runOnUiThread(() -> {
            try {
                if (steps <= 0 || target < 1 || steps > target) { callback.complete(null, "PlayGames.Mapping", "InvalidMapping", "Invalid absolute steps."); return; }
                PlayGames.getAchievementsClient(activity).load(false).addOnCompleteListener(task -> {
                    if (failed(task, callback)) return;
                    AchievementBuffer buffer = null;
                    boolean valid = false;
                    try {
                        buffer = task.getResult().get();
                        if (buffer != null) for (Achievement item : buffer) if (id.equals(item.getAchievementId())) {
                            valid = target == 1 ? item.getType() == Achievement.TYPE_STANDARD : item.getType() == Achievement.TYPE_INCREMENTAL && item.getTotalSteps() == target;
                            break;
                        }
                    } catch (Exception error) { fail(callback, error); return; }
                    finally { if (buffer != null) buffer.release(); }
                    if (!valid) { callback.complete(null, "PlayGames.Mapping", "InvalidMapping", "The ID, type, or target differs from Play Console."); return; }
                    if (target == 1) PlayGames.getAchievementsClient(activity).unlockImmediate(id).addOnCompleteListener(sent -> { if (!failed(sent, callback)) callback.complete(null, null, null, null); });
                    else PlayGames.getAchievementsClient(activity).setStepsImmediate(id, steps).addOnCompleteListener(sent -> { if (!failed(sent, callback)) callback.complete(null, null, null, null); });
                });
            } catch (Exception error) { fail(callback, error); }
        });
    }
    public static void load(Activity activity, boolean force, Callback callback) {
        activity.runOnUiThread(() -> {
            try {
                PlayGames.getAchievementsClient(activity).load(force).addOnCompleteListener(task -> {
                    if (failed(task, callback)) return;
                    AchievementBuffer buffer = null;
                    try {
                        AnnotatedData<AchievementBuffer> data = task.getResult(); buffer = data.get();
                        if (buffer == null) { callback.complete(null, "PlayGames.Payload", "MissingBuffer", "Play Games returned no achievement buffer."); return; }
                        JSONArray rows = new JSONArray();
                        for (Achievement item : buffer) {
                            JSONObject row = new JSONObject(); row.put("id", item.getAchievementId()); row.put("name", item.getName()); row.put("description", item.getDescription());
                            row.put("points", item.getXpValue()); row.put("hidden", item.getState() == Achievement.STATE_HIDDEN); row.put("completed", item.getState() == Achievement.STATE_UNLOCKED); row.put("fresh", !data.isStale());
                            android.net.Uri image = item.getState() == Achievement.STATE_UNLOCKED ? item.getUnlockedImageUri() : item.getRevealedImageUri();
                            if (image != null) row.put("image", image.toString());
                            if (item.getType() == Achievement.TYPE_INCREMENTAL) { row.put("steps", item.getCurrentSteps()); row.put("target", item.getTotalSteps()); row.put("percent", Math.floor(100.0 * item.getCurrentSteps() / item.getTotalSteps())); }
                            else { row.put("percent", item.getState() == Achievement.STATE_UNLOCKED ? 100 : 0); }
                            rows.put(row);
                        }
                        callback.complete(rows.toString(), null, null, null);
                    } catch (Exception error) { fail(callback, error); }
                    finally { if (buffer != null) buffer.release(); }
                });
            } catch (Exception error) { fail(callback, error); }
        });
    }
    public static void show(Activity activity, Callback callback) {
        activity.runOnUiThread(() -> {
            if (!AchievementActivity.reserve(callback)) { callback.complete(null, "PlayGames.UI", "Busy", "The achievements UI is already open."); return; }
            try {
                PlayGames.getAchievementsClient(activity).getAchievementsIntent().addOnCompleteListener(task -> {
                    if (task.isCanceled() || !task.isSuccessful()) { AchievementActivity.release(); failed(task, callback); return; }
                    try { activity.startActivity(new Intent(activity, AchievementActivity.class).putExtra("achievements", task.getResult())); }
                    catch (Exception error) { AchievementActivity.release(); fail(callback, error); }
                });
            } catch (Exception error) { AchievementActivity.release(); fail(callback, error); }
        });
    }
}