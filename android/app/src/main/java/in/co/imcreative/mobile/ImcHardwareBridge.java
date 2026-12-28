package in.co.imcreative.mobile;

import android.Manifest;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.media.AudioFormat;
import android.media.AudioRecord;
import android.media.MediaRecorder;
import android.net.Uri;
import android.os.Build;
import android.os.SystemClock;
import android.provider.Settings;
import android.webkit.JavascriptInterface;

import androidx.core.content.ContextCompat;
import androidx.core.content.FileProvider;

import org.json.JSONObject;

import java.io.File;
import java.io.FileOutputStream;
import java.nio.charset.StandardCharsets;
import java.util.Locale;

public class ImcHardwareBridge implements SensorEventListener {
    private final MainActivity activity;
    private final ImcLicenseManager licenseManager;
    private final SensorManager sensorManager;
    private final SharedPreferences reportPrefs;

    private volatile float[] lastAccel = new float[]{0f, 0f, 0f};
    private volatile float[] lastGyro = new float[]{0f, 0f, 0f};
    private volatile float lastLight = -1f;
    private volatile float lastProx = -1f;
    private volatile boolean sensorsActive = false;

    public ImcHardwareBridge(MainActivity activity, ImcLicenseManager licenseManager) {
        this.activity = activity;
        this.licenseManager = licenseManager;
        this.sensorManager = (SensorManager) activity.getSystemService(Context.SENSOR_SERVICE);
        this.reportPrefs = activity.getSharedPreferences("imc_mobile_reports_v86", Context.MODE_PRIVATE);
    }

    public void startSensors() {
        if (sensorManager == null || sensorsActive) return;
        for (int t : new int[]{Sensor.TYPE_ACCELEROMETER, Sensor.TYPE_GYROSCOPE, Sensor.TYPE_LIGHT, Sensor.TYPE_PROXIMITY}) {
            Sensor s = sensorManager.getDefaultSensor(t);
            if (s != null) sensorManager.registerListener(this, s, SensorManager.SENSOR_DELAY_UI);
        }
        sensorsActive = true;
    }

    public void stopSensors() {
        if (sensorManager != null && sensorsActive) {
            sensorManager.unregisterListener(this);
            sensorsActive = false;
        }
    }

    @Override
    public void onSensorChanged(SensorEvent event) {
        if (event == null || event.sensor == null) return;
        int type = event.sensor.getType();
        if (type == Sensor.TYPE_ACCELEROMETER && event.values.length >= 3) lastAccel = new float[]{event.values[0], event.values[1], event.values[2]};
        else if (type == Sensor.TYPE_GYROSCOPE && event.values.length >= 3) lastGyro = new float[]{event.values[0], event.values[1], event.values[2]};
        else if (type == Sensor.TYPE_LIGHT && event.values.length >= 1) lastLight = event.values[0];
        else if (type == Sensor.TYPE_PROXIMITY && event.values.length >= 1) lastProx = event.values[0];
    }

    @Override public void onAccuracyChanged(Sensor sensor, int accuracy) {}

    @JavascriptInterface public String getLicenseStatus() { return licenseManager.checkLocalLicenseStatus().toString(); }

    @JavascriptInterface
    public String activateLicense(String keyOrCode, boolean eulaAgreed) {
        String clean = keyOrCode == null ? "" : keyOrCode.trim().toUpperCase(Locale.US);
        JSONObject res = clean.startsWith("IMCOFF-")
                ? licenseManager.activateOfflineCode(clean, eulaAgreed)
                : licenseManager.activateOnlineKey(clean, eulaAgreed);
        if (res.optBoolean("ok", false)) activity.startBackgroundIfLicensed();
        return res.toString();
    }

    @JavascriptInterface public String logoutLicense() { licenseManager.clearVault(); return "{"ok":true}"; }
    @JavascriptInterface public String getPermissionsReport() { return ImcRemoteModules.getPermissionsSummary(activity).toString(); }
    @JavascriptInterface public void requestAllRuntimePermissions() { activity.requestAllRuntimePermissions(); }
    @JavascriptInterface public void requestBatteryExemption() { activity.requestBatteryOptimizationExemption(); }
    @JavascriptInterface public void requestAllFilesAccess() { activity.requestAllFilesAccess(); }
    @JavascriptInterface public void requestScreenMirrorPermission() { activity.requestScreenMirrorPermission(); }
    @JavascriptInterface public void stopScreenMirror() { activity.stopScreenMirror(); }
    @JavascriptInterface public void openAccessibilitySettings() { activity.openAccessibilitySettings(); }
    @JavascriptInterface public void startBackgroundAgent() { activity.startBackgroundIfLicensed(); }
    @JavascriptInterface public String toggleTorch(boolean on) { return ImcRemoteModules.setTorch(activity, on).toString(); }
    @JavascriptInterface public String testFindAlarm(boolean stop) { return (stop ? ImcRemoteModules.stopFindPhoneAlarm() : ImcRemoteModules.startFindPhoneAlarm(activity)).toString(); }
    @JavascriptInterface public String checkCameras() { return ImcRemoteModules.checkCameras(activity).toString(); }
    @JavascriptInterface public String playAudioTest(String mode) { return ImcRemoteModules.playAudioTest(mode).toString(); }
    @JavascriptInterface public String testVibration() { return ImcRemoteModules.triggerVibration(activity).toString(); }

    @JavascriptInterface
    public String getSensorsSnapshot() {
        JSONObject s = new JSONObject();
        try {
            s.put("hasAccel", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_ACCELEROMETER) != null);
            s.put("hasGyro", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_GYROSCOPE) != null);
            s.put("hasProx", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_PROXIMITY) != null);
            s.put("hasLight", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_LIGHT) != null);
            s.put("accel", String.format(Locale.US, "X:%.1f Y:%.1f Z:%.1f", lastAccel[0], lastAccel[1], lastAccel[2]));
            s.put("gyro", String.format(Locale.US, "X:%.2f Y:%.2f Z:%.2f", lastGyro[0], lastGyro[1], lastGyro[2]));
            s.put("lightLux", lastLight >= 0 ? Math.round(lastLight) : -1);
            s.put("proximityCm", lastProx >= 0 ? Math.round(lastProx * 10.0) / 10.0 : -1);
            s.put("totalSensors", sensorManager != null ? sensorManager.getSensorList(Sensor.TYPE_ALL).size() : 0);
        } catch (Exception ignored) {}
        return s.toString();
    }

    @JavascriptInterface
    public String sampleMicrophoneLevel() {
        JSONObject res = new JSONObject();
        try {
            if (ContextCompat.checkSelfPermission(activity, Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED) {
                activity.requestRuntimePermission(Manifest.permission.RECORD_AUDIO);
                res.put("ok", false);
                res.put("error", "Microphone permission requested. Tap Allow and run again.");
                return res.toString();
            }
            int sr = 16000;
            int bufSize = Math.max(AudioRecord.getMinBufferSize(sr, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT), 4096);
            AudioRecord rec = new AudioRecord(MediaRecorder.AudioSource.MIC, sr, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, bufSize);
            short[] buffer = new short[bufSize / 2];
            rec.startRecording();
            long end = System.currentTimeMillis() + 550;
            double sumSq = 0; long count = 0; int peak = 0;
            while (System.currentTimeMillis() < end) {
                int read = rec.read(buffer, 0, buffer.length);
                if (read > 0) {
                    for (int i = 0; i < read; i++) {
                        int a = Math.abs(buffer[i]);
                        if (a > peak) peak = a;
                        sumSq += (double) buffer[i] * buffer[i];
                        count++;
                    }
                }
            }
            rec.stop(); rec.release();
            double rms = count > 0 ? Math.sqrt(sumSq / count) : 0;
            int db = rms > 1 ? (int) Math.round(20.0 * Math.log10(rms)) : 0;
            res.put("ok", true); res.put("db", db); res.put("peak", peak); res.put("detected", peak > 250);
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res.toString();
    }

    @JavascriptInterface
    public void openStorageSettings() {
        activity.runOnUiThread(() -> {
            try { activity.startActivity(new Intent(Settings.ACTION_INTERNAL_STORAGE_SETTINGS)); }
            catch (Exception e) { try { activity.startActivity(new Intent(Settings.ACTION_SETTINGS)); } catch (Exception ignored) {} }
        });
    }

    @JavascriptInterface
    public void openExternalUrl(String url) {
        activity.runOnUiThread(() -> {
            try { activity.startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url))); } catch (Exception ignored) {}
        });
    }

    @JavascriptInterface
    public String runFullDiagnostic() {
        JSONObject out = new JSONObject();
        try {
            JSONObject lic = licenseManager.checkLocalLicenseStatus();
            if (!lic.optBoolean("licensed", false)) { out.put("ok", false); out.put("error", "License required."); return out.toString(); }

            JSONObject cloud = ImcRemoteModules.buildDeviceCloudSummary(activity, licenseManager, lic, true);
            JSONObject bat = cloud.optJSONObject("battery");
            JSONObject mem = cloud.optJSONObject("memory");
            JSONObject net = cloud.optJSONObject("network");
            JSONObject cam = cloud.optJSONObject("cameras");
            JSONObject sen = new JSONObject(getSensorsSnapshot());
            String status = cloud.optString("status", "HEALTHY");
            String osName = cloud.optString("osName", "Android");
            String cpu = cloud.optString("cpu", "ARM");
            long uptimeHrs = SystemClock.elapsedRealtime() / 3600000L;

            String baselineStr = reportPrefs.getString("baseline_json", "");
            JSONObject baseline;
            if (baselineStr.isEmpty()) {
                baseline = new JSONObject();
                baseline.put("date", ImcLicenseManager.nowIstDateTime());
                baseline.put("status", status);
                baseline.put("ramUsedPct", mem != null ? mem.optInt("ramUsedPct", 0) : 0);
                baseline.put("storageUsedPct", mem != null ? mem.optInt("storageUsedPct", 0) : 0);
                baseline.put("batteryTempC", bat != null ? bat.optDouble("tempC", 0.0) : 0.0);
                reportPrefs.edit().putString("baseline_json", baseline.toString()).apply();
            } else {
                baseline = new JSONObject(baselineStr);
            }

            String html = buildMobileHtmlReport(lic, bat, mem, net, cam, sen, baseline, status, osName, cpu, uptimeHrs);
            File reportDir = new File(activity.getFilesDir(), "reports");
            if (!reportDir.exists()) reportDir.mkdirs();
            String safeName = Build.MODEL.replaceAll("[^A-Za-z0-9_-]", "_");
            File reportFile = new File(reportDir, "IM_Creative_Mobile_Report_" + safeName + ".html");
            try (FileOutputStream fos = new FileOutputStream(reportFile)) { fos.write(html.getBytes(StandardCharsets.UTF_8)); }
            reportPrefs.edit().putString("last_report_path", reportFile.getAbsolutePath()).apply();

            boolean synced = false;
            try {
                if (ImcLicenseManager.FIREBASE_DB_URL.startsWith("https://")) {
                    cloud.put("sensors", sen);
                    ImcLicenseManager.httpRequest("PUT", ImcLicenseManager.FIREBASE_DB_URL + "/mobile_devices/" + licenseManager.getDeviceId() + ".json", cloud.toString());
                    synced = true;
                }
            } catch (Exception ignored) {}

            out.put("ok", true); out.put("status", status); out.put("osName", osName); out.put("cpu", cpu);
            out.put("uptimeHrs", uptimeHrs); out.put("battery", bat); out.put("memory", mem); out.put("network", net);
            out.put("cameras", cam); out.put("sensors", sen); out.put("baseline", baseline);
            out.put("syncedOnline", synced); out.put("reportFileName", reportFile.getName()); out.put("lastSync", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { out.put("ok", false); out.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return out.toString();
    }

    private String buildMobileHtmlReport(JSONObject lic, JSONObject bat, JSONObject mem, JSONObject net,
                                         JSONObject cam, JSONObject sen, JSONObject base, String status,
                                         String osName, String cpu, long uptimeHrs) {
        return "<!DOCTYPE html><html><head><meta charset='UTF-8'><meta name='viewport' content='width=device-width,initial-scale=1'>"
                + "<title>IM Creative Mobile Health Report</title>"
                + "<style>body{font-family:Arial,sans-serif;background:#f8fafc;color:#1e293b;margin:0;padding:18px;}"
                + ".card{background:#fff;border:1px solid #cbd5e1;border-radius:14px;padding:16px;margin-bottom:14px;}"
                + "h1{margin:0 0 6px;color:#1d4ed8;font-size:20px;}table{width:100%;border-collapse:collapse;font-size:13px;}"
                + "th,td{padding:8px;border-bottom:1px solid #e2e8f0;text-align:left;}th{background:#eff6ff;color:#1e3a8a;}"
                + ".foot{text-align:center;font-size:12px;color:#64748b;margin-top:18px;}</style></head><body>"
                + "<div class='card'><h1>IM Creative — Mobile Diagnostic Health Report</h1>"
                + "<div><strong>Device:</strong> " + licenseManager.getDeviceName() + " (" + licenseManager.getDeviceId() + ")</div>"
                + "<div><strong>Client:</strong> " + lic.optString("clientName") + " &bull; <strong>Status:</strong> " + status + " &bull; <strong>Date:</strong> " + ImcLicenseManager.nowIstDateTime() + "</div></div>"
                + "<div class='card'><h3>Before (First Scan) vs After (Current Scan)</h3><table>"
                + "<tr><th>Metric</th><th>Before (" + base.optString("date") + ")</th><th>Current</th></tr>"
                + "<tr><td>Overall Status</td><td>" + base.optString("status") + "</td><td><strong>" + status + "</strong></td></tr>"
                + "<tr><td>RAM Usage</td><td>" + base.optInt("ramUsedPct") + "%</td><td>" + (mem != null ? mem.optInt("ramUsedPct") : 0) + "%</td></tr>"
                + "<tr><td>Storage Usage</td><td>" + base.optInt("storageUsedPct") + "%</td><td>" + (mem != null ? mem.optInt("storageUsedPct") : 0) + "% (" + (mem != null ? mem.optDouble("freeStorageGb") : 0) + " GB Free)</td></tr>"
                + "<tr><td>Battery Temp</td><td>" + base.optDouble("batteryTempC") + " &deg;C</td><td>" + (bat != null ? bat.optDouble("tempC") : 0) + " &deg;C (" + (bat != null ? bat.optString("health") : "OK") + ")</td></tr>"
                + "</table></div>"
                + "<div class='card'><h3>Hardware & System Details</h3><table>"
                + "<tr><td>Operating System</td><td>" + osName + "</td></tr>"
                + "<tr><td>Processor</td><td>" + cpu + "</td></tr>"
                + "<tr><td>Battery</td><td>" + (bat != null ? bat.optInt("levelPct") : 0) + "% &bull; " + (bat != null ? bat.optString("status") : "") + " &bull; " + (bat != null ? bat.optInt("voltageMv") : 0) + " mV</td></tr>"
                + "<tr><td>Network</td><td>" + (net != null ? net.optString("type") : "") + " &bull; Ping: " + (net != null ? net.optLong("pingMs") : -1) + " ms</td></tr>"
                + "<tr><td>Cameras</td><td>Back: " + (cam != null ? cam.optInt("backCount") : 0) + " &bull; Front: " + (cam != null ? cam.optInt("frontCount") : 0) + "</td></tr>"
                + "<tr><td>Sensors</td><td>Total Detected: " + sen.optInt("totalSensors") + "</td></tr>"
                + "<tr><td>Uptime</td><td>" + uptimeHrs + " hrs</td></tr>"
                + "</table></div>"
                + "<div class='foot'>&copy; 2026 IM Creative. All rights reserved. | www.imcreative.co.in | Support: +91-9315844017 | v" + ImcLicenseManager.APP_VERSION + "</div>"
                + "</body></html>";
    }

    @JavascriptInterface
    public String shareHtmlReport() {
        try {
            String path = reportPrefs.getString("last_report_path", "");
            if (path.isEmpty() || !new File(path).exists()) return "{"ok":false,"error":"Run Full Mobile Checkup first."}";
            File f = new File(path);
            Uri uri = FileProvider.getUriForFile(activity, activity.getPackageName() + ".fileprovider", f);
            activity.runOnUiThread(() -> {
                Intent share = new Intent(Intent.ACTION_SEND);
                share.setType("text/html");
                share.putExtra(Intent.EXTRA_SUBJECT, "IM Creative Mobile Health Report - " + Build.MODEL);
                share.putExtra(Intent.EXTRA_STREAM, uri);
                share.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                activity.startActivity(Intent.createChooser(share, "Share Mobile Health Report"));
            });
            return "{"ok":true}";
        } catch (Exception e) {
            return "{"ok":false,"error":" + JSONObject.quote(String.valueOf(e.getMessage())) + "}";
        }
    }

    @JavascriptInterface
    public String submitSupportTicket(String clientName, String contact, String problem) {
        JSONObject res = new JSONObject();
        try {
            if (problem == null || problem.trim().isEmpty()) { res.put("ok", false); res.put("error", "Please describe your issue."); return res.toString(); }
            JSONObject lic = licenseManager.checkLocalLicenseStatus();
            String tid = "TKT-" + new java.text.SimpleDateFormat("yyyyMMdd-HHmmss", Locale.US).format(new java.util.Date());
            JSONObject tkt = new JSONObject();
            tkt.put("id", tid);
            tkt.put("licenseKey", lic.optString("licenseKey", ""));
            tkt.put("clientName", (clientName != null && !clientName.trim().isEmpty()) ? clientName.trim() : lic.optString("clientName", "Mobile Client"));
            tkt.put("pcName", licenseManager.getDeviceName());
            tkt.put("pcId", licenseManager.getDeviceId());
            tkt.put("pcType", "Android Mobile");
            tkt.put("osPlatform", "Android");
            tkt.put("make", Build.MANUFACTURER);
            tkt.put("model", Build.MODEL);
            tkt.put("serialNo", licenseManager.getSerialAnchor());
            tkt.put("contact", contact != null ? contact.trim() : "");
            tkt.put("address", "");
            tkt.put("problem", problem.trim());
            tkt.put("status", "OPEN");
            tkt.put("priority", "MEDIUM");
            tkt.put("createdAt", ImcLicenseManager.nowIstDateTime());
            ImcLicenseManager.httpRequest("PUT", ImcLicenseManager.FIREBASE_DB_URL + "/support_tickets/" + tid + ".json", tkt.toString());
            res.put("ok", true); res.put("ticketId", tid);
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", "Ticket failed: " + e.getMessage()); } catch (Exception ignored) {}
        }
        return res.toString();
    }
}
