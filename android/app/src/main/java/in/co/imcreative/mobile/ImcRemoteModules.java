package in.co.imcreative.mobile;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.ActivityManager;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.ContentResolver;
import android.content.ContentUris;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.ImageFormat;
import android.hardware.camera2.CameraCaptureSession;
import android.hardware.camera2.CameraCharacteristics;
import android.hardware.camera2.CameraDevice;
import android.hardware.camera2.CameraManager;
import android.hardware.camera2.CaptureRequest;
import android.location.Location;
import android.location.LocationManager;
import android.media.AudioAttributes;
import android.media.AudioFormat;
import android.media.AudioManager;
import android.media.AudioTrack;
import android.media.Image;
import android.media.ImageReader;
import android.net.ConnectivityManager;
import android.net.NetworkCapabilities;
import android.net.Uri;
import android.net.wifi.WifiInfo;
import android.net.wifi.WifiManager;
import android.os.BatteryManager;
import android.os.Build;
import android.os.Environment;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.Looper;
import android.os.PowerManager;
import android.os.StatFs;
import android.os.SystemClock;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.os.VibratorManager;
import android.provider.CallLog;
import android.provider.ContactsContract;
import android.provider.MediaStore;
import android.provider.Telephony;
import android.telephony.SmsManager;
import android.util.Base64;
import android.widget.Toast;

import androidx.annotation.NonNull;
import androidx.core.content.ContextCompat;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.Date;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.concurrent.atomic.AtomicReference;

public class ImcRemoteModules {
    private static final AtomicBoolean alarmRunning = new AtomicBoolean(false);

    public static boolean hasPerm(Context ctx, String perm) {
        return ContextCompat.checkSelfPermission(ctx, perm) == PackageManager.PERMISSION_GRANTED;
    }

    public static boolean hasMediaImagesPerm(Context ctx) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            return hasPerm(ctx, Manifest.permission.READ_MEDIA_IMAGES);
        }
        return hasPerm(ctx, Manifest.permission.READ_EXTERNAL_STORAGE);
    }

    public static boolean hasMediaVideoPerm(Context ctx) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            return hasPerm(ctx, Manifest.permission.READ_MEDIA_VIDEO);
        }
        return hasPerm(ctx, Manifest.permission.READ_EXTERNAL_STORAGE);
    }

    public static boolean hasMediaAudioPerm(Context ctx) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            return hasPerm(ctx, Manifest.permission.READ_MEDIA_AUDIO);
        }
        return hasPerm(ctx, Manifest.permission.READ_EXTERNAL_STORAGE);
    }

    public static boolean isIgnoringBatteryOptimizations(Context ctx) {
        try {
            PowerManager pm = (PowerManager) ctx.getSystemService(Context.POWER_SERVICE);
            return pm != null && pm.isIgnoringBatteryOptimizations(ctx.getPackageName());
        } catch (Exception e) {
            return false;
        }
    }

    public static boolean hasAllFilesAccess(Context ctx) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
            return Environment.isExternalStorageManager();
        }
        return hasPerm(ctx, Manifest.permission.READ_EXTERNAL_STORAGE);
    }

    public static JSONObject getPermissionsSummary(Context ctx) {
        JSONObject p = new JSONObject();
        try {
            boolean notif = Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU || hasPerm(ctx, Manifest.permission.POST_NOTIFICATIONS);
            p.put("notifications", notif);
            p.put("camera", hasPerm(ctx, Manifest.permission.CAMERA));
            p.put("microphone", hasPerm(ctx, Manifest.permission.RECORD_AUDIO));
            p.put("location", hasPerm(ctx, Manifest.permission.ACCESS_FINE_LOCATION) || hasPerm(ctx, Manifest.permission.ACCESS_COARSE_LOCATION));
            p.put("contacts", hasPerm(ctx, Manifest.permission.READ_CONTACTS));
            p.put("calls", hasPerm(ctx, Manifest.permission.READ_CALL_LOG));
            p.put("sms", hasPerm(ctx, Manifest.permission.READ_SMS));
            p.put("media", hasMediaImagesPerm(ctx));
            p.put("allFiles", hasAllFilesAccess(ctx));
            p.put("batteryUnrestricted", isIgnoringBatteryOptimizations(ctx));
            p.put("mirrorReady", ImcBackgroundService.isMirrorReady());
            p.put("accessibilityEnabled", ImcRemoteAccessibilityService.isConnected());
            p.put("backgroundRunning", ImcBackgroundService.isRunning());
        } catch (Exception ignored) {}
        return p;
    }

    public static JSONObject readBatteryInfo(Context ctx) {
        JSONObject b = new JSONObject();
        try {
            Intent intent = ctx.registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
            int level = intent != null ? intent.getIntExtra(BatteryManager.EXTRA_LEVEL, -1) : -1;
            int scale = intent != null ? intent.getIntExtra(BatteryManager.EXTRA_SCALE, 100) : 100;
            int pct = (level >= 0 && scale > 0) ? Math.round((level * 100f) / scale) : -1;
            int tempTenths = intent != null ? intent.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, 0) : 0;
            double tempC = tempTenths / 10.0;
            int voltMv = intent != null ? intent.getIntExtra(BatteryManager.EXTRA_VOLTAGE, 0) : 0;
            int healthInt = intent != null ? intent.getIntExtra(BatteryManager.EXTRA_HEALTH, BatteryManager.BATTERY_HEALTH_UNKNOWN) : BatteryManager.BATTERY_HEALTH_UNKNOWN;
            int statusInt = intent != null ? intent.getIntExtra(BatteryManager.EXTRA_STATUS, BatteryManager.BATTERY_STATUS_UNKNOWN) : BatteryManager.BATTERY_STATUS_UNKNOWN;
            String tech = intent != null ? intent.getStringExtra(BatteryManager.EXTRA_TECHNOLOGY) : "Li-ion";

            String health;
            switch (healthInt) {
                case BatteryManager.BATTERY_HEALTH_GOOD: health = "Good"; break;
                case BatteryManager.BATTERY_HEALTH_OVERHEAT: health = "Overheat"; break;
                case BatteryManager.BATTERY_HEALTH_DEAD: health = "Dead"; break;
                case BatteryManager.BATTERY_HEALTH_OVER_VOLTAGE: health = "Over Voltage"; break;
                case BatteryManager.BATTERY_HEALTH_COLD: health = "Cold"; break;
                default: health = "Normal"; break;
            }
            String status = (statusInt == BatteryManager.BATTERY_STATUS_CHARGING) ? "Charging"
                    : (statusInt == BatteryManager.BATTERY_STATUS_FULL ? "Full" : "Discharging");

            b.put("levelPct", pct);
            b.put("tempC", Math.round(tempC * 10.0) / 10.0);
            b.put("voltageMv", voltMv);
            b.put("health", health);
            b.put("status", status);
            b.put("charging", statusInt == BatteryManager.BATTERY_STATUS_CHARGING || statusInt == BatteryManager.BATTERY_STATUS_FULL);
            b.put("technology", tech != null ? tech : "Li-ion");
        } catch (Exception ignored) {}
        return b;
    }

    public static JSONObject readMemoryAndStorage(Context ctx) {
        JSONObject m = new JSONObject();
        try {
            ActivityManager am = (ActivityManager) ctx.getSystemService(Context.ACTIVITY_SERVICE);
            ActivityManager.MemoryInfo mi = new ActivityManager.MemoryInfo();
            if (am != null) am.getMemoryInfo(mi);
            double totalRamGb = mi.totalMem / (1024.0 * 1024.0 * 1024.0);
            double availRamGb = mi.availMem / (1024.0 * 1024.0 * 1024.0);
            int ramUsedPct = totalRamGb > 0 ? (int) Math.round(((totalRamGb - availRamGb) / totalRamGb) * 100.0) : 0;

            StatFs stat = new StatFs(Environment.getDataDirectory().getPath());
            double totalDiskGb = stat.getTotalBytes() / (1024.0 * 1024.0 * 1024.0);
            double freeDiskGb = stat.getAvailableBytes() / (1024.0 * 1024.0 * 1024.0);
            int diskUsedPct = totalDiskGb > 0 ? (int) Math.round(((totalDiskGb - freeDiskGb) / totalDiskGb) * 100.0) : 0;

            m.put("totalRamGb", Math.round(totalRamGb * 10.0) / 10.0);
            m.put("availRamGb", Math.round(availRamGb * 10.0) / 10.0);
            m.put("ramUsedPct", ramUsedPct);
            m.put("totalStorageGb", Math.round(totalDiskGb * 10.0) / 10.0);
            m.put("freeStorageGb", Math.round(freeDiskGb * 10.0) / 10.0);
            m.put("storageUsedPct", diskUsedPct);
        } catch (Exception ignored) {}
        return m;
    }

    public static JSONObject readNetworkInfo(Context ctx, boolean measurePing) {
        JSONObject n = new JSONObject();
        try {
            String type = "Offline";
            ConnectivityManager cm = (ConnectivityManager) ctx.getSystemService(Context.CONNECTIVITY_SERVICE);
            if (cm != null && cm.getActiveNetwork() != null) {
                NetworkCapabilities nc = cm.getNetworkCapabilities(cm.getActiveNetwork());
                if (nc != null) {
                    if (nc.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)) type = "Wi-Fi";
                    else if (nc.hasTransport(NetworkCapabilities.TRANSPORT_CELLULAR)) type = "Mobile Data (4G/5G)";
                    else if (nc.hasTransport(NetworkCapabilities.TRANSPORT_ETHERNET)) type = "Ethernet";
                    else type = "Connected";
                }
            }
            int rssi = 0, linkSpeed = 0, freqMhz = 0;
            try {
                WifiManager wm = (WifiManager) ctx.getApplicationContext().getSystemService(Context.WIFI_SERVICE);
                if (wm != null) {
                    WifiInfo wi = wm.getConnectionInfo();
                    if (wi != null) {
                        rssi = wi.getRssi();
                        linkSpeed = wi.getLinkSpeed();
                        freqMhz = wi.getFrequency();
                    }
                }
            } catch (Exception ignored) {}

            long pingMs = -1;
            if (measurePing && !"Offline".equals(type)) {
                long t0 = System.currentTimeMillis();
                try (Socket s = new Socket()) {
                    s.connect(new InetSocketAddress("1.1.1.1", 443), 2500);
                    pingMs = System.currentTimeMillis() - t0;
                } catch (Exception e) {
                    pingMs = -1;
                }
            }

            n.put("type", type);
            n.put("rssiDbm", rssi);
            n.put("linkSpeedMbps", linkSpeed);
            n.put("frequencyMhz", freqMhz);
            n.put("pingMs", pingMs);
        } catch (Exception ignored) {}
        return n;
    }

    public static JSONObject checkCameras(Context ctx) {
        JSONObject res = new JSONObject();
        try {
            CameraManager cm = (CameraManager) ctx.getSystemService(Context.CAMERA_SERVICE);
            int frontCount = 0, backCount = 0;
            boolean hasFlash = false;
            JSONArray list = new JSONArray();
            if (cm != null) {
                for (String id : cm.getCameraIdList()) {
                    CameraCharacteristics cc = cm.getCameraCharacteristics(id);
                    Integer facing = cc.get(CameraCharacteristics.LENS_FACING);
                    Boolean flash = cc.get(CameraCharacteristics.FLASH_INFO_AVAILABLE);
                    if (Boolean.TRUE.equals(flash)) hasFlash = true;
                    String label = (facing != null && facing == CameraCharacteristics.LENS_FACING_FRONT) ? "Front Camera" : "Back Camera";
                    if ("Front Camera".equals(label)) frontCount++; else backCount++;
                    JSONObject item = new JSONObject();
                    item.put("id", id);
                    item.put("facing", label);
                    item.put("flash", Boolean.TRUE.equals(flash));
                    list.put(item);
                }
            }
            res.put("ok", true);
            res.put("frontCount", frontCount);
            res.put("backCount", backCount);
            res.put("hasFlash", hasFlash);
            res.put("cameras", list);
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject buildDeviceCloudSummary(Context ctx, ImcLicenseManager licMgr, JSONObject lic, boolean measurePing) {
        JSONObject cloud = new JSONObject();
        try {
            JSONObject bat = readBatteryInfo(ctx);
            JSONObject mem = readMemoryAndStorage(ctx);
            JSONObject net = readNetworkInfo(ctx, measurePing);
            JSONObject cam = checkCameras(ctx);

            int ramPct = mem.optInt("ramUsedPct", 0);
            int diskPct = mem.optInt("storageUsedPct", 0);
            double batTemp = bat.optDouble("tempC", 30.0);
            String batHealth = bat.optString("health", "Good");

            String status = "HEALTHY";
            if (diskPct >= 92 || batTemp >= 44.0 || "Dead".equalsIgnoreCase(batHealth) || "Overheat".equalsIgnoreCase(batHealth)) {
                status = "CRITICAL";
            } else if (diskPct >= 82 || ramPct >= 85 || batTemp >= 39.5) {
                status = "WARNING";
            }

            long uptimeHrs = SystemClock.elapsedRealtime() / 3600000L;
            String osName = "Android " + Build.VERSION.RELEASE + " (API " + Build.VERSION.SDK_INT + ")";
            String cpu = Runtime.getRuntime().availableProcessors() + " Cores • " + (Build.SUPPORTED_ABIS.length > 0 ? Build.SUPPORTED_ABIS[0] : "ARM64");
            String ramSummary = mem.optDouble("totalRamGb") + " GB RAM (" + ramPct + "% Used) | Free Storage: " + mem.optDouble("freeStorageGb") + "/" + mem.optDouble("totalStorageGb") + " GB";
            String netSummary = net.optString("type")
                    + (net.optLong("pingMs", -1) >= 0 ? (" • Ping " + net.optLong("pingMs") + "ms") : "")
                    + (net.optInt("linkSpeedMbps", 0) > 0 ? (" • " + net.optInt("linkSpeedMbps") + " Mbps") : "");

            PowerManager pm = (PowerManager) ctx.getSystemService(Context.POWER_SERVICE);
            boolean screenOn = pm == null || pm.isInteractive();

            cloud.put("deviceId", licMgr.getDeviceId());
            cloud.put("pcId", licMgr.getDeviceId());
            cloud.put("licenseKey", lic.optString("licenseKey", ""));
            cloud.put("clientName", lic.optString("clientName", "Licensed Client"));
            cloud.put("expiresAt", lic.optString("expiresAt", "LIFETIME"));
            cloud.put("appVersion", "v" + ImcLicenseManager.APP_VERSION);
            cloud.put("osPlatform", "Android");
            cloud.put("deviceType", "Android Mobile");
            cloud.put("deviceName", licMgr.getDeviceName());
            cloud.put("make", Build.MANUFACTURER);
            cloud.put("model", Build.MODEL);
            cloud.put("serialNo", licMgr.getSerialAnchor());
            cloud.put("osName", osName);
            cloud.put("cpu", cpu);
            cloud.put("uptimeHrs", uptimeHrs);
            cloud.put("display", ctx.getResources().getDisplayMetrics().widthPixels + "x" + ctx.getResources().getDisplayMetrics().heightPixels);
            cloud.put("ramSummary", ramSummary);
            cloud.put("networkSummary", netSummary);
            cloud.put("status", status);
            cloud.put("battery", bat);
            cloud.put("memory", mem);
            cloud.put("network", net);
            cloud.put("cameras", cam);
            cloud.put("permissions", getPermissionsSummary(ctx));
            cloud.put("screenOn", screenOn);
            cloud.put("mirrorReady", ImcBackgroundService.isMirrorReady());
            cloud.put("accessibilityEnabled", ImcRemoteAccessibilityService.isConnected());
            cloud.put("clientOnline", true);
            cloud.put("clientHeartbeatMs", System.currentTimeMillis());
            cloud.put("lastSync", ImcLicenseManager.nowIstDateTime());
        } catch (Exception ignored) {}
        return cloud;
    }

    public static JSONObject listFiles(String rawPath) {
        JSONObject res = new JSONObject();
        try {
            File root = Environment.getExternalStorageDirectory();
            String rootPath = root != null ? root.getAbsolutePath() : "/storage/emulated/0";
            String targetPath = (rawPath == null || rawPath.trim().isEmpty()) ? rootPath : rawPath.trim();
            File dir = new File(targetPath);
            if (!dir.exists() || !dir.isDirectory()) {
                dir = new File(rootPath);
                targetPath = dir.getAbsolutePath();
            }
            File[] children = dir.listFiles();
            JSONArray arr = new JSONArray();
            if (children != null) {
                Arrays.sort(children, (a, b) -> {
                    if (a.isDirectory() != b.isDirectory()) return a.isDirectory() ? -1 : 1;
                    return a.getName().compareToIgnoreCase(b.getName());
                });
                int limit = Math.min(children.length, 150);
                SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm", Locale.US);
                for (int i = 0; i < limit; i++) {
                    File f = children[i];
                    JSONObject item = new JSONObject();
                    item.put("name", f.getName());
                    item.put("path", f.getAbsolutePath());
                    item.put("isDir", f.isDirectory());
                    item.put("size", f.isDirectory() ? 0L : f.length());
                    item.put("modified", sdf.format(new Date(f.lastModified())));
                    arr.put(item);
                }
            }
            res.put("ok", true);
            res.put("path", targetPath);
            res.put("rootPath", rootPath);
            res.put("parentPath", dir.getParent() != null ? dir.getParent() : rootPath);
            res.put("items", arr);
            res.put("count", arr.length());
            res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", "Files access error: " + e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject readFileBase64(String filePath) {
        JSONObject res = new JSONObject();
        try {
            File f = new File(filePath);
            if (!f.exists() || !f.isFile()) {
                res.put("ok", false);
                res.put("error", "File not found.");
                return res;
            }
            long maxBytes = 1800 * 1024L;
            if (f.length() > maxBytes) {
                res.put("ok", false);
                res.put("error", "File > 1.8 MB (" + (f.length() / 1024) + " KB). Pick a smaller file for instant cloud transfer.");
                return res;
            }
            byte[] buf = new byte[(int) f.length()];
            try (FileInputStream fis = new FileInputStream(f)) {
                int off = 0;
                while (off < buf.length) {
                    int r = fis.read(buf, off, buf.length - off);
                    if (r < 0) break;
                    off += r;
                }
            }
            res.put("ok", true);
            res.put("name", f.getName());
            res.put("path", f.getAbsolutePath());
            res.put("size", f.length());
            res.put("contentB64", Base64.encodeToString(buf, Base64.NO_WRAP));
            res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", "Download failed: " + e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject pushFileToDownloads(Context ctx, String fileName, String contentB64, String textContent) {
        JSONObject res = new JSONObject();
        try {
            String safeName = (fileName == null || fileName.trim().isEmpty())
                    ? ("IMC_Transfer_" + System.currentTimeMillis() + ".txt")
                    : fileName.trim().replaceAll("[^A-Za-z0-9._-]", "_");
            File baseDir = Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS);
            File imcDir = new File(baseDir, "IM_Creative");
            if (!imcDir.exists() && !imcDir.mkdirs()) {
                imcDir = new File(ctx.getFilesDir(), "downloads");
                imcDir.mkdirs();
            }
            File out = new File(imcDir, safeName);
            byte[] bytes = (contentB64 != null && !contentB64.isEmpty())
                    ? Base64.decode(contentB64, Base64.DEFAULT)
                    : (textContent != null ? textContent.getBytes(StandardCharsets.UTF_8) : new byte[0]);
            try (FileOutputStream fos = new FileOutputStream(out)) {
                fos.write(bytes);
            }
            res.put("ok", true);
            res.put("savedPath", out.getAbsolutePath());
            res.put("size", bytes.length);
            res.put("message", "Saved on phone: " + out.getAbsolutePath());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", "Save failed: " + e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject listPhotos(Context ctx, int limit) {
        JSONObject res = new JSONObject();
        try {
            if (!hasMediaImagesPerm(ctx)) {
                res.put("ok", false);
                res.put("error", "Photos permission not granted. Tap Grant Permissions inside IMC Mobile App.");
                return res;
            }
            int cap = Math.max(6, Math.min(limit <= 0 ? 24 : limit, 40));
            JSONArray arr = new JSONArray();
            ContentResolver cr = ctx.getContentResolver();
            String[] proj = new String[]{MediaStore.Images.Media._ID, MediaStore.Images.Media.DISPLAY_NAME, MediaStore.Images.Media.SIZE, MediaStore.Images.Media.DATE_MODIFIED};
            try (Cursor cur = cr.query(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, proj, null, null, MediaStore.Images.Media.DATE_MODIFIED + " DESC")) {
                if (cur != null) {
                    int idxId = cur.getColumnIndexOrThrow(MediaStore.Images.Media._ID);
                    int idxName = cur.getColumnIndexOrThrow(MediaStore.Images.Media.DISPLAY_NAME);
                    int idxSize = cur.getColumnIndexOrThrow(MediaStore.Images.Media.SIZE);
                    int idxDate = cur.getColumnIndexOrThrow(MediaStore.Images.Media.DATE_MODIFIED);
                    SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm", Locale.US);
                    int count = 0;
                    while (cur.moveToNext() && count < cap) {
                        long id = cur.getLong(idxId);
                        Uri uri = ContentUris.withAppendedId(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, id);
                        JSONObject item = new JSONObject();
                        item.put("id", id);
                        item.put("name", cur.getString(idxName) != null ? cur.getString(idxName) : ("IMG_" + id + ".jpg"));
                        item.put("size", cur.getLong(idxSize));
                        item.put("date", sdf.format(new Date(cur.getLong(idxDate) * 1000L)));
                        item.put("thumbB64", decodeScaledBase64(cr, uri, 180, 58));
                        arr.put(item);
                        count++;
                    }
                }
            }
            res.put("ok", true);
            res.put("items", arr);
            res.put("count", arr.length());
            res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject getPhotoFull(Context ctx, long id) {
        JSONObject res = new JSONObject();
        try {
            Uri uri = ContentUris.withAppendedId(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, id);
            String imgB64 = decodeScaledBase64(ctx.getContentResolver(), uri, 1080, 74);
            if (imgB64.isEmpty()) {
                res.put("ok", false); res.put("error", "Could not decode photo."); return res;
            }
            res.put("ok", true);
            res.put("id", id);
            res.put("imageB64", imgB64);
            res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    private static String decodeScaledBase64(ContentResolver cr, Uri uri, int maxDim, int quality) {
        try {
            BitmapFactory.Options bounds = new BitmapFactory.Options();
            bounds.inJustDecodeBounds = true;
            try (InputStream is = cr.openInputStream(uri)) {
                if (is == null) return "";
                BitmapFactory.decodeStream(is, null, bounds);
            }
            int sample = 1;
            int maxSrc = Math.max(bounds.outWidth, bounds.outHeight);
            while (maxSrc / sample > maxDim * 2) sample *= 2;
            BitmapFactory.Options opts = new BitmapFactory.Options();
            opts.inSampleSize = sample;
            Bitmap bmp;
            try (InputStream is2 = cr.openInputStream(uri)) {
                if (is2 == null) return "";
                bmp = BitmapFactory.decodeStream(is2, null, opts);
            }
            if (bmp == null) return "";
            int w = bmp.getWidth(), h = bmp.getHeight();
            if (Math.max(w, h) > maxDim) {
                float sc = maxDim / (float) Math.max(w, h);
                Bitmap scaled = Bitmap.createScaledBitmap(bmp, Math.max(1, Math.round(w * sc)), Math.max(1, Math.round(h * sc)), true);
                if (scaled != bmp) bmp.recycle();
                bmp = scaled;
            }
            ByteArrayOutputStream baos = new ByteArrayOutputStream();
            bmp.compress(Bitmap.CompressFormat.JPEG, quality, baos);
            bmp.recycle();
            return Base64.encodeToString(baos.toByteArray(), Base64.NO_WRAP);
        } catch (Exception e) {
            return "";
        }
    }

    public static JSONObject listVideos(Context ctx, int limit) {
        JSONObject res = new JSONObject();
        try {
            if (!hasMediaVideoPerm(ctx)) {
                res.put("ok", false); res.put("error", "Videos permission not granted."); return res;
            }
            int cap = Math.max(10, Math.min(limit <= 0 ? 40 : limit, 80));
            JSONArray arr = new JSONArray();
            String[] proj = new String[]{MediaStore.Video.Media.DISPLAY_NAME, MediaStore.Video.Media.SIZE, MediaStore.Video.Media.DURATION, MediaStore.Video.Media.DATE_MODIFIED};
            try (Cursor cur = ctx.getContentResolver().query(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, proj, null, null, MediaStore.Video.Media.DATE_MODIFIED + " DESC")) {
                if (cur != null) {
                    int iN = cur.getColumnIndexOrThrow(MediaStore.Video.Media.DISPLAY_NAME);
                    int iS = cur.getColumnIndexOrThrow(MediaStore.Video.Media.SIZE);
                    int iD = cur.getColumnIndexOrThrow(MediaStore.Video.Media.DURATION);
                    int iM = cur.getColumnIndexOrThrow(MediaStore.Video.Media.DATE_MODIFIED);
                    SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm", Locale.US);
                    int count = 0;
                    while (cur.moveToNext() && count < cap) {
                        JSONObject item = new JSONObject();
                        item.put("name", cur.getString(iN));
                        item.put("size", cur.getLong(iS));
                        item.put("durationSec", cur.getLong(iD) / 1000L);
                        item.put("date", sdf.format(new Date(cur.getLong(iM) * 1000L)));
                        arr.put(item);
                        count++;
                    }
                }
            }
            res.put("ok", true); res.put("items", arr); res.put("count", arr.length()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject listMusic(Context ctx, int limit) {
        JSONObject res = new JSONObject();
        try {
            if (!hasMediaAudioPerm(ctx)) {
                res.put("ok", false); res.put("error", "Music/Audio permission not granted."); return res;
            }
            int cap = Math.max(10, Math.min(limit <= 0 ? 50 : limit, 100));
            JSONArray arr = new JSONArray();
            String[] proj = new String[]{MediaStore.Audio.Media.TITLE, MediaStore.Audio.Media.ARTIST, MediaStore.Audio.Media.DURATION, MediaStore.Audio.Media.SIZE, MediaStore.Audio.Media.IS_RINGTONE};
            try (Cursor cur = ctx.getContentResolver().query(MediaStore.Audio.Media.EXTERNAL_CONTENT_URI, proj, null, null, MediaStore.Audio.Media.DATE_MODIFIED + " DESC")) {
                if (cur != null) {
                    int iT = cur.getColumnIndexOrThrow(MediaStore.Audio.Media.TITLE);
                    int iA = cur.getColumnIndexOrThrow(MediaStore.Audio.Media.ARTIST);
                    int iD = cur.getColumnIndexOrThrow(MediaStore.Audio.Media.DURATION);
                    int iS = cur.getColumnIndexOrThrow(MediaStore.Audio.Media.SIZE);
                    int iR = cur.getColumnIndexOrThrow(MediaStore.Audio.Media.IS_RINGTONE);
                    int count = 0;
                    while (cur.moveToNext() && count < cap) {
                        JSONObject item = new JSONObject();
                        item.put("title", cur.getString(iT));
                        item.put("artist", cur.getString(iA));
                        item.put("durationSec", cur.getLong(iD) / 1000L);
                        item.put("size", cur.getLong(iS));
                        item.put("isRingtone", cur.getInt(iR) != 0);
                        arr.put(item);
                        count++;
                    }
                }
            }
            res.put("ok", true); res.put("items", arr); res.put("count", arr.length()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject listInstalledApps(Context ctx, boolean includeSystem) {
        JSONObject res = new JSONObject();
        try {
            PackageManager pm = ctx.getPackageManager();
            List<ApplicationInfo> apps = pm.getInstalledApplications(PackageManager.GET_META_DATA);
            List<JSONObject> rows = new ArrayList<>();
            for (ApplicationInfo ai : apps) {
                boolean isSys = (ai.flags & ApplicationInfo.FLAG_SYSTEM) != 0;
                if (isSys && !includeSystem) continue;
                String label = String.valueOf(pm.getApplicationLabel(ai));
                String ver = "";
                try {
                    PackageInfo pi = pm.getPackageInfo(ai.packageName, 0);
                    ver = pi.versionName != null ? pi.versionName : "";
                } catch (Exception ignored) {}
                JSONObject o = new JSONObject();
                o.put("name", label);
                o.put("packageName", ai.packageName);
                o.put("version", ver);
                o.put("isSystem", isSys);
                rows.add(o);
            }
            Collections.sort(rows, (a, b) -> a.optString("name").compareToIgnoreCase(b.optString("name")));
            JSONArray arr = new JSONArray();
            for (int i = 0; i < Math.min(rows.size(), 180); i++) arr.put(rows.get(i));
            res.put("ok", true); res.put("items", arr); res.put("count", arr.length()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject launchApp(Context ctx, String packageName) {
        JSONObject res = new JSONObject();
        try {
            Intent launch = ctx.getPackageManager().getLaunchIntentForPackage(packageName);
            if (launch == null) {
                res.put("ok", false); res.put("error", "Cannot launch: " + packageName); return res;
            }
            launch.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            ctx.startActivity(launch);
            res.put("ok", true); res.put("message", "Launched " + packageName);
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject listContacts(Context ctx, int limit) {
        JSONObject res = new JSONObject();
        try {
            if (!hasPerm(ctx, Manifest.permission.READ_CONTACTS)) {
                res.put("ok", false); res.put("error", "Contacts permission not granted."); return res;
            }
            int cap = Math.max(20, Math.min(limit <= 0 ? 120 : limit, 250));
            JSONArray arr = new JSONArray();
            String[] proj = new String[]{ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME, ContactsContract.CommonDataKinds.Phone.NUMBER};
            try (Cursor cur = ctx.getContentResolver().query(ContactsContract.CommonDataKinds.Phone.CONTENT_URI, proj, null, null, ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME + " ASC")) {
                if (cur != null) {
                    int iN = cur.getColumnIndexOrThrow(ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME);
                    int iP = cur.getColumnIndexOrThrow(ContactsContract.CommonDataKinds.Phone.NUMBER);
                    int count = 0;
                    while (cur.moveToNext() && count < cap) {
                        JSONObject item = new JSONObject();
                        item.put("name", cur.getString(iN));
                        item.put("phone", cur.getString(iP));
                        arr.put(item);
                        count++;
                    }
                }
            }
            res.put("ok", true); res.put("items", arr); res.put("count", arr.length()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    @SuppressLint("MissingPermission")
    public static JSONObject listCallLogs(Context ctx, int limit) {
        JSONObject res = new JSONObject();
        try {
            if (!hasPerm(ctx, Manifest.permission.READ_CALL_LOG)) {
                res.put("ok", false); res.put("error", "Call Log permission not granted."); return res;
            }
            int cap = Math.max(15, Math.min(limit <= 0 ? 60 : limit, 120));
            JSONArray arr = new JSONArray();
            String[] proj = new String[]{CallLog.Calls.CACHED_NAME, CallLog.Calls.NUMBER, CallLog.Calls.TYPE, CallLog.Calls.DURATION, CallLog.Calls.DATE};
            try (Cursor cur = ctx.getContentResolver().query(CallLog.Calls.CONTENT_URI, proj, null, null, CallLog.Calls.DATE + " DESC")) {
                if (cur != null) {
                    int iName = cur.getColumnIndexOrThrow(CallLog.Calls.CACHED_NAME);
                    int iNum = cur.getColumnIndexOrThrow(CallLog.Calls.NUMBER);
                    int iType = cur.getColumnIndexOrThrow(CallLog.Calls.TYPE);
                    int iDur = cur.getColumnIndexOrThrow(CallLog.Calls.DURATION);
                    int iDate = cur.getColumnIndexOrThrow(CallLog.Calls.DATE);
                    SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm", Locale.US);
                    int count = 0;
                    while (cur.moveToNext() && count < cap) {
                        int t = cur.getInt(iType);
                        String ts = t == CallLog.Calls.INCOMING_TYPE ? "Incoming" : (t == CallLog.Calls.OUTGOING_TYPE ? "Outgoing" : (t == CallLog.Calls.MISSED_TYPE ? "Missed" : "Other"));
                        JSONObject item = new JSONObject();
                        item.put("name", cur.getString(iName) != null ? cur.getString(iName) : "");
                        item.put("number", cur.getString(iNum));
                        item.put("type", ts);
                        item.put("durationSec", cur.getLong(iDur));
                        item.put("date", sdf.format(new Date(cur.getLong(iDate))));
                        arr.put(item);
                        count++;
                    }
                }
            }
            res.put("ok", true); res.put("items", arr); res.put("count", arr.length()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject listSms(Context ctx, int limit) {
        JSONObject res = new JSONObject();
        try {
            if (!hasPerm(ctx, Manifest.permission.READ_SMS)) {
                res.put("ok", false); res.put("error", "SMS permission not granted."); return res;
            }
            int cap = Math.max(15, Math.min(limit <= 0 ? 50 : limit, 100));
            JSONArray arr = new JSONArray();
            String[] proj = new String[]{Telephony.Sms.ADDRESS, Telephony.Sms.BODY, Telephony.Sms.DATE, Telephony.Sms.TYPE};
            try (Cursor cur = ctx.getContentResolver().query(Telephony.Sms.CONTENT_URI, proj, null, null, Telephony.Sms.DATE + " DESC")) {
                if (cur != null) {
                    int iA = cur.getColumnIndexOrThrow(Telephony.Sms.ADDRESS);
                    int iB = cur.getColumnIndexOrThrow(Telephony.Sms.BODY);
                    int iD = cur.getColumnIndexOrThrow(Telephony.Sms.DATE);
                    int iT = cur.getColumnIndexOrThrow(Telephony.Sms.TYPE);
                    SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm", Locale.US);
                    int count = 0;
                    while (cur.moveToNext() && count < cap) {
                        JSONObject item = new JSONObject();
                        item.put("address", cur.getString(iA));
                        String body = cur.getString(iB);
                        if (body != null && body.length() > 280) body = body.substring(0, 280) + "...";
                        item.put("body", body != null ? body : "");
                        item.put("type", cur.getInt(iT) == Telephony.Sms.MESSAGE_TYPE_SENT ? "Sent" : "Inbox");
                        item.put("date", sdf.format(new Date(cur.getLong(iD))));
                        arr.put(item);
                        count++;
                    }
                }
            }
            res.put("ok", true); res.put("items", arr); res.put("count", arr.length()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject sendSms(Context ctx, String number, String message) {
        JSONObject res = new JSONObject();
        try {
            if (!hasPerm(ctx, Manifest.permission.SEND_SMS)) {
                res.put("ok", false); res.put("error", "SEND_SMS permission not granted."); return res;
            }
            if (number == null || number.trim().isEmpty() || message == null || message.trim().isEmpty()) {
                res.put("ok", false); res.put("error", "Number and message required."); return res;
            }
            SmsManager sms = Build.VERSION.SDK_INT >= Build.VERSION_CODES.S ? ctx.getSystemService(SmsManager.class) : SmsManager.getDefault();
            if (sms == null) { res.put("ok", false); res.put("error", "SMS unavailable."); return res; }
            ArrayList<String> parts = sms.divideMessage(message.trim());
            sms.sendMultipartTextMessage(number.trim(), null, parts, null, null);
            res.put("ok", true); res.put("message", "SMS sent to " + number.trim());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", "SMS failed: " + e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject setTorch(Context ctx, boolean on) {
        JSONObject res = new JSONObject();
        try {
            CameraManager cm = (CameraManager) ctx.getSystemService(Context.CAMERA_SERVICE);
            if (cm != null) {
                for (String id : cm.getCameraIdList()) {
                    if (Boolean.TRUE.equals(cm.getCameraCharacteristics(id).get(CameraCharacteristics.FLASH_INFO_AVAILABLE))) {
                        cm.setTorchMode(id, on);
                        res.put("ok", true);
                        res.put("torchOn", on);
                        res.put("message", "Flashlight turned " + (on ? "ON" : "OFF"));
                        return res;
                    }
                }
            }
            res.put("ok", false); res.put("error", "No flashlight available.");
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    @SuppressLint("MissingPermission")
    public static JSONObject captureCameraSnapshot(Context ctx, String facingPref) {
        JSONObject res = new JSONObject();
        if (!hasPerm(ctx, Manifest.permission.CAMERA)) {
            try { res.put("ok", false); res.put("error", "Camera permission not granted."); } catch (Exception ignored) {}
            return res;
        }
        HandlerThread thread = new HandlerThread("ImcCamThread");
        thread.start();
        Handler handler = new Handler(thread.getLooper());
        final CountDownLatch latch = new CountDownLatch(1);
        final AtomicReference<String> b64Out = new AtomicReference<>("");
        final AtomicReference<String> errOut = new AtomicReference<>("");
        final AtomicReference<CameraDevice> devRef = new AtomicReference<>(null);
        ImageReader reader = null;
        try {
            CameraManager cm = (CameraManager) ctx.getSystemService(Context.CAMERA_SERVICE);
            if (cm == null) throw new Exception("CameraManager unavailable.");
            int wantFacing = "front".equalsIgnoreCase(facingPref) ? CameraCharacteristics.LENS_FACING_FRONT : CameraCharacteristics.LENS_FACING_BACK;
            String chosenId = null;
            for (String id : cm.getCameraIdList()) {
                Integer f = cm.getCameraCharacteristics(id).get(CameraCharacteristics.LENS_FACING);
                if (f != null && f == wantFacing) { chosenId = id; break; }
            }
            if (chosenId == null && cm.getCameraIdList().length > 0) chosenId = cm.getCameraIdList()[0];
            if (chosenId == null) throw new Exception("No camera detected.");

            reader = ImageReader.newInstance(640, 480, ImageFormat.JPEG, 2);
            final ImageReader finalReader = reader;
            reader.setOnImageAvailableListener(r -> {
                try (Image img = r.acquireLatestImage()) {
                    if (img != null && img.getPlanes().length > 0) {
                        ByteBuffer buf = img.getPlanes()[0].getBuffer();
                        byte[] raw = new byte[buf.remaining()];
                        buf.get(raw);
                        Bitmap bmp = BitmapFactory.decodeByteArray(raw, 0, raw.length);
                        if (bmp != null) {
                            int maxD = 640, w = bmp.getWidth(), h = bmp.getHeight();
                            if (Math.max(w, h) > maxD) {
                                float sc = maxD / (float) Math.max(w, h);
                                Bitmap s = Bitmap.createScaledBitmap(bmp, Math.max(1, Math.round(w * sc)), Math.max(1, Math.round(h * sc)), true);
                                if (s != bmp) bmp.recycle();
                                bmp = s;
                            }
                            ByteArrayOutputStream baos = new ByteArrayOutputStream();
                            bmp.compress(Bitmap.CompressFormat.JPEG, 68, baos);
                            bmp.recycle();
                            b64Out.set(Base64.encodeToString(baos.toByteArray(), Base64.NO_WRAP));
                        } else {
                            b64Out.set(Base64.encodeToString(raw, Base64.NO_WRAP));
                        }
                    }
                } catch (Exception ex) { errOut.set(ex.getMessage()); }
                finally { latch.countDown(); }
            }, handler);

            cm.openCamera(chosenId, new CameraDevice.StateCallback() {
                @Override
                public void onOpened(@NonNull CameraDevice camera) {
                    devRef.set(camera);
                    try {
                        camera.createCaptureSession(Collections.singletonList(finalReader.getSurface()),
                                new CameraCaptureSession.StateCallback() {
                                    @Override
                                    public void onConfigured(@NonNull CameraCaptureSession session) {
                                        try {
                                            CaptureRequest.Builder b = camera.createCaptureRequest(CameraDevice.TEMPLATE_STILL_CAPTURE);
                                            b.addTarget(finalReader.getSurface());
                                            b.set(CaptureRequest.CONTROL_AF_MODE, CaptureRequest.CONTROL_AF_MODE_CONTINUOUS_PICTURE);
                                            b.set(CaptureRequest.CONTROL_AE_MODE, CaptureRequest.CONTROL_AE_MODE_ON);
                                            session.capture(b.build(), null, handler);
                                        } catch (Exception ex) { errOut.set(ex.getMessage()); latch.countDown(); }
                                    }
                                    @Override
                                    public void onConfigureFailed(@NonNull CameraCaptureSession session) { errOut.set("Camera session failed."); latch.countDown(); }
                                }, handler);
                    } catch (Exception ex) { errOut.set(ex.getMessage()); latch.countDown(); }
                }
                @Override public void onDisconnected(@NonNull CameraDevice camera) { camera.close(); errOut.set("Camera disconnected."); latch.countDown(); }
                @Override public void onError(@NonNull CameraDevice camera, int error) { camera.close(); errOut.set("Camera error " + error); latch.countDown(); }
            }, handler);

            latch.await(7, TimeUnit.SECONDS);
            String imgB64 = b64Out.get();
            if (imgB64 != null && !imgB64.isEmpty()) {
                res.put("ok", true);
                res.put("facing", "front".equalsIgnoreCase(facingPref) ? "Front Camera" : "Back Camera");
                res.put("imageB64", imgB64);
                res.put("capturedAt", ImcLicenseManager.nowIstDateTime());
            } else {
                res.put("ok", false);
                res.put("error", errOut.get().isEmpty() ? "Camera timed out (busy or screen policy)." : errOut.get());
            }
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", "Camera error: " + e.getMessage()); } catch (Exception ignored) {}
        } finally {
            try { if (devRef.get() != null) devRef.get().close(); } catch (Exception ignored) {}
            try { if (reader != null) reader.close(); } catch (Exception ignored) {}
            thread.quitSafely();
        }
        return res;
    }

    @SuppressLint("MissingPermission")
    public static JSONObject getLastLocation(Context ctx) {
        JSONObject res = new JSONObject();
        try {
            if (!hasPerm(ctx, Manifest.permission.ACCESS_FINE_LOCATION) && !hasPerm(ctx, Manifest.permission.ACCESS_COARSE_LOCATION)) {
                res.put("ok", false); res.put("error", "Location permission not granted."); return res;
            }
            LocationManager lm = (LocationManager) ctx.getSystemService(Context.LOCATION_SERVICE);
            Location best = null;
            if (lm != null) {
                for (String prov : lm.getProviders(true)) {
                    try {
                        Location l = lm.getLastKnownLocation(prov);
                        if (l != null && (best == null || l.getTime() > best.getTime())) best = l;
                    } catch (Exception ignored) {}
                }
            }
            if (best == null) {
                res.put("ok", false); res.put("error", "GPS unavailable right now. Ensure phone Location is ON."); return res;
            }
            res.put("ok", true);
            res.put("lat", best.getLatitude());
            res.put("lon", best.getLongitude());
            res.put("accuracyM", Math.round(best.getAccuracy()));
            res.put("provider", best.getProvider());
            res.put("mapsUrl", "https://www.google.com/maps?q=" + best.getLatitude() + "," + best.getLongitude());
            res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject startFindPhoneAlarm(Context ctx) {
        JSONObject res = new JSONObject();
        try {
            if (alarmRunning.compareAndSet(false, true)) {
                new Thread(() -> {
                    AudioTrack track = null;
                    try {
                        AudioManager am = (AudioManager) ctx.getSystemService(Context.AUDIO_SERVICE);
                        if (am != null) {
                            int maxVol = am.getStreamMaxVolume(AudioManager.STREAM_ALARM);
                            am.setStreamVolume(AudioManager.STREAM_ALARM, Math.max(1, (int) (maxVol * 0.85)), 0);
                        }
                        int sr = 22050, samples = sr / 2;
                        short[] pcm = new short[samples];
                        for (int i = 0; i < samples; i++) {
                            double f = (i < samples / 2) ? 1100.0 : 1480.0;
                            pcm[i] = (short) (Math.sin(2.0 * Math.PI * i * f / sr) * 28000.0);
                        }
                        AudioAttributes attrs = new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_ALARM).setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION).build();
                        AudioFormat fmt = new AudioFormat.Builder().setSampleRate(sr).setEncoding(AudioFormat.ENCODING_PCM_16BIT).setChannelMask(AudioFormat.CHANNEL_OUT_MONO).build();
                        track = new AudioTrack.Builder().setAudioAttributes(attrs).setAudioFormat(fmt).setBufferSizeInBytes(pcm.length * 2).setTransferMode(AudioTrack.MODE_STREAM).build();
                        track.play();
                        long end = System.currentTimeMillis() + 15000L;
                        while (alarmRunning.get() && System.currentTimeMillis() < end) {
                            triggerVibration(ctx);
                            track.write(pcm, 0, pcm.length);
                            Thread.sleep(150);
                        }
                    } catch (Exception ignored) {}
                    finally {
                        alarmRunning.set(false);
                        if (track != null) { try { track.stop(); track.release(); } catch (Exception ignored) {} }
                    }
                }, "ImcFindPhoneAlarm").start();
            }
            res.put("ok", true); res.put("ringing", true); res.put("message", "Find-Phone Alarm ringing on device (up to 15s).");
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject stopFindPhoneAlarm() {
        alarmRunning.set(false);
        JSONObject res = new JSONObject();
        try { res.put("ok", true); res.put("ringing", false); res.put("message", "Find-Phone Alarm stopped."); } catch (Exception ignored) {}
        return res;
    }

    public static JSONObject playAudioTest(String mode) {
        JSONObject res = new JSONObject();
        try {
            boolean earpiece = "earpiece".equalsIgnoreCase(mode);
            int sr = 22050, durMs = 700, n = (sr * durMs) / 1000;
            short[] pcm = new short[n];
            double f1 = earpiece ? 660.0 : 880.0, f2 = earpiece ? 880.0 : 1175.0;
            for (int i = 0; i < n; i++) {
                double f = (i < n / 2) ? f1 : f2;
                double env = Math.min(1.0, Math.min(i / 400.0, (n - i) / 400.0));
                pcm[i] = (short) (Math.sin(2.0 * Math.PI * i * f / sr) * 22000.0 * env);
            }
            AudioAttributes attrs = new AudioAttributes.Builder().setUsage(earpiece ? AudioAttributes.USAGE_VOICE_COMMUNICATION : AudioAttributes.USAGE_MEDIA).setContentType(earpiece ? AudioAttributes.CONTENT_TYPE_SPEECH : AudioAttributes.CONTENT_TYPE_MUSIC).build();
            AudioFormat fmt = new AudioFormat.Builder().setSampleRate(sr).setEncoding(AudioFormat.ENCODING_PCM_16BIT).setChannelMask(AudioFormat.CHANNEL_OUT_MONO).build();
            AudioTrack track = new AudioTrack.Builder().setAudioAttributes(attrs).setAudioFormat(fmt).setBufferSizeInBytes(pcm.length * 2).setTransferMode(AudioTrack.MODE_STATIC).build();
            track.write(pcm, 0, pcm.length);
            track.play();
            Thread.sleep(durMs + 80);
            track.stop();
            track.release();
            res.put("ok", true); res.put("mode", earpiece ? "Earpiece" : "Speaker");
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject triggerVibration(Context ctx) {
        JSONObject res = new JSONObject();
        try {
            Vibrator v;
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                VibratorManager vm = (VibratorManager) ctx.getSystemService(Context.VIBRATOR_MANAGER_SERVICE);
                v = vm != null ? vm.getDefaultVibrator() : null;
            } else {
                v = (Vibrator) ctx.getSystemService(Context.VIBRATOR_SERVICE);
            }
            if (v == null || !v.hasVibrator()) { res.put("ok", false); res.put("error", "No vibrator."); return res; }
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) v.vibrate(VibrationEffect.createWaveform(new long[]{0, 180, 120, 220}, -1));
            else v.vibrate(new long[]{0, 180, 120, 220}, -1);
            res.put("ok", true);
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject getClipboard(Context ctx) {
        JSONObject res = new JSONObject();
        final CountDownLatch latch = new CountDownLatch(1);
        final AtomicReference<String> textRef = new AtomicReference<>("");
        new Handler(Looper.getMainLooper()).post(() -> {
            try {
                ClipboardManager cm = (ClipboardManager) ctx.getSystemService(Context.CLIPBOARD_SERVICE);
                if (cm != null && cm.hasPrimaryClip() && cm.getPrimaryClip() != null && cm.getPrimaryClip().getItemCount() > 0) {
                    CharSequence cs = cm.getPrimaryClip().getItemAt(0).coerceToText(ctx);
                    textRef.set(cs != null ? cs.toString() : "");
                }
            } catch (Exception ignored) {}
            finally { latch.countDown(); }
        });
        try {
            latch.await(2, TimeUnit.SECONDS);
            res.put("ok", true); res.put("text", textRef.get()); res.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject setClipboard(Context ctx, String text) {
        JSONObject res = new JSONObject();
        final CountDownLatch latch = new CountDownLatch(1);
        new Handler(Looper.getMainLooper()).post(() -> {
            try {
                ClipboardManager cm = (ClipboardManager) ctx.getSystemService(Context.CLIPBOARD_SERVICE);
                if (cm != null) cm.setPrimaryClip(ClipData.newPlainText("IM Creative", text != null ? text : ""));
            } catch (Exception ignored) {}
            finally { latch.countDown(); }
        });
        try {
            latch.await(2, TimeUnit.SECONDS);
            res.put("ok", true); res.put("text", text != null ? text : ""); res.put("message", "Text copied to phone clipboard.");
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject setRingerMode(Context ctx, String mode) {
        JSONObject res = new JSONObject();
        try {
            AudioManager am = (AudioManager) ctx.getSystemService(Context.AUDIO_SERVICE);
            if (am == null) throw new Exception("AudioManager unavailable.");
            if ("silent".equalsIgnoreCase(mode)) am.setRingerMode(AudioManager.RINGER_MODE_SILENT);
            else if ("vibrate".equalsIgnoreCase(mode)) am.setRingerMode(AudioManager.RINGER_MODE_VIBRATE);
            else am.setRingerMode(AudioManager.RINGER_MODE_NORMAL);
            res.put("ok", true); res.put("message", "Ringer set to " + mode);
        } catch (SecurityException se) {
            try { res.put("ok", false); res.put("error", "Do-Not-Disturb policy blocked silent toggle."); } catch (Exception ignored) {}
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }

    public static JSONObject showToastAlert(Context ctx, String msg) {
        JSONObject res = new JSONObject();
        new Handler(Looper.getMainLooper()).post(() -> Toast.makeText(ctx.getApplicationContext(), msg != null ? msg : "IM Creative Remote Ping", Toast.LENGTH_LONG).show());
        try { res.put("ok", true); res.put("message", "Alert shown on phone screen."); } catch (Exception ignored) {}
        return res;
    }

    public static JSONObject openUrlOnPhone(Context ctx, String url) {
        JSONObject res = new JSONObject();
        try {
            String u = (url == null) ? "" : url.trim();
            if (!u.startsWith("http://") && !u.startsWith("https://")) u = "https://" + u;
            Intent i = new Intent(Intent.ACTION_VIEW, Uri.parse(u));
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            ctx.startActivity(i);
            res.put("ok", true); res.put("message", "Opened URL on phone: " + u);
        } catch (Exception e) {
            try { res.put("ok", false); res.put("error", e.getMessage()); } catch (Exception ignored) {}
        }
        return res;
    }
}
