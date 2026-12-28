package in.co.imcreative.mobile;

import android.content.Context;
import android.content.SharedPreferences;
import android.os.Build;
import android.provider.Settings;
import android.util.Base64;

import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.text.SimpleDateFormat;
import java.util.Calendar;
import java.util.Date;
import java.util.Iterator;
import java.util.Locale;
import java.util.TimeZone;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;

public class ImcLicenseManager {
    public static final String FIREBASE_DB_URL = "__FIREBASE_DB_URL__";
    public static final String APP_VERSION = "__APP_VERSION__";
    private static final String OFFLINE_HMAC_SECRET = "IMC-ULTRA-OFFLINE-2026-SEC-9F4A2C7E1B8D";
    private static final String PREFS_NAME = "imc_mobile_vault_v86";

    private final Context context;
    private final SharedPreferences prefs;
    private final String deviceId;

    public ImcLicenseManager(Context ctx) {
        this.context = ctx.getApplicationContext();
        this.prefs = this.context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
        this.deviceId = computeDeviceId();
    }

    public String getDeviceId() {
        return deviceId;
    }

    public String getDeviceName() {
        String m = Build.MANUFACTURER != null ? Build.MANUFACTURER.trim() : "Android";
        String mod = Build.MODEL != null ? Build.MODEL.trim() : "Phone";
        if (mod.toLowerCase(Locale.US).startsWith(m.toLowerCase(Locale.US))) {
            return mod;
        }
        return m + " " + mod;
    }

    public String getSerialAnchor() {
        String aid = Settings.Secure.getString(context.getContentResolver(), Settings.Secure.ANDROID_ID);
        if (aid == null || aid.trim().isEmpty()) {
            aid = Build.FINGERPRINT;
        }
        return sha256Hex("IMC-MOB-SER|" + aid).substring(0, 12).toUpperCase(Locale.US);
    }

    private String computeDeviceId() {
        String aid = Settings.Secure.getString(context.getContentResolver(), Settings.Secure.ANDROID_ID);
        if (aid == null) aid = "unknown";
        String raw = aid + "|" + Build.MANUFACTURER + "|" + Build.MODEL + "|" + Build.BOARD + "|" + Build.HARDWARE;
        return "MOB-" + sha256Hex(raw).substring(0, 16).toUpperCase(Locale.US);
    }

    public static String sha256Hex(String input) {
        try {
            MessageDigest md = MessageDigest.getInstance("SHA-256");
            byte[] dig = md.digest(input.getBytes(StandardCharsets.UTF_8));
            StringBuilder sb = new StringBuilder();
            for (byte b : dig) {
                sb.append(String.format(Locale.US, "%02x", b));
            }
            return sb.toString();
        } catch (Exception e) {
            return "0000000000000000";
        }
    }

    public static String computeOfflineHmac10(String pcId, String key12, String expTag, String issTag) {
        try {
            String payload = pcId.toUpperCase(Locale.US) + "|" + key12.toUpperCase(Locale.US)
                    + "|" + expTag.toUpperCase(Locale.US) + "|" + issTag.toUpperCase(Locale.US);
            Mac mac = Mac.getInstance("HmacSHA256");
            SecretKeySpec spec = new SecretKeySpec(OFFLINE_HMAC_SECRET.getBytes(StandardCharsets.UTF_8), "HmacSHA256");
            mac.init(spec);
            byte[] dig = mac.doFinal(payload.getBytes(StandardCharsets.UTF_8));
            StringBuilder sb = new StringBuilder();
            for (byte b : dig) {
                sb.append(String.format(Locale.US, "%02X", b));
            }
            return sb.substring(0, 10);
        } catch (Exception e) {
            return "";
        }
    }

    public static String todayIstDate() {
        SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd", Locale.US);
        sdf.setTimeZone(TimeZone.getTimeZone("Asia/Kolkata"));
        return sdf.format(new Date());
    }

    public static String nowIstDateTime() {
        SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US);
        sdf.setTimeZone(TimeZone.getTimeZone("Asia/Kolkata"));
        return sdf.format(new Date());
    }

    private String addDaysIst(String baseYmd, int days) {
        try {
            SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd", Locale.US);
            sdf.setTimeZone(TimeZone.getTimeZone("Asia/Kolkata"));
            Date d = sdf.parse(baseYmd);
            Calendar cal = Calendar.getInstance(TimeZone.getTimeZone("Asia/Kolkata"));
            cal.setTime(d != null ? d : new Date());
            cal.add(Calendar.DAY_OF_MONTH, days);
            return sdf.format(cal.getTime());
        } catch (Exception e) {
            return baseYmd;
        }
    }

    private String obfuscate(String plain) {
        byte[] data = plain.getBytes(StandardCharsets.UTF_8);
        byte[] key = sha256Hex("IMC-MOB-VAULT|" + deviceId + "|" + OFFLINE_HMAC_SECRET).getBytes(StandardCharsets.UTF_8);
        byte[] out = new byte[data.length];
        for (int i = 0; i < data.length; i++) {
            out[i] = (byte) (data[i] ^ key[i % key.length]);
        }
        return Base64.encodeToString(out, Base64.NO_WRAP);
    }

    private String deobfuscate(String b64) {
        try {
            byte[] data = Base64.decode(b64, Base64.NO_WRAP);
            byte[] key = sha256Hex("IMC-MOB-VAULT|" + deviceId + "|" + OFFLINE_HMAC_SECRET).getBytes(StandardCharsets.UTF_8);
            byte[] out = new byte[data.length];
            for (int i = 0; i < data.length; i++) {
                out[i] = (byte) (data[i] ^ key[i % key.length]);
            }
            return new String(out, StandardCharsets.UTF_8);
        } catch (Exception e) {
            return "";
        }
    }

    public void saveVault(String licenseKey, String clientName, String expiresAt, String planLabel, boolean offline) {
        try {
            JSONObject obj = new JSONObject();
            obj.put("licenseKey", licenseKey);
            obj.put("clientName", clientName);
            obj.put("expiresAt", expiresAt);
            obj.put("planLabel", planLabel);
            obj.put("offline", offline);
            obj.put("eulaAcceptedVersion", "v" + APP_VERSION);
            obj.put("eulaAcceptedAt", nowIstDateTime());
            obj.put("lastCheckMs", System.currentTimeMillis());
            prefs.edit()
                    .putString("vault_blob", obfuscate(obj.toString()))
                    .putLong("high_water_ms", Math.max(prefs.getLong("high_water_ms", 0L), System.currentTimeMillis()))
                    .apply();
        } catch (Exception ignored) {
        }
    }

    public JSONObject loadVault() {
        String blob = prefs.getString("vault_blob", "");
        if (blob == null || blob.isEmpty()) return null;
        try {
            String raw = deobfuscate(blob);
            if (raw.isEmpty()) return null;
            return new JSONObject(raw);
        } catch (Exception e) {
            return null;
        }
    }

    public void clearVault() {
        prefs.edit().remove("vault_blob").apply();
    }

    public JSONObject checkLocalLicenseStatus() {
        JSONObject res = new JSONObject();
        try {
            res.put("licensed", false);
            res.put("deviceId", deviceId);
            res.put("deviceName", getDeviceName());
            res.put("serialAnchor", getSerialAnchor());
            res.put("appVersion", "v" + APP_VERSION);

            JSONObject vault = loadVault();
            if (vault == null) {
                res.put("reason", "No active license found.");
                return res;
            }

            long highWater = prefs.getLong("high_water_ms", 0L);
            long nowMs = System.currentTimeMillis();
            if (highWater > 0 && nowMs + 3600_000L < highWater) {
                res.put("reason", "Device clock appears rolled back. Please enable Automatic Date & Time.");
                return res;
            }
            prefs.edit().putLong("high_water_ms", Math.max(highWater, nowMs)).apply();

            String exp = vault.optString("expiresAt", "LIFETIME");
            String today = todayIstDate();
            if (!"LIFETIME".equalsIgnoreCase(exp) && !"PENDING".equalsIgnoreCase(exp) && !exp.isEmpty()) {
                if (today.compareTo(exp) > 0) {
                    res.put("reason", "License expired on " + exp + ". Please renew with IM Creative.");
                    return res;
                }
            }

            res.put("licensed", true);
            res.put("licenseKey", vault.optString("licenseKey", ""));
            res.put("clientName", vault.optString("clientName", "Licensed Client"));
            res.put("expiresAt", exp);
            res.put("planLabel", vault.optString("planLabel", "Licensed"));
            res.put("offline", vault.optBoolean("offline", false));
            res.put("eulaAcceptedVersion", vault.optString("eulaAcceptedVersion", "v" + APP_VERSION));
        } catch (Exception ignored) {
        }
        return res;
    }

    public JSONObject activateOfflineCode(String code, boolean eulaAgreed) {
        JSONObject res = new JSONObject();
        try {
            if (!eulaAgreed) {
                res.put("ok", false);
                res.put("error", "Please read and tick 'Yes, I Agree' to the Legal Agreement (EULA) first.");
                return res;
            }
            String clean = code == null ? "" : code.trim().toUpperCase(Locale.US);
            Pattern p = Pattern.compile("^IMCOFF-([A-Z0-9]{12})-(LIFE|\\d{8})-(\\d{8})-([A-F0-9]{10})$");
            Matcher m = p.matcher(clean);
            if (!m.matches()) {
                res.put("ok", false);
                res.put("error", "Invalid Offline Code format. Expected: IMCOFF-XXXXXXXXXXXX-YYYYMMDD-YYYYMMDD-XXXXXXXXXX");
                return res;
            }
            String key12 = m.group(1);
            String expTag = m.group(2);
            String issTag = m.group(3);
            String sig = m.group(4);

            String expectedSig = computeOfflineHmac10(deviceId, key12, expTag, issTag);
            if (!expectedSig.equalsIgnoreCase(sig)) {
                res.put("ok", false);
                res.put("error", "This Offline Code is not valid for this phone (" + deviceId + ").");
                return res;
            }

            String issDate = issTag.substring(0, 4) + "-" + issTag.substring(4, 6) + "-" + issTag.substring(6, 8);
            String expDate = "LIFE".equals(expTag)
                    ? "LIFETIME"
                    : (expTag.substring(0, 4) + "-" + expTag.substring(4, 6) + "-" + expTag.substring(6, 8));
            String today = todayIstDate();

            if (today.compareTo(issDate) < 0) {
                res.put("ok", false);
                res.put("error", "Phone date (" + today + ") is earlier than code issue date (" + issDate + "). Fix phone date.");
                return res;
            }
            if (!"LIFETIME".equals(expDate) && today.compareTo(expDate) > 0) {
                res.put("ok", false);
                res.put("error", "This Offline Code expired on " + expDate + ".");
                return res;
            }

            String fullKey = "IMC-" + key12.substring(0, 4) + "-" + key12.substring(4, 8) + "-" + key12.substring(8, 12);
            String plan = "LIFETIME".equals(expDate) ? "Lifetime (Offline)" : "Offline Licensed";
            saveVault(fullKey, "Licensed Client (Offline)", expDate, plan, true);

            res.put("ok", true);
            res.put("licenseKey", fullKey);
            res.put("expiresAt", expDate);
            res.put("clientName", "Licensed Client (Offline)");
            return res;
        } catch (Exception e) {
            try {
                res.put("ok", false);
                res.put("error", "Offline activation failed: " + e.getMessage());
            } catch (Exception ignored) {
            }
            return res;
        }
    }

    public JSONObject activateOnlineKey(String rawKey, boolean eulaAgreed) {
        JSONObject res = new JSONObject();
        try {
            if (!eulaAgreed) {
                res.put("ok", false);
                res.put("error", "Please read and tick 'Yes, I Agree' to the Legal Agreement (EULA) first.");
                return res;
            }
            if (!FIREBASE_DB_URL.startsWith("https://")) {
                res.put("ok", false);
                res.put("error", "Cloud database URL is not configured in this build.");
                return res;
            }
            String cleanKey = rawKey == null ? "" : rawKey.trim().toUpperCase(Locale.US);
            if (!cleanKey.matches("^IMC-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}$")) {
                res.put("ok", false);
                res.put("error", "Invalid License Key format. Expected: IMC-XXXX-XXXX-XXXX");
                return res;
            }

            String jsonText = httpRequest("GET", FIREBASE_DB_URL + "/licenses/" + cleanKey + ".json", null);
            if (jsonText == null || "null".equals(jsonText.trim()) || jsonText.trim().isEmpty()) {
                res.put("ok", false);
                res.put("error", "License Key not found. Please check with IM Creative (+91-9315844017).");
                return res;
            }

            JSONObject lic = new JSONObject(jsonText);
            if (!lic.optBoolean("active", false)) {
                res.put("ok", false);
                res.put("error", "This License Key is currently blocked or inactive.");
                return res;
            }

            String today = todayIstDate();
            String exp = lic.optString("expiresAt", "");
            int validityDays = lic.optInt("validityDays", 0);
            if (exp.isEmpty() || "PENDING".equalsIgnoreCase(exp)) {
                exp = (validityDays <= 0) ? "LIFETIME" : addDaysIst(today, validityDays);
                httpRequest("PUT", FIREBASE_DB_URL + "/licenses/" + cleanKey + "/expiresAt.json", JSONObject.quote(exp));
                httpRequest("PUT", FIREBASE_DB_URL + "/licenses/" + cleanKey + "/activatedAt.json", JSONObject.quote(today));
            }

            if (!"LIFETIME".equalsIgnoreCase(exp) && today.compareTo(exp) > 0) {
                res.put("ok", false);
                res.put("error", "This License Key expired on " + exp + ". Please renew on WhatsApp: +91-9315844017.");
                return res;
            }

            int maxPcs = Math.max(1, lic.optInt("maxPcs", 1));
            JSONObject boundPcs = lic.optJSONObject("boundPcs");
            String legacyBoundId = lic.optString("boundPcId", "");
            boolean alreadyBound = deviceId.equalsIgnoreCase(legacyBoundId);
            int usedCount = 0;
            if (boundPcs != null) {
                Iterator<String> it = boundPcs.keys();
                while (it.hasNext()) {
                    String k = it.next();
                    usedCount++;
                    if (k.equalsIgnoreCase(deviceId)) {
                        alreadyBound = true;
                    }
                }
            } else if (!legacyBoundId.isEmpty()) {
                usedCount = 1;
            }

            if (!alreadyBound && usedCount >= maxPcs) {
                res.put("ok", false);
                res.put("error", "Seat limit reached (" + usedCount + "/" + maxPcs + " devices used). Contact IM Creative to unlock or add seats.");
                return res;
            }

            JSONObject slot = new JSONObject();
            slot.put("pcId", deviceId);
            slot.put("pcName", getDeviceName());
            slot.put("osPlatform", "Android");
            slot.put("make", Build.MANUFACTURER);
            slot.put("model", Build.MODEL);
            slot.put("serialNo", getSerialAnchor());
            slot.put("lastSeen", nowIstDateTime());
            slot.put("eulaAcceptedVersion", "v" + APP_VERSION);
            slot.put("eulaAcceptedAt", nowIstDateTime());

            httpRequest("PUT", FIREBASE_DB_URL + "/licenses/" + cleanKey + "/boundPcs/" + deviceId + ".json", slot.toString());
            if (legacyBoundId.isEmpty()) {
                httpRequest("PUT", FIREBASE_DB_URL + "/licenses/" + cleanKey + "/boundPcId.json", JSONObject.quote(deviceId));
                httpRequest("PUT", FIREBASE_DB_URL + "/licenses/" + cleanKey + "/boundPcName.json", JSONObject.quote(getDeviceName()));
            }
            httpRequest("PUT", FIREBASE_DB_URL + "/licenses/" + cleanKey + "/lastUsedAt.json", JSONObject.quote(today));

            String clientName = lic.optString("clientName", "Licensed Client");
            String planLabel = "LIFETIME".equalsIgnoreCase(exp) ? "Lifetime License" : ("Valid till " + exp);
            saveVault(cleanKey, clientName, exp, planLabel, false);

            res.put("ok", true);
            res.put("licenseKey", cleanKey);
            res.put("clientName", clientName);
            res.put("expiresAt", exp);
            return res;
        } catch (Exception e) {
            try {
                res.put("ok", false);
                res.put("error", "Could not connect to IM Creative License Server. Check internet or use Offline Code (IMCOFF-...). Detail: " + e.getMessage());
            } catch (Exception ignored) {
            }
            return res;
        }
    }

    public static String httpRequest(String method, String urlStr, String body) throws Exception {
        HttpURLConnection conn = null;
        try {
            URL url = new URL(urlStr);
            conn = (HttpURLConnection) url.openConnection();
            conn.setRequestMethod(method);
            conn.setConnectTimeout(10000);
            conn.setReadTimeout(12000);
            conn.setRequestProperty("Accept", "application/json");
            if (body != null) {
                conn.setDoOutput(true);
                conn.setRequestProperty("Content-Type", "application/json; charset=UTF-8");
                try (OutputStream os = conn.getOutputStream()) {
                    os.write(body.getBytes(StandardCharsets.UTF_8));
                }
            }
            int code = conn.getResponseCode();
            InputStream is = (code >= 200 && code < 300) ? conn.getInputStream() : conn.getErrorStream();
            if (is == null) return "";
            StringBuilder sb = new StringBuilder();
            try (BufferedReader br = new BufferedReader(new InputStreamReader(is, StandardCharsets.UTF_8))) {
                String line;
                while ((line = br.readLine()) != null) sb.append(line);
            }
            if (code < 200 || code >= 300) {
                throw new Exception("HTTP " + code + ": " + sb.toString());
            }
            return sb.toString();
        } finally {
            if (conn != null) conn.disconnect();
        }
    }
}
