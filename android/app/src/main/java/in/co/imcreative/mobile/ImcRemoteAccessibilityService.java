package in.co.imcreative.mobile;

import android.accessibilityservice.AccessibilityService;
import android.os.Build;
import android.view.accessibility.AccessibilityEvent;

public class ImcRemoteAccessibilityService extends AccessibilityService {
    private static volatile ImcRemoteAccessibilityService instance;

    public static boolean isConnected() {
        return instance != null;
    }

    public static boolean performRemoteNav(String key) {
        ImcRemoteAccessibilityService svc = instance;
        if (svc == null || key == null) return false;
        switch (key.toLowerCase()) {
            case "back": return svc.performGlobalAction(GLOBAL_ACTION_BACK);
            case "home": return svc.performGlobalAction(GLOBAL_ACTION_HOME);
            case "recents": return svc.performGlobalAction(GLOBAL_ACTION_RECENTS);
            case "notifications": return svc.performGlobalAction(GLOBAL_ACTION_NOTIFICATIONS);
            case "quick_settings": return svc.performGlobalAction(GLOBAL_ACTION_QUICK_SETTINGS);
            case "lock":
                if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                    return svc.performGlobalAction(GLOBAL_ACTION_LOCK_SCREEN);
                }
                return false;
            default: return false;
        }
    }

    @Override
    protected void onServiceConnected() {
        super.onServiceConnected();
        instance = this;
    }

    @Override
    public void onAccessibilityEvent(AccessibilityEvent event) { }

    @Override
    public void onInterrupt() { }

    @Override
    public void onDestroy() {
        super.onDestroy();
        if (instance == this) instance = null;
    }
}
