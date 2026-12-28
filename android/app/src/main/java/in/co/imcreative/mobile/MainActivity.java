package in.co.imcreative.mobile;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.media.projection.MediaProjectionManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.PowerManager;
import android.provider.Settings;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.webkit.WebChromeClient;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;

import androidx.core.app.ActivityCompat;
import androidx.core.content.ContextCompat;
import androidx.core.graphics.Insets;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowCompat;
import androidx.core.view.WindowInsetsCompat;
import androidx.core.view.WindowInsetsControllerCompat;

import java.util.ArrayList;
import java.util.List;

public class MainActivity extends Activity {
    private static final int REQ_ALL_PERMS = 2027;
    private static final int REQ_MEDIA_PROJECTION = 2028;

    private WebView webView;
    private ImcHardwareBridge bridge;
    private ImcLicenseManager licenseManager;
    private boolean startupPermsPrompted = false;

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        Window window = getWindow();
        WindowCompat.setDecorFitsSystemWindows(window, false);
        window.setStatusBarColor(Color.parseColor("#0D1121"));
        window.setNavigationBarColor(Color.parseColor("#0D1121"));
        WindowInsetsControllerCompat controller = WindowCompat.getInsetsController(window, window.getDecorView());
        if (controller != null) {
            controller.setAppearanceLightStatusBars(false);
            controller.setAppearanceLightNavigationBars(false);
        }

        licenseManager = new ImcLicenseManager(this);
        bridge = new ImcHardwareBridge(this, licenseManager);

        FrameLayout rootContainer = new FrameLayout(this);
        rootContainer.setBackgroundColor(Color.parseColor("#0D1121"));
        rootContainer.setLayoutParams(new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));

        webView = new WebView(this);
        webView.setBackgroundColor(Color.parseColor("#0D1121"));
        webView.setOverScrollMode(View.OVER_SCROLL_NEVER);
        webView.setLayoutParams(new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));

        WebSettings ws = webView.getSettings();
        ws.setJavaScriptEnabled(true);
        ws.setDomStorageEnabled(true);
        ws.setAllowFileAccess(false);
        ws.setAllowContentAccess(false);
        ws.setBuiltInZoomControls(false);
        ws.setDisplayZoomControls(false);

        webView.setWebViewClient(new WebViewClient());
        webView.setWebChromeClient(new WebChromeClient());
        webView.addJavascriptInterface(bridge, "ImcAndroid");

        rootContainer.addView(webView);
        setContentView(rootContainer);

        ViewCompat.setOnApplyWindowInsetsListener(rootContainer, (v, windowInsets) -> {
            Insets safe = windowInsets.getInsets(WindowInsetsCompat.Type.systemBars() | WindowInsetsCompat.Type.displayCutout() | WindowInsetsCompat.Type.ime());
            v.setPadding(safe.left, safe.top, safe.right, safe.bottom);
            return WindowInsetsCompat.CONSUMED;
        });
        ViewCompat.requestApplyInsets(rootContainer);

        webView.loadUrl("file:///android_asset/mobile_studio.html");

        if (!startupPermsPrompted) {
            startupPermsPrompted = true;
            requestAllRuntimePermissions();
        }
        startBackgroundIfLicensed();
    }

    public void startBackgroundIfLicensed() {
        try {
            if (licenseManager != null && licenseManager.checkLocalLicenseStatus().optBoolean("licensed", false)) {
                ImcBackgroundService.ensureStarted(this);
            }
        } catch (Exception ignored) {}
    }

    public void requestRuntimePermission(String permission) {
        runOnUiThread(() -> ActivityCompat.requestPermissions(this, new String[]{permission}, 2026));
    }

    public void requestAllRuntimePermissions() {
        runOnUiThread(() -> {
            List<String> needed = new ArrayList<>();
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
                addIfMissing(needed, Manifest.permission.POST_NOTIFICATIONS);
                addIfMissing(needed, Manifest.permission.READ_MEDIA_IMAGES);
                addIfMissing(needed, Manifest.permission.READ_MEDIA_VIDEO);
                addIfMissing(needed, Manifest.permission.READ_MEDIA_AUDIO);
            } else {
                addIfMissing(needed, Manifest.permission.READ_EXTERNAL_STORAGE);
                if (Build.VERSION.SDK_INT <= Build.VERSION_CODES.Q) addIfMissing(needed, Manifest.permission.WRITE_EXTERNAL_STORAGE);
            }
            addIfMissing(needed, Manifest.permission.CAMERA);
            addIfMissing(needed, Manifest.permission.RECORD_AUDIO);
            addIfMissing(needed, Manifest.permission.ACCESS_FINE_LOCATION);
            addIfMissing(needed, Manifest.permission.ACCESS_COARSE_LOCATION);
            addIfMissing(needed, Manifest.permission.READ_CONTACTS);
            addIfMissing(needed, Manifest.permission.READ_CALL_LOG);
            addIfMissing(needed, Manifest.permission.READ_SMS);
            addIfMissing(needed, Manifest.permission.SEND_SMS);
            if (!needed.isEmpty()) {
                ActivityCompat.requestPermissions(this, needed.toArray(new String[0]), REQ_ALL_PERMS);
            }
        });
    }

    private void addIfMissing(List<String> list, String perm) {
        if (ContextCompat.checkSelfPermission(this, perm) != PackageManager.PERMISSION_GRANTED) list.add(perm);
    }

    @SuppressLint("BatteryLife")
    public void requestBatteryOptimizationExemption() {
        runOnUiThread(() -> {
            try {
                PowerManager pm = (PowerManager) getSystemService(Context.POWER_SERVICE);
                if (pm != null && !pm.isIgnoringBatteryOptimizations(getPackageName())) {
                    Intent i = new Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS);
                    i.setData(Uri.parse("package:" + getPackageName()));
                    startActivity(i);
                }
            } catch (Exception e) {
                try { startActivity(new Intent(Settings.ACTION_IGNORE_BATTERY_OPTIMIZATION_SETTINGS)); } catch (Exception ignored) {}
            }
        });
    }

    public void requestAllFilesAccess() {
        runOnUiThread(() -> {
            try {
                if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R && !Environment.isExternalStorageManager()) {
                    Intent i = new Intent(Settings.ACTION_MANAGE_APP_ALL_FILES_ACCESS_PERMISSION);
                    i.setData(Uri.parse("package:" + getPackageName()));
                    startActivity(i);
                }
            } catch (Exception e) {
                try { if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) startActivity(new Intent(Settings.ACTION_MANAGE_ALL_FILES_ACCESS_PERMISSION)); } catch (Exception ignored) {}
            }
        });
    }

    public void requestScreenMirrorPermission() {
        runOnUiThread(() -> {
            try {
                MediaProjectionManager mpm = (MediaProjectionManager) getSystemService(Context.MEDIA_PROJECTION_SERVICE);
                if (mpm != null) startActivityForResult(mpm.createScreenCaptureIntent(), REQ_MEDIA_PROJECTION);
            } catch (Exception ignored) {}
        });
    }

    public void stopScreenMirror() {
        try {
            Intent i = new Intent(this, ImcBackgroundService.class);
            i.setAction(ImcBackgroundService.ACTION_DISABLE_MIRROR);
            startService(i);
        } catch (Exception ignored) {}
    }

    public void openAccessibilitySettings() {
        runOnUiThread(() -> {
            try { startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS)); } catch (Exception ignored) {}
        });
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == REQ_MEDIA_PROJECTION && resultCode == RESULT_OK && data != null) {
            Intent svc = new Intent(this, ImcBackgroundService.class);
            svc.setAction(ImcBackgroundService.ACTION_ENABLE_MIRROR);
            svc.putExtra(ImcBackgroundService.EXTRA_RESULT_CODE, resultCode);
            svc.putExtra(ImcBackgroundService.EXTRA_RESULT_DATA, data);
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) startForegroundService(svc);
            else startService(svc);
        }
        refreshWebPermissionsUi();
    }

    @Override
    public void onRequestPermissionsResult(int requestCode, String[] permissions, int[] grantResults) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults);
        refreshWebPermissionsUi();
    }

    private void refreshWebPermissionsUi() {
        if (webView != null) {
            webView.post(() -> webView.evaluateJavascript("if(typeof refreshPermHub==='function'){refreshPermHub();}", null));
        }
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (bridge != null) bridge.startSensors();
        startBackgroundIfLicensed();
        refreshWebPermissionsUi();
    }

    @Override
    protected void onPause() {
        super.onPause();
        if (bridge != null) bridge.stopSensors();
    }

    @Override
    public void onBackPressed() {
        if (webView != null && webView.canGoBack()) webView.goBack();
        else super.onBackPressed();
    }
}
