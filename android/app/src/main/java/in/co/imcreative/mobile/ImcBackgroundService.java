package in.co.imcreative.mobile;

import android.app.Activity;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.content.Context;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.graphics.Bitmap;
import android.graphics.PixelFormat;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.hardware.display.DisplayManager;
import android.hardware.display.VirtualDisplay;
import android.media.Image;
import android.media.ImageReader;
import android.media.projection.MediaProjection;
import android.media.projection.MediaProjectionManager;
import android.os.Build;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.IBinder;
import android.os.PowerManager;
import android.util.Base64;
import android.util.DisplayMetrics;

import androidx.core.app.NotificationCompat;

import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.nio.ByteBuffer;
import java.util.Locale;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicBoolean;

public class ImcBackgroundService extends Service implements SensorEventListener {
    public static final String ACTION_START = "in.co.imcreative.mobile.ACTION_START";
    public static final String ACTION_ENABLE_MIRROR = "in.co.imcreative.mobile.ACTION_ENABLE_MIRROR";
    public static final String ACTION_DISABLE_MIRROR = "in.co.imcreative.mobile.ACTION_DISABLE_MIRROR";
    public static final String EXTRA_RESULT_CODE = "resultCode";
    public static final String EXTRA_RESULT_DATA = "resultData";

    private static final String CHANNEL_ID = "imc_mobile_bg_channel_v87";
    private static final int NOTIF_ID = 8701;

    private static volatile boolean running = false;
    private static volatile boolean mirrorReady = false;
    private static volatile boolean mirrorStreaming = false;

    private ImcLicenseManager licenseManager;
    private PowerManager.WakeLock wakeLock;
    private ScheduledExecutorService scheduler;
    private final AtomicBoolean pollBusy = new AtomicBoolean(false);
    private volatile String lastProcessedCmdId = "";
    private volatile long mirrorStreamUntilMs = 0L;

    private MediaProjection mediaProjection;
    private VirtualDisplay virtualDisplay;
    private ImageReader imageReader;
    private HandlerThread mirrorThread;
    private Handler mirrorHandler;
    private int mirrorW = 420;
    private int mirrorH = 746;

    private SensorManager sensorManager;
    private volatile float[] lastAccel = new float[]{0f, 0f, 0f};
    private volatile float[] lastGyro = new float[]{0f, 0f, 0f};
    private volatile float lastLight = -1f;
    private volatile float lastProx = -1f;

    public static boolean isRunning() { return running; }
    public static boolean isMirrorReady() { return mirrorReady; }

    public static void ensureStarted(Context ctx) {
        try {
            Intent i = new Intent(ctx.getApplicationContext(), ImcBackgroundService.class);
            i.setAction(ACTION_START);
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                ctx.getApplicationContext().startForegroundService(i);
            } else {
                ctx.getApplicationContext().startService(i);
            }
        } catch (Exception ignored) {}
    }

    @Override
    public void onCreate() {
        super.onCreate();
        licenseManager = new ImcLicenseManager(this);
        createNotificationChannel();
        startAsForeground(false);
        acquireWakeLock();
        initSensors();
        running = true;

        scheduler = Executors.newScheduledThreadPool(2);
        scheduler.execute(() -> {
            syncPresence();
            syncDeviceSummary(true);
        });
        scheduler.scheduleWithFixedDelay(this::syncPresence, 12, 12, TimeUnit.SECONDS);
        scheduler.scheduleWithFixedDelay(this::pollAndExecuteCommand, 2, 2500, TimeUnit.MILLISECONDS);
        scheduler.scheduleWithFixedDelay(() -> syncDeviceSummary(false), 90, 90, TimeUnit.SECONDS);
        scheduler.scheduleWithFixedDelay(this::pushMirrorFrameIfStreaming, 1500, 1200, TimeUnit.MILLISECONDS);
    }

    @Override
    public int onStartCommand(Intent intent, int flags, int startId) {
        if (intent != null) {
            String act = intent.getAction();
            if (ACTION_ENABLE_MIRROR.equals(act)) {
                int code = intent.getIntExtra(EXTRA_RESULT_CODE, Activity.RESULT_CANCELED);
                Intent data = intent.getParcelableExtra(EXTRA_RESULT_DATA);
                if (code == Activity.RESULT_OK && data != null) {
                    setupMediaProjection(code, data);
                }
            } else if (ACTION_DISABLE_MIRROR.equals(act)) {
                teardownMediaProjection();
                startAsForeground(false);
            }
        }
        return START_STICKY;
    }

    @Override
    public void onTaskRemoved(Intent rootIntent) {
        // Keep running in background even if app is swiped closed from Recents!
        super.onTaskRemoved(rootIntent);
    }

    @Override
    public IBinder onBind(Intent intent) { return null; }

    @Override
    public void onDestroy() {
        running = false;
        mirrorStreaming = false;
        teardownMediaProjection();
        if (sensorManager != null) { try { sensorManager.unregisterListener(this); } catch (Exception ignored) {} }
        if (scheduler != null) scheduler.shutdownNow();
        try { if (wakeLock != null && wakeLock.isHeld()) wakeLock.release(); } catch (Exception ignored) {}
        super.onDestroy();
    }

    private void createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            NotificationChannel ch = new NotificationChannel(CHANNEL_ID, "IM Creative Mobile Background Studio", NotificationManager.IMPORTANCE_LOW);
            ch.setDescription("Keeps licensed IM Creative Mobile Diagnose & AirDroid Remote Dashboard connected.");
            ch.setShowBadge(false);
            NotificationManager nm = (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm != null) nm.createNotificationChannel(ch);
        }
    }

    private void startAsForeground(boolean withMediaProjection) {
        Intent openIntent = new Intent(this, MainActivity.class);
        openIntent.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        int piFlags = PendingIntent.FLAG_UPDATE_CURRENT | (Build.VERSION.SDK_INT >= Build.VERSION_CODES.M ? PendingIntent.FLAG_IMMUTABLE : 0);
        PendingIntent pi = PendingIntent.getActivity(this, 0, openIntent, piFlags);

        String subText = withMediaProjection
                ? "Online & Screen Mirror Ready • Force Stop or Restart to disconnect"
                : "Online & Background Diagnose Ready • Force Stop or Restart to disconnect";

        Notification notif = new NotificationCompat.Builder(this, CHANNEL_ID)
                .setContentTitle("IM Creative Mobile Studio — Active")
                .setContentText(subText)
                .setSmallIcon(R.mipmap.ic_launcher)
                .setOngoing(true)
                .setPriority(NotificationCompat.PRIORITY_LOW)
                .setContentIntent(pi)
                .build();

        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.UPSIDE_DOWN_CAKE) {
            int fgsType = ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE;
            if (withMediaProjection) fgsType |= ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION;
            startForeground(NOTIF_ID, notif, fgsType);
        } else if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            int fgsType = ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC;
            if (withMediaProjection) fgsType |= ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION;
            startForeground(NOTIF_ID, notif, fgsType);
        } else {
            startForeground(NOTIF_ID, notif);
        }
    }

    private void acquireWakeLock() {
        try {
            PowerManager pm = (PowerManager) getSystemService(Context.POWER_SERVICE);
            if (pm != null && wakeLock == null) {
                wakeLock = pm.newWakeLock(PowerManager.PARTIAL_WAKE_LOCK, "ImcMobile::BackgroundMonitorLock");
                wakeLock.setReferenceCounted(false);
                wakeLock.acquire();
            }
        } catch (Exception ignored) {}
    }

    private void initSensors() {
        try {
            sensorManager = (SensorManager) getSystemService(Context.SENSOR_SERVICE);
            if (sensorManager != null) {
                for (int t : new int[]{Sensor.TYPE_ACCELEROMETER, Sensor.TYPE_GYROSCOPE, Sensor.TYPE_LIGHT, Sensor.TYPE_PROXIMITY}) {
                    Sensor s = sensorManager.getDefaultSensor(t);
                    if (s != null) sensorManager.registerListener(this, s, SensorManager.SENSOR_DELAY_NORMAL);
                }
            }
        } catch (Exception ignored) {}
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

    private JSONObject getSensorsJson() {
        JSONObject s = new JSONObject();
        try {
            s.put("ok", true);
            s.put("hasAccel", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_ACCELEROMETER) != null);
            s.put("hasGyro", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_GYROSCOPE) != null);
            s.put("hasProx", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_PROXIMITY) != null);
            s.put("hasLight", sensorManager != null && sensorManager.getDefaultSensor(Sensor.TYPE_LIGHT) != null);
            s.put("accel", String.format(Locale.US, "X:%.1f Y:%.1f Z:%.1f", lastAccel[0], lastAccel[1], lastAccel[2]));
            s.put("gyro", String.format(Locale.US, "X:%.2f Y:%.2f Z:%.2f", lastGyro[0], lastGyro[1], lastGyro[2]));
            s.put("lightLux", lastLight >= 0 ? Math.round(lastLight) : -1);
            s.put("proximityCm", lastProx >= 0 ? Math.round(lastProx * 10.0) / 10.0 : -1);
            s.put("totalSensors", sensorManager != null ? sensorManager.getSensorList(Sensor.TYPE_ALL).size() : 0);
            s.put("updatedAt", ImcLicenseManager.nowIstDateTime());
        } catch (Exception ignored) {}
        return s;
    }

    private void setupMediaProjection(int resultCode, Intent data) {
        teardownMediaProjection();
        try {
            startAsForeground(true);
            MediaProjectionManager mpm = (MediaProjectionManager) getSystemService(Context.MEDIA_PROJECTION_SERVICE);
            if (mpm == null) return;
            mediaProjection = mpm.getMediaProjection(resultCode, data);
            if (mediaProjection == null) return;

            mirrorThread = new HandlerThread("ImcMirrorThread");
            mirrorThread.start();
            mirrorHandler = new Handler(mirrorThread.getLooper());
            mediaProjection.registerCallback(new MediaProjection.Callback() {
                @Override public void onStop() { teardownMediaProjection(); }
            }, mirrorHandler);

            DisplayMetrics dm = getResources().getDisplayMetrics();
            int srcW = Math.max(360, dm.widthPixels), srcH = Math.max(640, dm.heightPixels);
            float scale = 420f / (float) srcW;
            mirrorW = Math.max(240, Math.round(srcW * scale));
            mirrorH = Math.max(400, Math.round(srcH * scale));
            int dpi = Math.max(120, Math.round(dm.densityDpi * scale));

            imageReader = ImageReader.newInstance(mirrorW, mirrorH, PixelFormat.RGBA_8888, 2);
            virtualDisplay = mediaProjection.createVirtualDisplay("ImcScreenMirror", mirrorW, mirrorH, dpi,
                    DisplayManager.VIRTUAL_DISPLAY_FLAG_AUTO_MIRROR, imageReader.getSurface(), null, mirrorHandler);
            mirrorReady = true;
            syncPresence();
            syncDeviceSummary(false);
        } catch (Exception e) { teardownMediaProjection(); }
    }

    private void teardownMediaProjection() {
        mirrorReady = false; mirrorStreaming = false;
        try { if (virtualDisplay != null) virtualDisplay.release(); } catch (Exception ignored) {}
        try { if (imageReader != null) imageReader.close(); } catch (Exception ignored) {}
        try { if (mediaProjection != null) mediaProjection.stop(); } catch (Exception ignored) {}
        try { if (mirrorThread != null) mirrorThread.quitSafely(); } catch (Exception ignored) {}
        virtualDisplay = null; imageReader = null; mediaProjection = null; mirrorThread = null; mirrorHandler = null;
    }

    private String captureMirrorFrameBase64() {
        if (!mirrorReady || imageReader == null) return "";
        Image img = null;
        try {
            img = imageReader.acquireLatestImage();
            if (img == null) return "";
            Image.Plane[] planes = img.getPlanes();
            if (planes == null || planes.length == 0) return "";
            ByteBuffer buffer = planes[0].getBuffer();
            int pixelStride = planes[0].getPixelStride();
            int rowStride = planes[0].getRowStride();
            int rowPadding = rowStride - pixelStride * mirrorW;
            Bitmap rawBmp = Bitmap.createBitmap(mirrorW + rowPadding / pixelStride, mirrorH, Bitmap.Config.ARGB_8888);
            rawBmp.copyPixelsFromBuffer(buffer);
            Bitmap cropped = Bitmap.createBitmap(rawBmp, 0, 0, mirrorW, mirrorH);
            rawBmp.recycle();
            ByteArrayOutputStream baos = new ByteArrayOutputStream();
            cropped.compress(Bitmap.CompressFormat.JPEG, 54, baos);
            cropped.recycle();
            return Base64.encodeToString(baos.toByteArray(), Base64.NO_WRAP);
        } catch (Exception e) { return ""; }
        finally { if (img != null) { try { img.close(); } catch (Exception ignored) {} } }
    }

    private void pushMirrorFrameIfStreaming() {
        if (!mirrorStreaming) return;
        if (System.currentTimeMillis() > mirrorStreamUntilMs) { mirrorStreaming = false; return; }
        uploadSingleMirrorFrame();
    }

    private boolean uploadSingleMirrorFrame() {
        try {
            if (!mirrorReady || !ImcLicenseManager.FIREBASE_DB_URL.startsWith("https://")) return false;
            JSONObject lic = licenseManager.checkLocalLicenseStatus();
            if (!lic.optBoolean("licensed", false)) return false;
            String frame = captureMirrorFrameBase64();
            if (frame.isEmpty()) return false;
            JSONObject payload = new JSONObject();
            payload.put("licenseKey", lic.optString("licenseKey", ""));
            payload.put("deviceId", licenseManager.getDeviceId());
            payload.put("streaming", mirrorStreaming);
            payload.put("width", mirrorW);
            payload.put("height", mirrorH);
            payload.put("ts", System.currentTimeMillis());
            payload.put("updatedAt", ImcLicenseManager.nowIstDateTime());
            payload.put("frameB64", frame);
            ImcLicenseManager.httpRequest("PUT", ImcLicenseManager.FIREBASE_DB_URL + "/mobile_mirror/" + licenseManager.getDeviceId() + ".json", payload.toString());
            return true;
        } catch (Exception e) { return false; }
    }

    private void syncPresence() {
        try {
            if (!ImcLicenseManager.FIREBASE_DB_URL.startsWith("https://")) return;
            JSONObject lic = licenseManager.checkLocalLicenseStatus();
            if (!lic.optBoolean("licensed", false)) return;
            String key = lic.optString("licenseKey", "");
            if (key.isEmpty()) return;

            JSONObject bat = ImcRemoteModules.readBatteryInfo(this);
            JSONObject net = ImcRemoteModules.readNetworkInfo(this, false);
            PowerManager pm = (PowerManager) getSystemService(Context.POWER_SERVICE);
            boolean screenOn = pm == null || pm.isInteractive();

            JSONObject p = new JSONObject();
            p.put("deviceId", licenseManager.getDeviceId());
            p.put("licenseKey", key);
            p.put("platform", "Android");
            p.put("deviceName", licenseManager.getDeviceName());
            p.put("online", true);
            p.put("heartbeatMs", System.currentTimeMillis());
            p.put("batteryPct", bat.optInt("levelPct", -1));
            p.put("charging", bat.optBoolean("charging", false));
            p.put("tempC", bat.optDouble("tempC", 0.0));
            p.put("networkType", net.optString("type", "Offline"));
            p.put("screenOn", screenOn);
            p.put("mirrorReady", mirrorReady);
            p.put("mirrorStreaming", mirrorStreaming);
            p.put("accessibilityEnabled", ImcRemoteAccessibilityService.isConnected());
            p.put("lastSeen", ImcLicenseManager.nowIstDateTime());

            ImcLicenseManager.httpRequest("PUT", ImcLicenseManager.FIREBASE_DB_URL + "/mobile_presence/" + licenseManager.getDeviceId() + ".json", p.toString());
        } catch (Exception ignored) {}
    }

    private void syncDeviceSummary(boolean measurePing) {
        try {
            if (!ImcLicenseManager.FIREBASE_DB_URL.startsWith("https://")) return;
            JSONObject lic = licenseManager.checkLocalLicenseStatus();
            if (!lic.optBoolean("licensed", false)) return;
            String key = lic.optString("licenseKey", "");
            if (key.isEmpty()) return;
            JSONObject summary = ImcRemoteModules.buildDeviceCloudSummary(this, licenseManager, lic, measurePing);
            ImcLicenseManager.httpRequest("PUT", ImcLicenseManager.FIREBASE_DB_URL + "/mobile_devices/" + licenseManager.getDeviceId() + ".json", summary.toString());
        } catch (Exception ignored) {}
    }

    private void pollAndExecuteCommand() {
        if (!pollBusy.compareAndSet(false, true)) return;
        try {
            if (!ImcLicenseManager.FIREBASE_DB_URL.startsWith("https://")) return;
            JSONObject lic = licenseManager.checkLocalLicenseStatus();
            if (!lic.optBoolean("licensed", false)) return;
            String myKey = lic.optString("licenseKey", "");
            if (myKey.isEmpty()) return;

            String cmdUrl = ImcLicenseManager.FIREBASE_DB_URL + "/mobile_commands/" + licenseManager.getDeviceId() + ".json";
            String raw = ImcLicenseManager.httpRequest("GET", cmdUrl, null);
            if (raw == null || raw.trim().isEmpty() || "null".equals(raw.trim())) return;

            JSONObject cmd = new JSONObject(raw);
            String status = cmd.optString("status", "");
            String cmdId = cmd.optString("cmdId", "");
            String action = cmd.optString("action", "");
            if (!"PENDING".equalsIgnoreCase(status) || cmdId.isEmpty() || cmdId.equals(lastProcessedCmdId)) return;

            lastProcessedCmdId = cmdId;
            JSONObject params = cmd.optJSONObject("params");
            if (params == null) params = new JSONObject();

            cmd.put("status", "RUNNING");
            cmd.put("startedAt", ImcLicenseManager.nowIstDateTime());
            cmd.put("licenseKey", myKey);
            ImcLicenseManager.httpRequest("PUT", cmdUrl, cmd.toString());

            JSONObject result;
            String bucket = action.toLowerCase(Locale.US);
            switch (action.toUpperCase(Locale.US)) {
                case "FULL_DIAGNOSE":
                    syncDeviceSummary(true);
                    result = ImcRemoteModules.buildDeviceCloudSummary(this, licenseManager, lic, true);
                    result.put("ok", true);
                    result.put("sensors", getSensorsJson());
                    bucket = "diagnose";
                    break;
                case "LIST_FILES": result = ImcRemoteModules.listFiles(params.optString("path", "")); bucket = "files"; break;
                case "DOWNLOAD_FILE": result = ImcRemoteModules.readFileBase64(params.optString("path", "")); bucket = "file_download"; break;
                case "PUSH_FILE": result = ImcRemoteModules.pushFileToDownloads(this, params.optString("fileName", ""), params.optString("contentB64", ""), params.optString("textContent", "")); bucket = "file_push"; break;
                case "LIST_PHOTOS": result = ImcRemoteModules.listPhotos(this, params.optInt("limit", 24)); bucket = "photos"; break;
                case "GET_PHOTO": result = ImcRemoteModules.getPhotoFull(this, params.optLong("id", -1L)); bucket = "photo_full"; break;
                case "LIST_VIDEOS": result = ImcRemoteModules.listVideos(this, params.optInt("limit", 40)); bucket = "videos"; break;
                case "LIST_MUSIC": result = ImcRemoteModules.listMusic(this, params.optInt("limit", 50)); bucket = "music"; break;
                case "LIST_APPS": result = ImcRemoteModules.listInstalledApps(this, params.optBoolean("includeSystem", false)); bucket = "apps"; break;
                case "LAUNCH_APP": result = ImcRemoteModules.launchApp(this, params.optString("packageName", "")); bucket = "control"; break;
                case "LIST_CONTACTS": result = ImcRemoteModules.listContacts(this, params.optInt("limit", 120)); bucket = "contacts"; break;
                case "LIST_CALLS": result = ImcRemoteModules.listCallLogs(this, params.optInt("limit", 60)); bucket = "calls"; break;
                case "LIST_SMS": result = ImcRemoteModules.listSms(this, params.optInt("limit", 50)); bucket = "sms"; break;
                case "SEND_SMS": result = ImcRemoteModules.sendSms(this, params.optString("number", ""), params.optString("message", "")); bucket = "sms_send"; break;
                case "CAPTURE_CAMERA": result = ImcRemoteModules.captureCameraSnapshot(this, params.optString("facing", "back")); bucket = "camera"; break;
                case "TOGGLE_TORCH": result = ImcRemoteModules.setTorch(this, params.optBoolean("on", true)); bucket = "control"; break;
                case "FIND_PHONE_LOCATION": result = ImcRemoteModules.getLastLocation(this); bucket = "location"; break;
                case "FIND_PHONE_RING": result = params.optBoolean("stop", false) ? ImcRemoteModules.stopFindPhoneAlarm() : ImcRemoteModules.startFindPhoneAlarm(this); bucket = "control"; break;
                case "PLAY_AUDIO_TEST": result = ImcRemoteModules.playAudioTest(params.optString("mode", "speaker")); bucket = "control"; break;
                case "VIBRATE": result = ImcRemoteModules.triggerVibration(this); bucket = "control"; break;
                case "GET_SENSORS": result = getSensorsJson(); bucket = "sensors"; break;
                case "GET_CLIPBOARD": result = ImcRemoteModules.getClipboard(this); bucket = "clipboard"; break;
                case "SET_CLIPBOARD": result = ImcRemoteModules.setClipboard(this, params.optString("text", "")); bucket = "clipboard"; break;
                case "SET_RINGER": result = ImcRemoteModules.setRingerMode(this, params.optString("mode", "normal")); bucket = "control"; break;
                case "SHOW_ALERT": result = ImcRemoteModules.showToastAlert(this, params.optString("message", "IM Creative Remote Ping")); bucket = "control"; break;
                case "OPEN_URL": result = ImcRemoteModules.openUrlOnPhone(this, params.optString("url", "https://www.imcreative.co.in")); bucket = "control"; break;
                case "REMOTE_NAV": {
                    boolean done = ImcRemoteAccessibilityService.performRemoteNav(params.optString("key", "home"));
                    result = new JSONObject();
                    result.put("ok", done);
                    if (done) result.put("message", "Executed remote button: " + params.optString("key"));
                    else result.put("error", "Enable 'IM Creative Remote Control' in Android Accessibility Settings first.");
                    bucket = "control";
                    break;
                }
                case "SCREEN_MIRROR_START": {
                    result = new JSONObject();
                    if (!mirrorReady) {
                        result.put("ok", false);
                        result.put("error", "Tap 'Enable Live Screen Mirror' once inside IMC Mobile App on the phone first.");
                    } else {
                        mirrorStreaming = true;
                        mirrorStreamUntilMs = System.currentTimeMillis() + 10 * 60 * 1000L;
                        uploadSingleMirrorFrame();
                        result.put("ok", true);
                        result.put("message", "Live Screen Mirroring started.");
                    }
                    bucket = "control";
                    break;
                }
                case "SCREEN_MIRROR_STOP": {
                    mirrorStreaming = false;
                    result = new JSONObject();
                    result.put("ok", true);
                    result.put("message", "Live Screen Mirroring paused.");
                    bucket = "control";
                    break;
                }
                case "SCREEN_MIRROR_FRAME": {
                    result = new JSONObject();
                    if (!mirrorReady) {
                        result.put("ok", false);
                        result.put("error", "Tap 'Enable Live Screen Mirror' once inside IMC Mobile App first.");
                    } else {
                        boolean pushed = uploadSingleMirrorFrame();
                        result.put("ok", pushed);
                        result.put("message", pushed ? "Screen frame refreshed." : "Waiting for screen frame update.");
                    }
                    bucket = "control";
                    break;
                }
                default:
                    result = new JSONObject();
                    result.put("ok", false);
                    result.put("error", "Unknown command: " + action);
                    break;
            }

            result.put("licenseKey", myKey);
            result.put("cmdId", cmdId);
            result.put("action", action);
            result.put("completedAt", ImcLicenseManager.nowIstDateTime());

            ImcLicenseManager.httpRequest("PUT", ImcLicenseManager.FIREBASE_DB_URL + "/mobile_responses/" + licenseManager.getDeviceId() + "/" + bucket + ".json", result.toString());

            cmd.put("status", result.optBoolean("ok", false) ? "DONE" : "ERROR");
            cmd.put("completedAt", ImcLicenseManager.nowIstDateTime());
            cmd.put("summary", result.optBoolean("ok", false) ? result.optString("message", action + " completed") : result.optString("error", "Command failed"));
            cmd.put("bucket", bucket);
            cmd.put("licenseKey", myKey);
            ImcLicenseManager.httpRequest("PUT", cmdUrl, cmd.toString());
        } catch (Exception ignored) {}
        finally { pollBusy.set(false); }
    }
}
