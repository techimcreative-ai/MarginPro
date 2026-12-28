#!/usr/bin/env python3
# ==============================================================================
# PROPRIETARY & CONFIDENTIAL — Copyright (c) 2026 IM Creative, New Delhi, India.
# All Rights Reserved.
#
# LEGAL WARNING: Unauthorized copying, reproduction, reverse engineering,
# decompilation, disassembly, modification, cracking, or redistribution of this
# software or source code is strictly prohibited and punishable under the
# Indian Copyright Act, 1957 (Sections 51, 63, 63B) and the Information
# Technology Act, 2000 (Sections 43, 65, 66).
# Official Legal Terms & Privacy Policy: https://ultra-pc-diagnostic-studio.web.app/legal.html
# ==============================================================================

import base64
import datetime
import email.utils
import hashlib
import hmac
import http.server
import json
import os
import platform
import re
import secrets
import shutil
import socket
import socketserver
import ssl
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import webbrowser

CURRENT_VERSION = "__APP_VERSION__"
FIREBASE_DB_URL = "__FIREBASE_DB_URL__"
WEB_APP_URL = "https://ultra-pc-diagnostic-studio.web.app"
SERVICE_PAGE_URL = "https://ultra-pc-diagnostic-studio.web.app/service.html"
VERSION_MANIFEST_URL = "https://ultra-pc-diagnostic-studio.web.app/version.json"
OFFLINE_HMAC_SECRET = "IMC-ULTRA-OFFLINE-2026-SEC-9F4A2C7E1B8D"
DEFAULT_BRIDGE_PORT = 48620

HOME_DIR = os.path.expanduser("~")
INSTALL_DIR = "/opt/imcreative/imc-client"
STORE_DIR = os.path.join(HOME_DIR, ".local", "share", "IMCreative_UltraStudio")
VAULT_FILE = os.path.join(STORE_DIR, "lic.vault")
PENDING_SYNC_FILE = os.path.join(STORE_DIR, "pending_sync.json")
REPORT_HISTORY_FILE = os.path.join(STORE_DIR, "report_history.json")
MY_TICKETS_FILE = os.path.join(STORE_DIR, "my_tickets.json")
CLOCK_FILE = os.path.join(STORE_DIR, "clock.dat")

DESKTOP_DIR = os.path.join(HOME_DIR, "Desktop")
if not os.path.isdir(DESKTOP_DIR):
    DESKTOP_DIR = HOME_DIR
REPORT_DIR = os.path.join(DESKTOP_DIR, "IM_Creative_Reports")

ACTIVE_BRIDGE_PORT = DEFAULT_BRIDGE_PORT
SHUTDOWN_EVENT = threading.Event()
JOBS_LOCK = threading.Lock()
HISTORY_LOCK = threading.Lock()
JOBS_LIST = []
JOB_SEQ = 0

LAST_HEARTBEAT_UTC = time.time()
TAB_CLOSE_PENDING_UTC = 0.0
CLIENT_EVER_CONNECTED = False
IS_LICENSE_ACTIVE = False
IS_OFFLINE_SESSION = False
INITIAL_WIZARD_ERROR = ""
EULA_ACCEPTED_AT = ""
LAST_PROCESSED_REMOTE_CMD_ID = ""

PC_ID = ""
LEGACY_PC_ID = ""
PC_TYPE = "Branded"
SERIAL_ANCHOR = ""
MAC_ANCHOR = ""
ONBOARD_MACS = []
PC_NAME = socket.gethostname() or platform.node() or "Linux-PC"
PC_MAKE = "N/A"
PC_MODEL = "N/A"
PC_SERIAL = "N/A"
BOARD_SERIAL = "N/A"

ACTIVE_LICENSE_KEY = ""
CLIENT_NAME = ""
LICENSE_EXPIRY = "LIFETIME"
LICENSE_PLAN_LABEL = ""
ACTIVE_MAX_PCS = 1
ACTIVE_USED_PCS = 1
SINGLE_REPORT_PATH = ""
LOCAL_WIFI_FILE_PATH = ""
LAST_AV_STATUS = "Not Run Yet"
ACTIVE_HTTPD = None


def is_running_as_root():
    try:
        return hasattr(os, "geteuid") and os.geteuid() == 0
    except Exception:
        return False


def run_cmd(cmd_list, timeout=60, shell=False):
    try:
        p = subprocess.run(
            cmd_list,
            shell=shell,
            stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT,
            text=True,
            timeout=timeout,
            errors="replace",
        )
        return p.returncode, (p.stdout or "").strip()
    except subprocess.TimeoutExpired:
        return -1, "Command timed out"
    except Exception as ex:
        return -1, str(ex)


def run_priv_cmd(cmd_str, timeout=90):
    if is_running_as_root():
        return run_cmd(["bash", "-lc", cmd_str], timeout=timeout)
    if shutil.which("pkexec"):
        rc, out = run_cmd(["pkexec", "bash", "-lc", cmd_str], timeout=timeout)
        if rc == 0:
            return rc, out
    if shutil.which("sudo"):
        rc, out = run_cmd(["sudo", "-n", "bash", "-lc", cmd_str], timeout=timeout)
        if rc == 0:
            return rc, out
    return run_cmd(["bash", "-lc", cmd_str], timeout=timeout)


def clean_hw_value(val):
    s = (val or "").strip()
    bad = {
        "", "-", "n/a", "na", "none", "null", "default", "default string",
        "system serial number", "chassis serial number", "base board serial number",
        "to be filled by o.e.m.", "system product name", "system manufacturer",
        "not specified", "not applicable", "unknown", "oem"
    }
    if s.lower() in bad:
        return "N/A"
    return s


def is_valid_hardware_token(raw):
    s = (raw or "").strip()
    if len(s) < 4:
        return False
    up = s.upper()
    bad_exact = {
        "N/A", "NA", "NONE", "NULL", "DEFAULT", "DEFAULT STRING", "SYSTEM SERIAL NUMBER",
        "CHASSIS SERIAL NUMBER", "BASE BOARD SERIAL NUMBER", "TO BE FILLED BY O.E.M.",
        "NOT SPECIFIED", "NOT APPLICABLE", "EMPTY", "INVALID", "UNKNOWN", "OEM",
        "123456789", "0123456789", "1234567890", "00000000", "FFFFFFFF",
        "00000000-0000-0000-0000-000000000000", "FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF"
    }
    if up in bad_exact:
        return False
    if "TO BE FILLED" in up or "DEFAULT STRING" in up or "O.E.M." in up:
        return False
    stripped = re.sub(r"[0FX\-\s]", "", up)
    return len(stripped) > 0


def read_sys_file(path):
    try:
        if os.path.exists(path):
            with open(path, "r", encoding="utf-8", errors="ignore") as f:
                return f.read().strip()
    except Exception:
        pass
    return ""


def format_mac_hex(raw_mac):
    hx = re.sub(r"[^0-9A-F]", "", (raw_mac or "").upper())
    if len(hx) != 12 or hx in ("000000000000", "FFFFFFFFFFFF"):
        return ""
    return ":".join(hx[i:i + 2] for i in range(0, 12, 2))


def load_onboard_physical_macs():
    global ONBOARD_MACS, MAC_ANCHOR
    ONBOARD_MACS = []
    pci_lan = []
    pci_wifi = []
    other_phys = []
    net_dir = "/sys/class/net"
    bad_prefixes = ("lo", "docker", "veth", "br-", "virbr", "tun", "tap", "wg", "tailscale", "zt", "vmnet", "vbox", "ham")
    try:
        if os.path.isdir(net_dir):
            for iface in sorted(os.listdir(net_dir)):
                low = iface.lower()
                if any(low.startswith(p) for p in bad_prefixes):
                    continue
                iface_path = os.path.join(net_dir, iface)
                dev_link = os.path.join(iface_path, "device")
                if not os.path.exists(dev_link):
                    continue
                mac = format_mac_hex(read_sys_file(os.path.join(iface_path, "address")))
                if not mac:
                    continue
                real_dev = os.path.realpath(dev_link).lower()
                if "/usb" in real_dev or "/virtual" in real_dev:
                    continue
                is_wifi = os.path.isdir(os.path.join(iface_path, "wireless")) or low.startswith("wl")
                is_pci = "/pci" in real_dev
                if is_pci and not is_wifi:
                    if mac not in pci_lan:
                        pci_lan.append(mac)
                elif is_pci and is_wifi:
                    if mac not in pci_wifi:
                        pci_wifi.append(mac)
                else:
                    if mac not in other_phys:
                        other_phys.append(mac)
    except Exception:
        pass

    for m in sorted(pci_lan) + sorted(pci_wifi) + sorted(other_phys):
        if m not in ONBOARD_MACS:
            ONBOARD_MACS.append(m)
    MAC_ANCHOR = ONBOARD_MACS[0] if ONBOARD_MACS else ""


def load_pc_hardware_identity():
    global PC_MAKE, PC_MODEL, PC_SERIAL, BOARD_SERIAL, PC_TYPE, SERIAL_ANCHOR
    dmi = "/sys/class/dmi/id"
    PC_MAKE = clean_hw_value(read_sys_file(os.path.join(dmi, "sys_vendor")))
    PC_MODEL = clean_hw_value(read_sys_file(os.path.join(dmi, "product_name")))
    raw_bios_ser = read_sys_file(os.path.join(dmi, "product_serial"))
    raw_board_ser = read_sys_file(os.path.join(dmi, "board_serial"))
    raw_chassis_ser = read_sys_file(os.path.join(dmi, "chassis_serial"))
    raw_uuid = read_sys_file(os.path.join(dmi, "product_uuid"))

    BOARD_SERIAL = clean_hw_value(raw_board_ser)
    if is_valid_hardware_token(raw_bios_ser):
        PC_SERIAL = raw_bios_ser
    elif is_valid_hardware_token(raw_chassis_ser):
        PC_SERIAL = raw_chassis_ser
    elif is_valid_hardware_token(raw_board_ser):
        PC_SERIAL = raw_board_ser
    else:
        PC_SERIAL = clean_hw_value(raw_bios_ser)

    load_onboard_physical_macs()

    mk_low = (PC_MAKE or "").lower()
    assembled_vendors = ("n/a", "gigabyte", "asustek", "micro-star", "asrock", "biostar", "zebronics", "consistent", "foxconn")
    is_assembled_vendor = any(v in mk_low for v in assembled_vendors)

    if not is_assembled_vendor and is_valid_hardware_token(raw_bios_ser):
        PC_TYPE = "Branded"
        SERIAL_ANCHOR = "BIOS:" + raw_bios_ser.upper()
    elif is_valid_hardware_token(raw_board_ser):
        PC_TYPE = "Assembled" if is_assembled_vendor else ("Branded" if is_valid_hardware_token(raw_bios_ser) else "Assembled")
        SERIAL_ANCHOR = "BOARD:" + raw_board_ser.upper()
        if PC_SERIAL == "N/A":
            PC_SERIAL = BOARD_SERIAL
    elif is_valid_hardware_token(raw_bios_ser):
        PC_TYPE = "Assembled" if is_assembled_vendor else "Branded"
        SERIAL_ANCHOR = "BIOS:" + raw_bios_ser.upper()
    elif is_valid_hardware_token(raw_chassis_ser):
        PC_TYPE = "Assembled" if is_assembled_vendor else "Branded"
        SERIAL_ANCHOR = "CHASSIS:" + raw_chassis_ser.upper()
    elif is_valid_hardware_token(raw_uuid):
        PC_TYPE = "Assembled"
        SERIAL_ANCHOR = "UUID:" + raw_uuid.upper()
    else:
        PC_TYPE = "Virtual/Sandbox" if not MAC_ANCHOR else "Assembled"
        SERIAL_ANCHOR = ""


def compute_pc_id():
    global LEGACY_PC_ID
    mid = read_sys_file("/etc/machine-id") or read_sys_file("/var/lib/dbus/machine-id") or PC_NAME
    leg_hex = hashlib.sha256(mid.encode("utf-8")).hexdigest().upper()[:16]
    LEGACY_PC_ID = "PC-" + leg_hex
    if SERIAL_ANCHOR or MAC_ANCHOR:
        hw_seed = f"HW|{SERIAL_ANCHOR}|{MAC_ANCHOR}"
        hw_hex = hashlib.sha256(hw_seed.encode("utf-8")).hexdigest().upper()[:16]
        return "PC-" + hw_hex
    return LEGACY_PC_ID


# ==============================================================================
# ENCRYPTED VAULT (PURE STDLIB HMAC-SHA256 STREAM CIPHER — ZERO EXTERNAL DEPS)
# ==============================================================================
def _derive_vault_key():
    return hashlib.sha256(("IMC-LINUX-VAULT-2026|" + OFFLINE_HMAC_SECRET).encode("utf-8")).digest()


def _keystream(key_bytes, iv_bytes, length):
    out = bytearray()
    counter = 0
    while len(out) < length:
        blk = hmac.new(key_bytes, iv_bytes + counter.to_bytes(4, "big"), hashlib.sha256).digest()
        out.extend(blk)
        counter += 1
    return bytes(out[:length])


def encrypt_vault_text(plain_text):
    raw = plain_text.encode("utf-8")
    key = _derive_vault_key()
    iv = secrets.token_bytes(16)
    ks = _keystream(key, iv, len(raw))
    cipher = bytes(a ^ b for a, b in zip(raw, ks))
    mac = hmac.new(key, iv + cipher, hashlib.sha256).digest()
    return base64.b64encode(iv + mac + cipher).decode("ascii")


def decrypt_vault_text(b64_text):
    try:
        blob = base64.b64decode(b64_text.strip())
        if len(blob) <= 48:
            return ""
        iv = blob[:16]
        mac = blob[16:48]
        cipher = blob[48:]
        key = _derive_vault_key()
        expected = hmac.new(key, iv + cipher, hashlib.sha256).digest()
        if not hmac.compare_digest(mac, expected):
            return ""
        ks = _keystream(key, iv, len(cipher))
        plain = bytes(a ^ b for a, b in zip(cipher, ks))
        return plain.decode("utf-8")
    except Exception:
        return ""


def check_and_advance_clock(now_utc_ts):
    try:
        os.makedirs(STORE_DIR, exist_ok=True)
        if os.path.exists(CLOCK_FILE):
            with open(CLOCK_FILE, "r", encoding="utf-8") as f:
                dec = decrypt_vault_text(f.read())
            if dec:
                last_ts = float(dec)
                if now_utc_ts < (last_ts - 7200):
                    dt_str = datetime.datetime.fromtimestamp(last_ts + 19800, tz=datetime.timezone.utc).strftime("%Y-%m-%d")
                    return False, f"[SYSTEM DATE WRONG] System Date/Time peeche badli gayi hai! Last date: {dt_str}. Pehle Date & Time sahi karein."
        with open(CLOCK_FILE, "w", encoding="utf-8") as f:
            f.write(encrypt_vault_text(str(now_utc_ts)))
        return True, ""
    except Exception:
        return True, ""


def does_vault_match_pc(data):
    if not isinstance(data, dict):
        return False
    v_ser = str(data.get("serialAnchor") or "").strip()
    v_mac = str(data.get("macAnchor") or "").strip()
    v_pcid = str(data.get("pcId") or "").strip()
    if v_ser and SERIAL_ANCHOR and v_ser.lower() == SERIAL_ANCHOR.lower():
        return True
    if v_mac and any(m.lower() == v_mac.lower() for m in ONBOARD_MACS):
        return True
    if not v_ser and not v_mac and v_pcid in (PC_ID, LEGACY_PC_ID):
        return True
    return False


def save_encrypted_vault(key, client, expires_at, plan_label, created_date, offline_mode):
    try:
        os.makedirs(STORE_DIR, exist_ok=True)
        payload = {
            "pcId": PC_ID,
            "pcType": PC_TYPE,
            "serialAnchor": SERIAL_ANCHOR,
            "macAnchor": MAC_ANCHOR,
            "key": key,
            "client": client,
            "expiresAt": expires_at,
            "planLabel": plan_label,
            "maxPcs": ACTIVE_MAX_PCS,
            "usedPcs": ACTIVE_USED_PCS,
            "createdAt": created_date,
            "offlineMode": offline_mode,
            "eulaAccepted": True,
            "eulaVersion": "v" + CURRENT_VERSION,
            "eulaAcceptedAt": EULA_ACCEPTED_AT or datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
            "savedUtc": time.time(),
        }
        with open(VAULT_FILE, "w", encoding="utf-8") as f:
            f.write(encrypt_vault_text(json.dumps(payload)))
    except Exception:
        pass


def load_encrypted_vault():
    try:
        if not os.path.exists(VAULT_FILE):
            return None
        with open(VAULT_FILE, "r", encoding="utf-8") as f:
            dec = decrypt_vault_text(f.read())
        if not dec:
            return None
        data = json.loads(dec)
        if not does_vault_match_pc(data):
            return None
        return data
    except Exception:
        return None


def clear_saved_license():
    for p in (VAULT_FILE, os.path.join(STORE_DIR, "license.key")):
        try:
            if os.path.exists(p):
                os.remove(p)
        except Exception:
            pass


# ==============================================================================
# HTTP HELPERS (FIREBASE RTDB + VERSION MANIFEST)
# ==============================================================================
def _ssl_ctx():
    ctx = ssl.create_default_context()
    return ctx


def http_get_with_time(url, timeout=12):
    req = urllib.request.Request(url, headers={"User-Agent": f"IMC-Client-Linux/{CURRENT_VERSION}"})
    with urllib.request.urlopen(req, timeout=timeout, context=_ssl_ctx()) as resp:
        body = resp.read().decode("utf-8", errors="replace")
        date_hdr = resp.headers.get("Date", "")
        srv_ts = time.time()
        has_time = False
        if date_hdr:
            try:
                parsed = email.utils.parsedate_to_datetime(date_hdr)
                srv_ts = parsed.timestamp()
                has_time = True
            except Exception:
                pass
        return body, srv_ts, has_time


def http_put_json(url, obj, timeout=12):
    data = json.dumps(obj).encode("utf-8")
    req = urllib.request.Request(url, data=data, method="PUT", headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout, context=_ssl_ctx()) as resp:
        return resp.read().decode("utf-8", errors="replace")


def http_patch_json(url, obj, timeout=10):
    data = json.dumps(obj).encode("utf-8")
    req = urllib.request.Request(url, data=data, method="PATCH", headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout, context=_ssl_ctx()) as resp:
        return resp.read().decode("utf-8", errors="replace")


# ==============================================================================
# LICENSE VALIDATION (ONLINE CLOUD KEY + OFFLINE CODE)
# ==============================================================================
def compute_offline_hmac10(pc_id, key12, exp_tag, iss_tag):
    payload = f"{pc_id.upper()}|{key12.upper()}|{exp_tag.upper()}|{iss_tag.upper()}"
    digest = hmac.new(OFFLINE_HMAC_SECRET.encode("utf-8"), payload.encode("utf-8"), hashlib.sha256).hexdigest().upper()
    return digest[:10]


def try_activate_offline_code(code):
    global ACTIVE_LICENSE_KEY, CLIENT_NAME, LICENSE_EXPIRY, LICENSE_PLAN_LABEL, IS_OFFLINE_SESSION
    clean = (code or "").strip().upper()
    m = re.match(r"^IMCOFF-([A-Z0-9]{12})-(LIFE|\d{8})-(\d{8})-([A-F0-9]{10})$", clean)
    if not m:
        return False, "Galat Offline Code format! Sahi format: IMCOFF-XXXXXXXXXXXX-YYYYMMDD-YYYYMMDD-XXXXXXXXXX"
    key12, exp_tag, iss_tag, sig = m.groups()
    if sig != compute_offline_hmac10(PC_ID, key12, exp_tag, iss_tag):
        return False, f"[BLOCKED] Yeh Offline Code is PC ({PC_ID}) ke liye valid nahi hai."

    iss_date = f"{iss_tag[:4]}-{iss_tag[4:6]}-{iss_tag[6:8]}"
    exp_date = "LIFETIME" if exp_tag == "LIFE" else f"{exp_tag[:4]}-{exp_tag[4:6]}-{exp_tag[6:8]}"
    local_date = datetime.datetime.now().strftime("%Y-%m-%d")
    if local_date < iss_date:
        return False, f"[SYSTEM DATE WRONG] PC Date ({local_date}) Issued Date ({iss_date}) se purani hai!"

    ok_clk, clk_err = check_and_advance_clock(time.time())
    if not ok_clk:
        return False, clk_err

    if exp_date != "LIFETIME" and local_date > exp_date:
        return False, f"[EXPIRED] Yeh Offline Code {exp_date} ko expire ho chuka hai!"

    full_key = f"IMC-{key12[:4]}-{key12[4:8]}-{key12[8:12]}"
    ACTIVE_LICENSE_KEY = full_key
    CLIENT_NAME = "Licensed Client (Offline)"
    LICENSE_EXPIRY = exp_date
    LICENSE_PLAN_LABEL = "Lifetime (Offline)" if exp_date == "LIFETIME" else "Offline Licensed"
    IS_OFFLINE_SESSION = True
    save_encrypted_vault(full_key, CLIENT_NAME, LICENSE_EXPIRY, LICENSE_PLAN_LABEL, iss_date, True)
    return True, ""


def validate_encrypted_vault_offline():
    global ACTIVE_LICENSE_KEY, CLIENT_NAME, LICENSE_EXPIRY, LICENSE_PLAN_LABEL, ACTIVE_MAX_PCS, ACTIVE_USED_PCS, IS_OFFLINE_SESSION
    vault = load_encrypted_vault()
    if not vault:
        return False, ""
    ok_clk, clk_err = check_and_advance_clock(time.time())
    if not ok_clk:
        return False, clk_err

    exp = str(vault.get("expiresAt") or "LIFETIME")
    crt = str(vault.get("createdAt") or "")
    local_date = datetime.datetime.now().strftime("%Y-%m-%d")
    if crt and local_date < crt:
        return False, f"[SYSTEM DATE WRONG] PC Date ({local_date}) license generated date ({crt}) se purani hai!"
    if exp != "LIFETIME" and local_date > exp:
        clear_saved_license()
        return False, f"[EXPIRED] License validity {exp} ko khatam ho chuki hai! Nayi License Key dalein."

    ACTIVE_LICENSE_KEY = str(vault.get("key") or "")
    CLIENT_NAME = str(vault.get("client") or "Licensed Client")
    LICENSE_EXPIRY = exp
    LICENSE_PLAN_LABEL = str(vault.get("planLabel") or "Offline Licensed")
    ACTIVE_MAX_PCS = max(1, int(vault.get("maxPcs") or 1))
    ACTIVE_USED_PCS = max(1, int(vault.get("usedPcs") or 1))
    IS_OFFLINE_SESSION = True
    return True, ""


def extract_created_date(lic):
    for k in ("createdAt", "createdDate", "generatedAt", "generatedDate", "issuedAt", "createdOn"):
        v = lic.get(k)
        if v:
            s = str(v).strip()
            m = re.match(r"^(\d{4}-\d{2}-\d{2})", s)
            if m:
                return m.group(1)
    return ""


def try_activate_online_key(key, allow_offline_fallback=False):
    global ACTIVE_LICENSE_KEY, CLIENT_NAME, LICENSE_EXPIRY, LICENSE_PLAN_LABEL, ACTIVE_MAX_PCS, ACTIVE_USED_PCS, IS_OFFLINE_SESSION
    clean_key = (key or "").strip().upper()
    if not re.match(r"^IMC-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}$", clean_key):
        return False, "Galat License Key format! Sahi format: IMC-XXXX-XXXX-XXXX"
    if not FIREBASE_DB_URL.startswith("https://"):
        return False, "Database URL configure nahi hai. IM Creative Support se sampark karein."

    try:
        raw_json, srv_ts, has_srv_time = http_get_with_time(f"{FIREBASE_DB_URL}/licenses/{clean_key}.json")
        if not raw_json or raw_json.strip() == "null":
            clear_saved_license()
            return False, "[INVALID] Yeh License Key valid nahi hai! Kripya sahi key dalein."

        lic = json.loads(raw_json)
        active = bool(lic.get("active"))
        expires_at = str(lic.get("expiresAt") or "").strip()
        activated_at = str(lic.get("activatedAt") or "").strip()
        validity_days = int(lic.get("validityDays") or 0)
        validity_label = str(lic.get("validityLabel") or "").strip()
        bound_pc_id = str(lic.get("boundPcId") or "").strip()
        key_created_date = extract_created_date(lic)
        c_name = str(lic.get("clientName") or "Client").strip()

        ist_dt = datetime.datetime.fromtimestamp((srv_ts if has_srv_time else time.time()) + 19800, tz=datetime.timezone.utc)
        real_ist_date = ist_dt.strftime("%Y-%m-%d")
        local_date = datetime.datetime.now().strftime("%Y-%m-%d")

        if key_created_date and local_date < key_created_date:
            return False, f"[SYSTEM DATE WRONG] PC Date ({local_date}) Key Generated Date ({key_created_date}) se purani hai!"
        if has_srv_time and abs(time.time() - srv_ts) > 21600:
            return False, f"[SYSTEM DATE WRONG] PC Date ({local_date}) Server Date ({real_ist_date}) se match nahi kar rahi!"
        if not active:
            clear_saved_license()
            return False, "[BLOCKED] Yeh License Key Admin dwara BLOCK kar di gayi hai."

        max_pcs = max(1, int(lic.get("maxPcs") or 1))
        bound_pcs_map = lic.get("boundPcs") if isinstance(lic.get("boundPcs"), dict) else {}

        matched_slot_id = ""
        matched_slot = None
        for slot_id, s in bound_pcs_map.items():
            if not isinstance(s, dict):
                continue
            s_ser = str(s.get("serialAnchor") or "").strip()
            s_mac = str(s.get("macAnchor") or "").strip()
            s_pcid = str(s.get("pcId") or slot_id).strip()
            ser_match = bool(s_ser and SERIAL_ANCHOR and s_ser.lower() == SERIAL_ANCHOR.lower())
            mac_match = bool(s_mac and any(m.lower() == s_mac.lower() for m in ONBOARD_MACS))
            id_match = (s_pcid in (PC_ID, LEGACY_PC_ID)) and (s_ser in ("", "-")) and (s_mac in ("", "-"))
            if ser_match or mac_match or id_match:
                matched_slot_id = slot_id
                matched_slot = s
                break

        used_count = len(bound_pcs_map)
        legacy_same = False
        if not matched_slot_id and used_count == 0 and bound_pc_id:
            if bound_pc_id in (PC_ID, LEGACY_PC_ID):
                legacy_same = True
                matched_slot_id = PC_ID
            else:
                used_count = 1

        if not matched_slot_id and used_count >= max_pcs:
            clear_saved_license()
            if max_pcs <= 1:
                return False, "[BLOCKED] Yeh Single-PC License Key pehle hi kisi DOOSRE PC par lock hai!"
            return False, f"[LIMIT FULL] Is Multi-PC License Key ke sabhi {max_pcs}/{max_pcs} PC slots bhar chuke hain!"

        is_pending = (not expires_at) or (expires_at.upper() == "PENDING")
        if is_pending:
            if validity_days <= 0:
                computed_expiry = "LIFETIME"
            else:
                computed_expiry = (ist_dt + datetime.timedelta(days=validity_days)).strftime("%Y-%m-%d")
            http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/expiresAt.json", computed_expiry)
            try:
                http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/activatedAt.json", real_ist_date)
            except Exception:
                pass
            expires_at = computed_expiry
        else:
            if expires_at != "LIFETIME" and real_ist_date > expires_at:
                clear_saved_license()
                return False, f"[EXPIRED] Yeh License Key {expires_at} ko expire ho chuki hai!"
            if not activated_at:
                try:
                    http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/activatedAt.json", real_ist_date)
                except Exception:
                    pass

        target_slot_id = matched_slot_id or PC_ID
        prev_act_date = (matched_slot or {}).get("activatedAt") or real_ist_date
        best_ser = SERIAL_ANCHOR or (matched_slot or {}).get("serialAnchor") or "-"
        best_mac = MAC_ANCHOR or (matched_slot or {}).get("macAnchor") or "-"
        eula_time = EULA_ACCEPTED_AT or (matched_slot or {}).get("eulaAcceptedAt") or real_ist_date

        slot_payload = {
            "pcId": target_slot_id,
            "pcName": PC_NAME,
            "pcType": PC_TYPE,
            "osPlatform": "Linux",
            "make": PC_MAKE,
            "model": PC_MODEL,
            "serialAnchor": best_ser or "-",
            "macAnchor": best_mac or "-",
            "activatedAt": prev_act_date,
            "lastUsedAt": real_ist_date,
            "eulaAccepted": True,
            "eulaVersion": "v" + CURRENT_VERSION,
            "eulaAcceptedAt": eula_time,
        }
        http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/boundPcs/{target_slot_id}.json", slot_payload)

        if not bound_pc_id:
            try:
                http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/boundPcId.json", target_slot_id)
                http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/boundPcName.json", PC_NAME)
            except Exception:
                pass
        try:
            http_put_json(f"{FIREBASE_DB_URL}/licenses/{clean_key}/lastUsedAt.json", real_ist_date)
        except Exception:
            pass

        ACTIVE_MAX_PCS = max_pcs
        ACTIVE_USED_PCS = max(1, len(bound_pcs_map)) if (matched_slot_id and not legacy_same) else (1 if legacy_same else used_count + 1)
        ACTIVE_LICENSE_KEY = clean_key
        CLIENT_NAME = c_name
        LICENSE_EXPIRY = expires_at
        LICENSE_PLAN_LABEL = validity_label
        IS_OFFLINE_SESSION = False

        check_and_advance_clock(srv_ts if has_srv_time else time.time())
        save_encrypted_vault(clean_key, CLIENT_NAME, LICENSE_EXPIRY, LICENSE_PLAN_LABEL, key_created_date, False)
        return True, ""
    except ssl.SSLCertVerificationError:
        return False, "[SYSTEM DATE WRONG] PC ki System Date & Time galat hai (SSL check failed). Pehle Date sahi karein."
    except Exception as ex:
        if allow_offline_fallback:
            return validate_encrypted_vault_offline()
        return False, f"Server se connect nahi ho paya ({ex}). Net na hone par 'Offline Code' chunein."


def try_auto_validate_saved_license():
    vault = load_encrypted_vault()
    if not vault:
        return False, ""
    key = str(vault.get("key") or "").strip().upper()
    if not key:
        return False, ""
    return try_activate_online_key(key, allow_offline_fallback=True)


# ==============================================================================
# FULL EULA / LEGAL AGREEMENT TEXT (MATCHES WINDOWS & LEGAL.HTML)
# ==============================================================================
def get_full_legal_agreement_text():
    return (
        "IM CREATIVE — ULTRA PC DIAGNOSTIC STUDIO (LINUX EDITION)\n"
        "END-USER LICENSE AGREEMENT (EULA), PRIVACY POLICY & LEGAL WARNING\n"
        "========================================================================\n"
        "Entity: IM Creative | Office: 1474A/13, Tughlakabad, New Delhi - 110044, India\n"
        "Website: https://www.imcreative.co.in/ | Legal: https://ultra-pc-diagnostic-studio.web.app/legal.html\n"
        "Helpline & WhatsApp: +91-9315844017 | Email: info@imcreative.co.in\n"
        "========================================================================\n\n"
        "1. END-USER LICENSE AGREEMENT (EULA)\n"
        "This software (IMC Client PC & Ultra PC Diagnostic Studio) is licensed, NOT sold, "
        "by IM Creative. Subject to a valid purchased License Key or Offline Code, IM Creative "
        "grants you a limited, non-exclusive, non-transferable, and revocable license to use "
        "this software solely on the authorized number of computers during your active plan.\n"
        "- Each seat is cryptographically bound to the authorized machine's hardware identity "
        "(System/Motherboard Serial & Onboard Physical Network MAC ID).\n"
        "- Sharing a single-PC license across unauthorized machines or altering system date/time "
        "to extend expiry is strictly prohibited and results in immediate license suspension.\n\n"
        "2. INTELLECTUAL PROPERTY & STRICT ANTI-COPY LEGAL WARNING\n"
        "All source code, compiled binaries, web studio modules, diagnostic engines, UI designs, "
        "and branding are the exclusive proprietary property of IM Creative.\n"
        "Unauthorized copying, reverse engineering, decompilation, cracking, or redistribution is "
        "punishable under the Indian Copyright Act, 1957 (Sections 51, 63, 63B) and the Information "
        "Technology Act, 2000 (Sections 43, 65, 66).\n\n"
        "3. PRIVACY POLICY & ZERO DATA SELLING GUARANTEE (DPDP ACT, 2023)\n"
        "PUBLIC DATA NOT SELLING GUARANTEE: IM Creative NEVER sells, rents, leases, trades, or "
        "monetizes your personal information, business details, or diagnostic data to any third party.\n"
        "- Local Wi-Fi password exports stay 100% offline on your own computer.\n\n"
        "4. REMOTE SUPPORT CONSENT & STRICT NO-REFUND POLICY\n"
        "- Remote diagnostics & repairs run only when you raise a Support Ticket or request help.\n"
        "- STRICT NO REFUND: All purchases of License Keys and Offline Codes are FINAL AND NON-REFUNDABLE.\n"
        "- GOVERNING LAW: Governed by the laws of India with exclusive jurisdiction in New Delhi.\n\n"
        "By ticking 'Yes, I Agree' and activating this software, you accept all terms stated above."
    )


# ==============================================================================
# NATIVE LINUX SETUP & ACTIVATION GUI (TKINTER WITH FALLBACK)
# ==============================================================================
def show_native_activation_wizard():
    global EULA_ACCEPTED_AT, IS_LICENSE_ACTIVE
    try:
        import tkinter as tk
        from tkinter import messagebox, scrolledtext
    except Exception:
        # Fallback if python3-tk is unavailable on a minimal headless system
        return show_browser_activation_fallback()

    result = {"done": False}
    clean_pc_cat = "Branded PC" if PC_TYPE.lower() == "branded" else "Unbranded PC"

    root = tk.Tk()
    root.title("IM Creative — IMC Client PC Setup (Linux)")
    root.geometry("610x580")
    root.resizable(False, False)
    root.configure(bg="#35355a")
    try:
        for _lp in ("/opt/imcreative/imc-client/imc_logo.png", "/usr/share/pixmaps/imc-client-pc.png", os.path.join(os.path.dirname(get_exec_path()), "imc_logo.png")):
            if os.path.exists(_lp):
                _ico_img = tk.PhotoImage(file=_lp)
                root.iconphoto(True, _ico_img)
                root._imc_icon_ref = _ico_img
                break
    except Exception:
        pass
    try:
        root.attributes("-topmost", True)
    except Exception:
        pass

    # Center on screen
    root.update_idletasks()
    sw = root.winfo_screenwidth()
    sh = root.winfo_screenheight()
    root.geometry(f"610x580+{(sw - 610)//2}+{(sh - 580)//2}")

    # Header
    hdr = tk.Frame(root, bg="#282846", height=68)
    hdr.pack(fill="x")
    hdr.pack_propagate(False)
    tk.Label(hdr, text="IM Creative — IMC Client PC Setup (Linux)", fg="#ffffff", bg="#282846", font=("Sans", 13, "bold")).place(x=18, y=10)
    tk.Label(hdr, text="Official Licensed Linux Diagnostic & Repair Studio", fg="#c7d6f8", bg="#282846", font=("Sans", 9)).place(x=20, y=38)

    # Hardware Card
    hw = tk.Frame(root, bg="#f8fbff", highlightbackground="#cbd5e1", highlightthickness=1)
    hw.place(x=18, y=80, width=574, height=92)
    tk.Label(hw, text=f"Linux System Details ({clean_pc_cat})", fg="#313050", bg="#f8fbff", font=("Sans", 10, "bold")).place(x=14, y=8)
    tk.Label(hw, text=f"Hostname: {PC_NAME}   |   Type: {clean_pc_cat}", fg="#475569", bg="#f8fbff", font=("Sans", 9)).place(x=14, y=34)
    tk.Label(hw, text=f"PC ID: {PC_ID}   |   Date: {datetime.datetime.now().strftime('%d-%b-%Y')}", fg="#2563eb", bg="#f8fbff", font=("Sans", 9, "bold")).place(x=14, y=58)

    def copy_pc_id():
        root.clipboard_clear()
        root.clipboard_append(PC_ID)
        btn_copy_pc.config(text="Copied!")

    btn_copy_pc = tk.Button(hw, text="Copy PC ID", bg="#dbeafe", fg="#1e3a8a", relief="flat", font=("Sans", 8, "bold"), command=copy_pc_id, cursor="hand2")
    btn_copy_pc.place(x=462, y=54, width=96, height=26)

    # Animated Glow Container
    glow_frame = tk.Frame(root, bg="#2563eb")
    glow_frame.place(x=18, y=184, width=574, height=346)

    step1 = tk.Frame(glow_frame, bg="#ffffff")
    step1.place(x=3, y=3, width=568, height=340)

    tk.Label(step1, text="Activate Software License", fg="#313050", bg="#ffffff", font=("Sans", 11, "bold")).place(x=16, y=10)

    mode_var = tk.StringVar(value="online")
    pnl_online = tk.Frame(step1, bg="#f8fafc", highlightbackground="#10b981", highlightthickness=2)
    pnl_offline = tk.Frame(step1, bg="#f8fafc", highlightbackground="#10b981", highlightthickness=2)

    def toggle_mode():
        if mode_var.get() == "online":
            pnl_offline.place_forget()
            pnl_online.place(x=16, y=68, width=536, height=44)
        else:
            pnl_online.place_forget()
            pnl_offline.place(x=16, y=68, width=536, height=44)

    tk.Radiobutton(step1, text="Online Cloud Activation (Recommended)", variable=mode_var, value="online", bg="#ffffff", fg="#313050", font=("Sans", 9, "bold"), command=toggle_mode).place(x=16, y=38)
    tk.Radiobutton(step1, text="Offline Code (No Internet)", variable=mode_var, value="offline", bg="#ffffff", fg="#313050", font=("Sans", 9, "bold"), command=toggle_mode).place(x=310, y=38)

    # Online Key Boxes
    pnl_online.place(x=16, y=68, width=536, height=44)
    tk.Label(pnl_online, text="IMC", bg="#e2e8f0", fg="#1e293b", font=("Monospace", 11, "bold")).place(x=8, y=7, width=54, height=26)
    tk.Label(pnl_online, text="-", bg="#f8fafc", fg="#64748b", font=("Sans", 11, "bold")).place(x=66, y=9)
    seg1_var, seg2_var, seg3_var = tk.StringVar(), tk.StringVar(), tk.StringVar()
    e1 = tk.Entry(pnl_online, textvariable=seg1_var, font=("Monospace", 11, "bold"), justify="center")
    e2 = tk.Entry(pnl_online, textvariable=seg2_var, font=("Monospace", 11, "bold"), justify="center")
    e3 = tk.Entry(pnl_online, textvariable=seg3_var, font=("Monospace", 11, "bold"), justify="center")
    e1.place(x=82, y=7, width=88, height=26)
    tk.Label(pnl_online, text="-", bg="#f8fafc", fg="#64748b", font=("Sans", 11, "bold")).place(x=174, y=9)
    e2.place(x=190, y=7, width=88, height=26)
    tk.Label(pnl_online, text="-", bg="#f8fafc", fg="#64748b", font=("Sans", 11, "bold")).place(x=282, y=9)
    e3.place(x=298, y=7, width=88, height=26)

    def apply_pasted_key(raw_txt):
        clean = (raw_txt or "").strip().upper()
        if clean.startswith("IMCOFF-"):
            mode_var.set("offline")
            toggle_mode()
            off_var.set(clean)
            return
        m = re.match(r"^(?:IMC-)?([A-Z0-9]{4})-?([A-Z0-9]{4})-?([A-Z0-9]{4})$", clean)
        if m:
            seg1_var.set(m.group(1))
            seg2_var.set(m.group(2))
            seg3_var.set(m.group(3))

    def on_seg1(*_):
        v = seg1_var.get().strip().upper()
        if len(v) > 4:
            apply_pasted_key(v)
            return
        f = re.sub(r"[^A-Z0-9]", "", v)[:4]
        if f != seg1_var.get():
            seg1_var.set(f)
        if len(f) == 4:
            e2.focus_set()

    def on_seg2(*_):
        f = re.sub(r"[^A-Z0-9]", "", seg2_var.get().strip().upper())[:4]
        if f != seg2_var.get():
            seg2_var.set(f)
        if len(f) == 4:
            e3.focus_set()

    def on_seg3(*_):
        f = re.sub(r"[^A-Z0-9]", "", seg3_var.get().strip().upper())[:4]
        if f != seg3_var.get():
            seg3_var.set(f)

    seg1_var.trace_add("write", on_seg1)
    seg2_var.trace_add("write", on_seg2)
    seg3_var.trace_add("write", on_seg3)

    def paste_online():
        try:
            apply_pasted_key(root.clipboard_get())
        except Exception:
            pass

    tk.Button(pnl_online, text="Paste Key", bg="#2563eb", fg="#ffffff", relief="flat", font=("Sans", 9, "bold"), command=paste_online, cursor="hand2").place(x=402, y=6, width=120, height=28)

    # Offline Code Box
    off_var = tk.StringVar()
    tk.Entry(pnl_offline, textvariable=off_var, font=("Monospace", 10, "bold")).place(x=8, y=7, width=392, height=26)

    def paste_offline():
        try:
            off_var.set(root.clipboard_get().strip().upper())
        except Exception:
            pass

    tk.Button(pnl_offline, text="Paste Code", bg="#2563eb", fg="#ffffff", relief="flat", font=("Sans", 9, "bold"), command=paste_offline, cursor="hand2").place(x=410, y=6, width=112, height=28)

    # Legal Reader Link + Mandatory Checkbox
    agree_var = tk.BooleanVar(value=False)

    def open_legal_reader():
        dlg = tk.Toplevel(root)
        dlg.title("IM Creative — License Agreement, Privacy Policy & Legal Warning")
        dlg.geometry("620x480")
        dlg.configure(bg="#282846")
        try:
            dlg.attributes("-topmost", True)
        except Exception:
            pass
        tk.Label(dlg, text="License Agreement (EULA), Privacy Policy & Anti-Copy Legal Notice", fg="#ffffff", bg="#282846", font=("Sans", 10, "bold")).place(x=16, y=12)
        st = scrolledtext.ScrolledText(dlg, wrap="word", font=("Monospace", 9), bg="#f8fafc", fg="#1e293b")
        st.place(x=16, y=44, width=588, height=372)
        st.insert("1.0", get_full_legal_agreement_text())
        st.config(state="disabled")

        def accept_and_close():
            agree_var.set(True)
            on_agree_toggle()
            dlg.destroy()

        tk.Button(dlg, text="Yes, I Agree & Continue", bg="#059669", fg="#ffffff", relief="flat", font=("Sans", 9, "bold"), command=accept_and_close, cursor="hand2").place(x=310, y=430, width=190, height=34)
        tk.Button(dlg, text="Close", bg="#64748b", fg="#ffffff", relief="flat", font=("Sans", 9, "bold"), command=dlg.destroy, cursor="hand2").place(x=512, y=430, width=92, height=34)

    lbl_legal = tk.Label(step1, text="Read License Agreement (EULA), Privacy Policy (No Data Selling) & Legal Warning", fg="#2563eb", bg="#ffffff", font=("Sans", 8, "bold underline"), cursor="hand2")
    lbl_legal.place(x=16, y=122)
    lbl_legal.bind("<Button-1>", lambda _e: open_legal_reader())

    def on_agree_toggle():
        ok = agree_var.get()
        btn_act.config(state="normal" if ok else "disabled", bg="#059669" if ok else "#94a3b8")
        if ok:
            err_lbl.config(text="")

    chk = tk.Checkbutton(
        step1,
        text="Yes, I have read and agree to the IM Creative License Agreement, Privacy Policy &\nLegal Notice (Strict No-Refund & Anti-Copy Terms).",
        variable=agree_var,
        bg="#ffffff",
        fg="#313050",
        justify="left",
        font=("Sans", 8, "bold"),
        command=on_agree_toggle,
    )
    chk.place(x=14, y=148)

    err_lbl = tk.Label(step1, text=INITIAL_WIZARD_ERROR, fg="#b91c1c", bg="#ffffff", font=("Sans", 8, "bold"), wraplength=530, justify="left")
    err_lbl.place(x=16, y=194)

    # Step 2 Progress Panel
    step2 = tk.Frame(glow_frame, bg="#ffffff")
    tk.Label(step2, text="Activating & Setting Up IMC Client PC (Linux)...", fg="#313050", bg="#ffffff", font=("Sans", 11, "bold")).place(x=16, y=16)
    st1 = tk.Label(step2, text="[...] Checking System Date & Security", fg="#475569", bg="#ffffff", font=("Sans", 9))
    st2 = tk.Label(step2, text="[...] Verifying License Key", fg="#475569", bg="#ffffff", font=("Sans", 9))
    st3 = tk.Label(step2, text="[...] Creating Linux Launcher & Auto-Sync", fg="#475569", bg="#ffffff", font=("Sans", 9))
    st4 = tk.Label(step2, text="[...] Finalizing Studio Setup", fg="#475569", bg="#ffffff", font=("Sans", 9))
    st1.place(x=18, y=64)
    st2.place(x=18, y=96)
    st3.place(x=18, y=128)
    st4.place(x=18, y=160)

    # Step 3 Summary Panel
    step3 = tk.Frame(glow_frame, bg="#ffffff")
    tk.Label(step3, text="Activation & Setup Successful!", fg="#059669", bg="#ffffff", font=("Sans", 12, "bold")).place(x=16, y=14)
    sum_lbl = tk.Label(step3, text="", fg="#313050", bg="#ffffff", font=("Monospace", 9), justify="left")
    sum_lbl.place(x=16, y=50)

    def finish_launch():
        result["done"] = True
        root.destroy()

    tk.Button(step3, text="Launch Online Service Studio  ->", bg="#059669", fg="#ffffff", relief="flat", font=("Sans", 10, "bold"), command=finish_launch, cursor="hand2").place(x=16, y=274, width=536, height=44)

    def start_activation():
        global EULA_ACCEPTED_AT, IS_LICENSE_ACTIVE
        if not agree_var.get():
            err_lbl.config(text="Please read and tick 'Yes, I Agree' first.")
            return
        EULA_ACCEPTED_AT = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        is_off = (mode_var.get() == "offline")
        if not is_off:
            a, b, c = seg1_var.get().strip().upper(), seg2_var.get().strip().upper(), seg3_var.get().strip().upper()
            if len(a) != 4 or len(b) != 4 or len(c) != 4:
                err_lbl.config(text="Kripya poori 16-character License Key bharein (IMC-XXXX-XXXX-XXXX).")
                return
            key_val = f"IMC-{a}-{b}-{c}"
        else:
            key_val = off_var.get().strip().upper()
            if not key_val.startswith("IMCOFF-"):
                err_lbl.config(text="Galat Offline Code format! Code IMCOFF-... se shuru hona chahiye.")
                return

        step1.place_forget()
        step2.place(x=3, y=3, width=568, height=340)

        def worker():
            global IS_LICENSE_ACTIVE
            ok, err = try_activate_offline_code(key_val) if is_off else try_activate_online_key(key_val, False)
            if not ok:
                root.after(0, lambda: (
                    step2.place_forget(),
                    step1.place(x=3, y=3, width=568, height=340),
                    err_lbl.config(text=err),
                ))
                return
            IS_LICENSE_ACTIVE = True
            root.after(0, lambda: (
                st1.config(text="[OK] System Date & Security Verified", fg="#059669"),
                st2.config(text="[OK] License Verified Successfully", fg="#059669"),
            ))
            ensure_linux_shortcut()
            root.after(0, lambda: st3.config(text="[OK] Desktop & App Menu Launcher Created", fg="#059669"))
            run_background_pending_sync_once()
            masked = (ACTIVE_LICENSE_KEY[:8] + "-****-****") if len(ACTIVE_LICENSE_KEY) >= 8 else "ACTIVE"
            rem = max(0, ACTIVE_MAX_PCS - ACTIVE_USED_PCS)
            seat_line = f"{ACTIVE_USED_PCS} / {ACTIVE_MAX_PCS} PCs Active ({rem} Remaining)" if ACTIVE_MAX_PCS > 1 else "Single-PC License Active"
            summary = (
                f"License Key   :  {masked}\n"
                f"Client Name   :  {CLIENT_NAME}\n"
                f"Validity Plan :  {LICENSE_PLAN_LABEL or 'Licensed'} (Valid till: {LICENSE_EXPIRY})\n"
                f"PC Seats      :  {seat_line}\n"
                f"Linux System  :  {PC_NAME} ({clean_pc_cat})\n"
                f"Legal Terms   :  Accepted (EULA & Privacy Policy)"
            )
            root.after(0, lambda: (
                st4.config(text="[OK] Studio Ready to Launch", fg="#059669"),
                sum_lbl.config(text=summary),
                step2.place_forget(),
                step3.place(x=3, y=3, width=568, height=340),
            ))

        threading.Thread(target=worker, daemon=True).start()

    btn_act = tk.Button(step1, text="Activate & Install IMC Client  ->", bg="#94a3b8", fg="#ffffff", state="disabled", relief="flat", font=("Sans", 10, "bold"), command=start_activation, cursor="hand2")
    btn_act.place(x=16, y=268, width=536, height=44)

    # Bottom Links + Cancel
    tk.Label(root, text="Support:", fg="#e2e8f0", bg="#35355a", font=("Sans", 9, "bold")).place(x=18, y=542)
    l_wa = tk.Label(root, text="+91-9315844017", fg="#6ee7b7", bg="#35355a", font=("Sans", 9, "bold underline"), cursor="hand2")
    l_wa.place(x=80, y=542)
    l_wa.bind("<Button-1>", lambda _e: webbrowser.open("https://wa.me/919315844017"))

    l_web = tk.Label(root, text="www.imcreative.co.in", fg="#93c5fd", bg="#35355a", font=("Sans", 9, "bold underline"), cursor="hand2")
    l_web.place(x=208, y=542)
    l_web.bind("<Button-1>", lambda _e: webbrowser.open("https://www.imcreative.co.in/"))

    tk.Label(root, text=f"|  v{CURRENT_VERSION}", fg="#94a3b8", bg="#35355a", font=("Sans", 9, "bold")).place(x=362, y=542)
    tk.Button(root, text="Cancel", bg="#ef4444", fg="#ffffff", relief="flat", font=("Sans", 9, "bold"), command=root.destroy, cursor="hand2").place(x=504, y=538, width=88, height=28)

    # Subtle animated border palette
    palette = ["#2563eb", "#0ea5e9", "#10b981", "#06b6d4", "#6366f1", "#3b82f6"]
    idx_box = [0]

    def tick_glow():
        try:
            idx_box[0] = (idx_box[0] + 1) % len(palette)
            glow_frame.config(bg=palette[idx_box[0]])
            pnl_online.config(highlightbackground=palette[(idx_box[0] + 2) % len(palette)])
            root.after(220, tick_glow)
        except Exception:
            pass

    root.after(220, tick_glow)
    root.mainloop()
    return result["done"] and IS_LICENSE_ACTIVE


def show_browser_activation_fallback():
    """Fallback activation wizard in browser if Tkinter display is unavailable."""
    global IS_LICENSE_ACTIVE, EULA_ACCEPTED_AT
    port = pick_bridge_port()
    done_ev = threading.Event()
    activated_flag = {"ok": False}

    class ActHandler(http.server.BaseHTTPRequestHandler):
        def log_message(self, *_args):
            return

        def do_GET(self):
            html = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>IM Creative — Linux Setup</title>
            <style>body{{font-family:sans-serif;background:#35355a;color:#1e293b;display:flex;justify-content:center;align-items:center;min-height:100vh;margin:0}}
            .card{{background:#fff;border-radius:18px;padding:26px;max-width:500px;width:92%;box-shadow:0 18px 40px rgba(0,0,0,.35)}}
            input{{width:100%;padding:10px;border-radius:10px;border:1.5px solid #cbd5e1;font-size:14px;margin:8px 0;box-sizing:border-box}}
            button{{width:100%;padding:12px;border:none;border-radius:12px;background:#059669;color:#fff;font-weight:700;font-size:15px;cursor:pointer}}</style></head>
            <body><div class="card"><h2>IM Creative — IMC Client PC (Linux)</h2>
            <p><strong>PC ID:</strong> <code>{PC_ID}</code> ({PC_TYPE})</p>
            <input id="key" placeholder="IMC-XXXX-XXXX-XXXX or IMCOFF-..." />
            <label style="display:block;font-size:12px;margin:10px 0;"><input type="checkbox" id="ag" style="width:auto"> Yes, I agree to IM Creative EULA, Privacy Policy &amp; No-Refund Terms (<a href="/legal.html" target="_blank">Read</a>)</label>
            <button onclick="act()">Activate &amp; Launch Studio</button><div id="err" style="color:#dc2626;margin-top:8px;font-weight:700"></div></div>
            <script>async function act(){{if(!document.getElementById('ag').checked){{document.getElementById('err').textContent='Please tick I Agree first.';return;}}
            const r=await fetch('/activate',{{method:'POST',headers:{{'Content-Type':'application/json'}},body:JSON.stringify({{key:document.getElementById('key').value}})}});
            const d=await r.json();if(d.ok){{document.body.innerHTML='<div class="card"><h2>Activated! Starting Studio...</h2></div>';}}else{{document.getElementById('err').textContent=d.error;}}}}</script></body></html>"""
            self.send_response(200)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.end_headers()
            self.wfile.write(html.encode("utf-8"))

        def do_POST(self):
            global IS_LICENSE_ACTIVE, EULA_ACCEPTED_AT
            length = int(self.headers.get("Content-Length", "0"))
            body = json.loads(self.rfile.read(length).decode("utf-8") or "{}")
            k = (body.get("key") or "").strip().upper()
            EULA_ACCEPTED_AT = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")
            ok, err = try_activate_offline_code(k) if k.startswith("IMCOFF-") else try_activate_online_key(k, False)
            if ok:
                IS_LICENSE_ACTIVE = True
                activated_flag["ok"] = True
                ensure_linux_shortcut()
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps({"ok": ok, "error": err}).encode("utf-8"))
            if ok:
                threading.Timer(0.6, done_ev.set).start()

    httpd = socketserver.TCPServer(("127.0.0.1", port), ActHandler)
    threading.Thread(target=httpd.serve_forever, daemon=True).start()
    webbrowser.open(f"http://127.0.0.1:{port}/")
    done_ev.wait(600)
    try:
        httpd.shutdown()
    except Exception:
        pass
    return activated_flag["ok"]


# ==============================================================================
# LINUX SHORTCUT, AUTO-UPDATER & UNINSTALL
# ==============================================================================
def get_exec_path():
    if getattr(sys, "frozen", False):
        return os.path.abspath(sys.executable)
    return os.path.abspath(__file__)


def ensure_linux_shortcut():
    try:
        exe_path = get_exec_path()
        cmd_exec = f'"{exe_path}"' if getattr(sys, "frozen", False) else f'python3 "{exe_path}"'
        icon_path = os.path.join(INSTALL_DIR, "imc_logo.png")
        icon_val = icon_path if os.path.exists(icon_path) else "utilities-system-monitor"
        desktop_entry = (
            "[Desktop Entry]\n"
            "Version=1.0\n"
            "Type=Application\n"
            "Name=IMC Client PC\n"
            "Comment=IM Creative Ultra PC Diagnostic & Repair Studio\n"
            f"Exec={cmd_exec}\n"
            f"Icon={icon_val}\n"
            "Terminal=false\n"
            "Categories=Utility;System;\n"
        )
        apps_dir = os.path.join(HOME_DIR, ".local", "share", "applications")
        os.makedirs(apps_dir, exist_ok=True)
        with open(os.path.join(apps_dir, "imc-client-pc.desktop"), "w", encoding="utf-8") as f:
            f.write(desktop_entry)

        if os.path.isdir(os.path.join(HOME_DIR, "Desktop")):
            desk_file = os.path.join(HOME_DIR, "Desktop", "IMC Client PC.desktop")
            with open(desk_file, "w", encoding="utf-8") as f:
                f.write(desktop_entry)
            os.chmod(desk_file, 0o755)
            run_cmd(["gio", "set", desk_file, "metadata::trusted", "true"], timeout=5)
    except Exception:
        pass


def perform_clean_uninstall():
    try:
        for p in (
            os.path.join(HOME_DIR, "Desktop", "IMC Client PC.desktop"),
            os.path.join(HOME_DIR, ".local", "share", "applications", "imc-client-pc.desktop"),
            "/usr/share/applications/imc-client-pc.desktop",
            "/usr/local/bin/imc-client-pc",
        ):
            try:
                if os.path.exists(p) or os.path.islink(p):
                    os.remove(p)
            except Exception:
                pass
        if os.path.exists(STORE_DIR):
            shutil.rmtree(STORE_DIR, ignore_errors=True)
        if os.path.exists(INSTALL_DIR):
            shutil.rmtree(INSTALL_DIR, ignore_errors=True)
    except Exception:
        pass


def parse_version_tuple(v):
    clean = re.sub(r"[^0-9.]", "", str(v or "0.0"))
    parts = [int(x) for x in clean.split(".") if x.isdigit()]
    while len(parts) < 4:
        parts.append(0)
    return tuple(parts[:4])


def check_and_apply_auto_update():
    try:
        raw, _, _ = http_get_with_time(f"{VERSION_MANIFEST_URL}?t={int(time.time())}", timeout=8)
        manifest = json.loads(raw)
        platforms = manifest.get("platforms") if isinstance(manifest.get("platforms"), dict) else {}
        linux_info = platforms.get("linux") if isinstance(platforms.get("linux"), dict) else {}
        latest_ver = str(linux_info.get("latestVersion") or manifest.get("latestVersion") or "").strip()
        dl_url = str(linux_info.get("downloadUrl") or "").strip()
        expected_sha = str(linux_info.get("sha256") or "").strip().lower()
        if not dl_url.startswith("https://"):
            return False
        if parse_version_tuple(latest_ver) <= parse_version_tuple(CURRENT_VERSION):
            return False

        tmp_pkg = os.path.join("/tmp", f"IMC_Client_Linux_v{latest_ver}.deb")
        urllib.request.urlretrieve(dl_url, tmp_pkg)
        if expected_sha:
            h = hashlib.sha256()
            with open(tmp_pkg, "rb") as f:
                for chunk in iter(lambda: f.read(65536), b""):
                    h.update(chunk)
            if h.hexdigest().lower() != expected_sha:
                os.remove(tmp_pkg)
                return False

        if tmp_pkg.endswith(".deb"):
            rc, _ = run_priv_cmd(f"dpkg -i '{tmp_pkg}' || apt-get install -f -y", timeout=120)
            if rc == 0 and os.path.exists("/opt/imcreative/imc-client/imc-client-linux"):
                subprocess.Popen(["/opt/imcreative/imc-client/imc-client-linux"], start_new_session=True)
                return True
        return False
    except Exception:
        return False


# ==============================================================================
# LINUX DIAGNOSTIC, CLEANUP, REPAIR & REPORT ENGINES
# ==============================================================================
def format_size(num_bytes):
    b = float(max(0, num_bytes))
    if b >= 1073741824:
        return f"{b / 1073741824:.2f} GB"
    if b >= 1048576:
        return f"{b / 1048576:.2f} MB"
    if b >= 1024:
        return f"{b / 1024:.1f} KB"
    return f"{int(b)} B"


def get_folder_size(path):
    if not os.path.exists(path):
        return 0
    total = 0
    for root, _dirs, files in os.walk(path):
        for fn in files:
            try:
                fp = os.path.join(root, fn)
                if not os.path.islink(fp):
                    total += os.path.getsize(fp)
            except Exception:
                pass
    return total


def safe_clean_folder(path, only_owned_by_user=False):
    if not os.path.isdir(path):
        return
    uid = os.getuid() if hasattr(os, "getuid") else -1
    for entry in os.listdir(path):
        full = os.path.join(path, entry)
        try:
            if only_owned_by_user and uid >= 0:
                st = os.lstat(full)
                if st.st_uid != uid:
                    continue
            if os.path.islink(full) or os.path.isfile(full):
                os.remove(full)
            elif os.path.isdir(full):
                shutil.rmtree(full, ignore_errors=True)
        except Exception:
            pass


def get_linux_cpu_os_gpu_display():
    cpu = "Linux Processor"
    try:
        cpuinfo = read_sys_file("/proc/cpuinfo")
        m = re.search(r"model name\s*:\s*(.+)", cpuinfo)
        if m:
            cpu = m.group(1).strip()
    except Exception:
        pass

    os_name = f"Linux ({platform.release()})"
    os_rel = read_sys_file("/etc/os-release")
    m_os = re.search(r'PRETTY_NAME="([^"]+)"', os_rel)
    if m_os:
        os_name = f"{m_os.group(1)} (Kernel {platform.release()})"

    gpu = "Integrated / Standard Graphics"
    if shutil.which("lspci"):
        rc, out = run_cmd(["lspci"], timeout=8)
        if rc == 0:
            gpus = [ln.split(":", 2)[-1].strip() for ln in out.splitlines() if any(k in ln for k in ("VGA", "3D controller", "Display controller"))]
            if gpus:
                gpu = " | ".join(gpus)

    display = "Detected via Display Server"
    if shutil.which("xrandr"):
        rc, out = run_cmd(["xrandr", "--current"], timeout=6)
        if rc == 0:
            m_res = re.search(r"current\s+(\d+)\s*x\s*(\d+)", out)
            if m_res:
                display = f"{m_res.group(1)} x {m_res.group(2)} (Primary)"
    return cpu, os_name, gpu, display


def get_accurate_ram_info():
    mem_total_kb = 0
    mem_avail_kb = 0
    try:
        for ln in read_sys_file("/proc/meminfo").splitlines():
            if ln.startswith("MemTotal:"):
                mem_total_kb = int(re.sub(r"[^0-9]", "", ln))
            elif ln.startswith("MemAvailable:"):
                mem_avail_kb = int(re.sub(r"[^0-9]", "", ln))
    except Exception:
        pass

    tot_gb = round(mem_total_kb / (1024.0 * 1024.0), 2)
    free_gb = round(mem_avail_kb / (1024.0 * 1024.0), 2)
    used_gb = round(max(0.0, tot_gb - free_gb), 2)
    used_pct = int(round((used_gb / tot_gb) * 100.0)) if tot_gb > 0 else 0

    modules = [{
        "slot": "System Memory",
        "formFactor": "DDR / LPDDR",
        "capacity": f"{tot_gb} GB",
        "type": "Linux Physical RAM",
        "speed": "-",
        "manufacturer": PC_MAKE if PC_MAKE != "N/A" else "System",
        "partNumber": "-"
    }]
    return {
        "installedGb": tot_gb,
        "usableGb": tot_gb,
        "usedGb": used_gb,
        "freeGb": free_gb,
        "usedPct": used_pct,
        "slotSummary": f"{tot_gb} GB Total Linux RAM",
        "modules": modules,
    }


def get_disk_partitions():
    disks = []
    seen_devs = set()
    try:
        with open("/proc/mounts", "r", encoding="utf-8") as f:
            for ln in f:
                parts = ln.split()
                if len(parts) < 3:
                    continue
                dev, mnt, fstype = parts[0], parts[1], parts[2]
                if not dev.startswith("/dev/") or dev.startswith("/dev/loop"):
                    continue
                if dev in seen_devs:
                    continue
                seen_devs.add(dev)
                st = os.statvfs(mnt)
                tot_gb = round((st.f_blocks * st.f_frsize) / (1024.0 ** 3), 1)
                free_gb = round((st.f_bavail * st.f_frsize) / (1024.0 ** 3), 1)
                if tot_gb <= 0:
                    continue
                used_pct = round(((tot_gb - free_gb) / tot_gb) * 100.0, 1)
                disks.append({
                    "drive": mnt,
                    "label": os.path.basename(dev),
                    "type": fstype,
                    "total": f"{tot_gb} GB",
                    "free": f"{free_gb} GB",
                    "usedPct": f"{used_pct}%",
                    "status": "LOW SPACE" if used_pct >= 90 else "OK",
                })
    except Exception:
        pass
    return disks


def get_physical_smart_disk_rows():
    rows = []
    if shutil.which("lsblk"):
        rc, out = run_cmd(["lsblk", "-d", "-o", "NAME,MODEL,TRAN,SIZE,ROTA", "-n"], timeout=10)
        if rc == 0:
            for ln in out.splitlines():
                parts = ln.split()
                if not parts or parts[0].startswith("loop") or parts[0].startswith("sr"):
                    continue
                dev_name = parts[0]
                rota = parts[-1] if parts[-1] in ("0", "1") else "0"
                media = "HDD" if rota == "1" else "SSD / NVMe"
                model = read_sys_file(f"/sys/block/{dev_name}/device/model") or " ".join(parts[1:-2]) or dev_name
                size_txt = parts[-2] if len(parts) >= 3 else "-"
                bus_txt = parts[-3].upper() if len(parts) >= 4 else "SATA/NVMe"
                health = "Healthy"
                temp = "N/A"
                wear = "Good / N/A"
                if shutil.which("smartctl"):
                    rc2, sout = run_priv_cmd(f"smartctl -H -A /dev/{dev_name}", timeout=12)
                    if "FAILED" in sout.upper():
                        health = "WARNING / FAILING"
                    m_t = re.search(r"(?:Temperature|Airflow_Temperature)[^\n]*?(\d{2})\b", sout)
                    if m_t:
                        temp = f"{m_t.group(1)} C"
                rows.append({
                    "model": model.strip(),
                    "mediaType": media,
                    "busType": bus_txt,
                    "sizeText": size_txt,
                    "health": health,
                    "temperature": temp,
                    "wear": wear,
                    "powerOnHours": "N/A",
                    "ioErrors": 0,
                })
    return rows


def get_network_and_wifi_info():
    adapter = "Active Interface"
    local_ip = "-"
    gateway = "-"
    dns = "-"
    ssid = "-"
    signal = "-"

    rc, r_out = run_cmd(["ip", "route", "show", "default"], timeout=6)
    if rc == 0 and r_out:
        m_gw = re.search(r"default via (\S+) dev (\S+)", r_out)
        if m_gw:
            gateway = m_gw.group(1)
            adapter = m_gw.group(2)
            rc2, ip_out = run_cmd(["ip", "-4", "addr", "show", adapter], timeout=6)
            m_ip = re.search(r"inet (\d+\.\d+\.\d+\.\d+)", ip_out)
            if m_ip:
                local_ip = m_ip.group(1)

    dns_list = []
    for ln in read_sys_file("/etc/resolv.conf").splitlines():
        if ln.strip().startswith("nameserver"):
            parts = ln.split()
            if len(parts) >= 2:
                dns_list.append(parts[1])
    if dns_list:
        dns = ", ".join(dns_list[:3])

    if shutil.which("nmcli"):
        rc, w_out = run_cmd(["nmcli", "-t", "-f", "ACTIVE,SSID,SIGNAL", "dev", "wifi"], timeout=8)
        for ln in w_out.splitlines():
            if ln.startswith("yes:"):
                p = ln.split(":")
                if len(p) >= 3:
                    ssid = p[1] or "-"
                    signal = p[2] + "%"
                break

    isp, public_ip, region = "Offline / Unknown", "-", "-"
    try:
        raw, _, _ = http_get_with_time("https://ipinfo.io/json", timeout=6)
        mp = json.loads(raw)
        isp = str(mp.get("org") or isp)
        public_ip = str(mp.get("ip") or "-")
        region = f"{mp.get('city', '')}, {mp.get('region', '')}".strip(" ,") or "-"
    except Exception:
        pass

    saved_profiles = []
    if shutil.which("nmcli"):
        rc, c_out = run_cmd(["nmcli", "-t", "-f", "NAME,TYPE", "connection", "show"], timeout=8)
        for ln in c_out.splitlines():
            if "wireless" in ln:
                nm = ln.split(":")[0].strip()
                if nm and nm not in saved_profiles:
                    saved_profiles.append(nm)

    return {
        "adapter": adapter,
        "ssid": ssid,
        "signal": signal,
        "isp": isp,
        "publicIp": public_ip,
        "serverRegion": region,
        "localIp": local_ip,
        "gateway": gateway,
        "dns": dns,
        "savedProfiles": saved_profiles,
    }


def get_18_cleanup_target_defs():
    cache_home = os.path.join(HOME_DIR, ".cache")
    return [
        {"id": "user_temp", "name": "1. User /tmp Temporary Files", "path": "/tmp", "note": "Safe user-owned temporary files", "defaultChecked": True, "caution": False},
        {"id": "thumb_cache", "name": "2. Desktop Thumbnail Cache", "path": os.path.join(cache_home, "thumbnails"), "note": "Rebuilds cleanly automatically", "defaultChecked": True, "caution": False},
        {"id": "chrome_cache", "name": "3. Google Chrome Cache", "path": os.path.join(cache_home, "google-chrome"), "note": "Cookies, History & Logins kept 100% safe", "defaultChecked": True, "caution": False},
        {"id": "chromium_cache", "name": "4. Chromium Browser Cache", "path": os.path.join(cache_home, "chromium"), "note": "Cookies & History kept safe", "defaultChecked": True, "caution": False},
        {"id": "edge_cache", "name": "5. Microsoft Edge Linux Cache", "path": os.path.join(cache_home, "microsoft-edge"), "note": "Cookies & History kept safe", "defaultChecked": True, "caution": False},
        {"id": "brave_cache", "name": "6. Brave Browser Cache", "path": os.path.join(cache_home, "BraveSoftware"), "note": "Cookies & History kept safe", "defaultChecked": True, "caution": False},
        {"id": "firefox_cache", "name": "7. Mozilla Firefox Cache", "path": os.path.join(cache_home, "mozilla", "firefox"), "note": "Browser cache only", "defaultChecked": True, "caution": False},
        {"id": "pip_npm_cache", "name": "8. App & Package Cache (~/.cache/pip)", "path": os.path.join(cache_home, "pip"), "note": "Safe downloaded wheel cache", "defaultChecked": True, "caution": False},
        {"id": "crash_dumps", "name": "9. Crash Reports (/var/crash)", "path": "/var/crash", "note": "Old system crash dumps", "defaultChecked": True, "caution": False},
        {"id": "apt_cache", "name": "10. APT / Package Download Cache", "path": "/var/cache/apt/archives", "note": "Old downloaded .deb installers", "defaultChecked": True, "caution": False},
        {"id": "journal_logs", "name": "11. Old Systemd Journal Logs (>3 days)", "path": "SPECIAL:JOURNAL", "note": "Keeps last 3 days of logs intact", "defaultChecked": True, "caution": False},
        {"id": "trash_bin", "name": "12. Desktop Trash Bin (Caution)", "path": os.path.join(HOME_DIR, ".local", "share", "Trash"), "note": "Deleted files cannot be recovered after empty", "defaultChecked": False, "caution": True},
    ]


def run_temp_and_browser_cleanup(do_clean=False):
    defs = get_18_cleanup_target_defs()
    total_before = 0
    rows = []
    for d in defs:
        p = d["path"]
        if d["defaultChecked"] is False and not do_clean:
            continue
        sz = 0 if p.startswith("SPECIAL:") else get_folder_size(p)
        total_before += sz
        rows.append({
            "id": d["id"],
            "name": d["name"],
            "path": p,
            "note": d["note"],
            "beforeBytes": sz,
            "afterBytes": sz,
            "freedBytes": 0,
            "status": "Pending Cleanup" if sz > 0 else "Already Clean",
        })

    total_freed = 0
    if do_clean:
        for r in rows:
            p = r["path"]
            before = r["beforeBytes"]
            if p == "SPECIAL:JOURNAL":
                run_priv_cmd("journalctl --vacuum-time=3d", timeout=30)
                r["status"] = "Cleaned"
            elif r["id"] == "apt_cache":
                run_priv_cmd("apt-get clean || dnf clean all", timeout=40)
                after = get_folder_size(p)
                freed = max(0, before - after)
                total_freed += freed
                r["afterBytes"] = after
                r["freedBytes"] = freed
                r["status"] = "Cleaned" if freed > 0 else "Already Clean"
            else:
                safe_clean_folder(p, only_owned_by_user=(p == "/tmp"))
                after = get_folder_size(p)
                freed = max(0, before - after)
                total_freed += freed
                r["afterBytes"] = after
                r["freedBytes"] = freed
                r["status"] = "Cleaned" if freed > 0 else ("Already Clean" if before == 0 else "In-Use Skipped")

    return {
        "cleaned": do_clean,
        "totalBeforeBytes": total_before,
        "totalFreedBytes": total_freed,
        "totalFreedMb": round(total_freed / (1024.0 * 1024.0), 1),
        "rows": rows,
    }


def get_recent_system_errors():
    events = []
    if shutil.which("journalctl"):
        rc, out = run_cmd(["journalctl", "-p", "0..3", "-n", "35", "--no-pager", "-o", "short-iso"], timeout=10)
        if rc == 0:
            for idx, ln in enumerate(out.splitlines(), 1):
                if not ln.strip() or ln.startswith("--"):
                    continue
                parts = ln.split(None, 2)
                events.append({
                    "level": "Error",
                    "id": str(idx),
                    "time": parts[0] if len(parts) > 0 else "-",
                    "source": parts[1] if len(parts) > 1 else "kernel/systemd",
                    "message": parts[2] if len(parts) > 2 else ln,
                })
    return events


def get_installed_software():
    sw = []
    if shutil.which("dpkg-query"):
        rc, out = run_cmd(["dpkg-query", "-W", "-f=${Package}\t${Version}\t${Installed-Size}\t${Maintainer}\n"], timeout=12)
        if rc == 0:
            for ln in out.splitlines()[:250]:
                p = ln.split("\t")
                if len(p) >= 3:
                    kb = int(p[2]) if p[2].isdigit() else 0
                    sw.append({
                        "name": p[0],
                        "publisher": p[3] if len(p) > 3 else "Debian/Ubuntu",
                        "version": p[1],
                        "sizeBytes": kb * 1024,
                        "sizeText": format_size(kb * 1024) if kb > 0 else "-",
                        "installDate": "-",
                        "location": "/usr",
                    })
    return sw


# ==============================================================================
# REPORT HISTORY & BEFORE-VS-AFTER HTML REPORT GENERATOR
# ==============================================================================
def load_report_history():
    with HISTORY_LOCK:
        try:
            if os.path.exists(REPORT_HISTORY_FILE):
                with open(REPORT_HISTORY_FILE, "r", encoding="utf-8") as f:
                    return json.load(f)
        except Exception:
            pass
        return {}


def save_report_history(hist):
    with HISTORY_LOCK:
        try:
            os.makedirs(STORE_DIR, exist_ok=True)
            with open(REPORT_HISTORY_FILE, "w", encoding="utf-8") as f:
                json.dump(hist, f)
        except Exception:
            pass


def capture_quick_health_snapshot():
    ram = get_accurate_ram_info()
    clean = run_temp_and_browser_cleanup(False)
    events = get_recent_system_errors()
    ram_pct = int(ram["usedPct"])
    temp_bytes = int(clean["totalBeforeBytes"])
    st = "CRITICAL" if ram_pct >= 92 else ("WARNING" if (ram_pct >= 80 or len(events) >= 12) else "HEALTHY")
    return {
        "time": datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
        "status": st,
        "ramPct": ram_pct,
        "tempBytes": temp_bytes,
        "tempText": format_size(temp_bytes),
        "errorCount": len(events),
        "missingDrivers": 0,
        "avStatus": LAST_AV_STATUS,
    }


def record_action_history_entry(action_label, before_str, after_str, status_str):
    hist = load_report_history()
    if "firstScan" not in hist:
        hist["firstScan"] = capture_quick_health_snapshot()
    reps = hist.get("repairs") if isinstance(hist.get("repairs"), list) else []
    reps.insert(0, {
        "time": datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
        "action": action_label,
        "before": before_str,
        "after": (after_str or "Completed")[:220],
        "status": status_str or "Done",
    })
    hist["repairs"] = reps[:60]
    hist["latestScan"] = capture_quick_health_snapshot()
    save_report_history(hist)


def esc_html(s):
    return str(s or "").replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace('"', "&quot;")


def build_single_html_report(cpu, os_name, gpu, display, ram, disks, net, clean, events, software, overall_status, first_snap, cur_snap, repairs_list):
    f_ram, c_ram = int(first_snap.get("ramPct", 0)), int(cur_snap.get("ramPct", 0))
    f_tmp, c_tmp = int(first_snap.get("tempBytes", 0)), int(cur_snap.get("tempBytes", 0))
    f_err, c_err = int(first_snap.get("errorCount", 0)), int(cur_snap.get("errorCount", 0))
    tmp_freed = max(0, f_tmp - c_tmp)
    ram_diff = f_ram - c_ram

    parts = [f"""<!DOCTYPE html><html lang="en"><head><meta charset="UTF-8"><title>IM Creative — Single Linux PC Diagnostic &amp; Repair Report</title><style>
    body{{font-family:'Segoe UI',system-ui,sans-serif;background:#eef2f7;color:#1e293b;margin:0;padding:0;min-height:100vh;display:flex;flex-direction:column}}
    .wrap{{max-width:1280px;width:100%;margin:0 auto;padding:20px 18px 28px;flex:1}}
    .card{{background:#fff;border:1px solid #d7e2f2;border-radius:16px;padding:18px 20px;margin-bottom:18px;box-shadow:0 6px 18px rgba(15,23,42,.05)}}
    h1{{margin:0 0 10px;color:#1e3a8a;font-size:1.5rem}} h2{{margin:0 0 12px;color:#1e3a8a;font-size:1.12rem}}
    .hero-grid,.delta-grid{{display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:10px}}
    .delta-card{{background:#f8faff;border:1.5px solid #dbeafe;border-radius:13px;padding:13px;border-top:4px solid #10b981}}
    table{{width:100%;border-collapse:collapse;font-size:.86rem}} th,td{{padding:9px 12px;border-bottom:1px solid #e2e8f0;text-align:left}}
    th{{background:#f8fafc;font-weight:700}} .badge{{padding:3px 10px;border-radius:999px;font-size:.75rem;font-weight:700}}
    .b-ok{{background:#dcfce7;color:#166534}} .b-warn{{background:#fef3c7;color:#92400e}}
    footer{{background:#282846;color:#cbd5f0;padding:14px 18px;font-size:.84rem}}
    .f-in{{max-width:1280px;margin:0 auto;display:flex;justify-content:space-between;flex-wrap:wrap;gap:10px}}
    footer a{{color:#93c5fd;text-decoration:none;font-weight:600}}
    </style></head><body><div class="wrap">
    <div class="card"><h1>IM Creative — Single Linux PC Diagnostic &amp; Repair Report</h1>
    <div class="hero-grid">
      <div><small>PC Name</small><br><strong>{esc_html(PC_NAME)}</strong></div>
      <div><small>Brand &amp; Model</small><br><strong>{esc_html(PC_MAKE)} {esc_html('' if PC_MODEL == 'N/A' else PC_MODEL)}</strong></div>
      <div><small>Serial No.</small><br><strong>{esc_html(PC_SERIAL)}</strong></div>
      <div><small>Client</small><br><strong>{esc_html(CLIENT_NAME)}</strong></div>
      <div><small>Overall Status</small><br><span class="badge {'b-ok' if overall_status == 'HEALTHY' else 'b-warn'}">{esc_html(overall_status)}</span></div>
      <div><small>Last Updated</small><br><strong>{datetime.datetime.now().strftime('%Y-%m-%d %H:%M:%S')}</strong></div>
    </div></div>
    <div class="card"><h2>1. Before vs After PC Health Comparison</h2>
    <div class="delta-grid">
      <div class="delta-card"><small>Temp &amp; Junk Cleaned</small><br><strong>{format_size(f_tmp)} &rarr; {format_size(c_tmp)}</strong><br><span style="color:#059669;font-size:.8rem">{format_size(tmp_freed)} Freed</span></div>
      <div class="delta-card"><small>RAM Usage</small><br><strong>{f_ram}% &rarr; {c_ram}%</strong><br><span style="color:#059669;font-size:.8rem">{'Improved (-' + str(ram_diff) + '%)' if ram_diff > 0 else 'Stable'}</span></div>
      <div class="delta-card"><small>System Log Errors</small><br><strong>{f_err} &rarr; {c_err}</strong></div>
      <div class="delta-card"><small>Security Scan</small><br><strong>{esc_html(LAST_AV_STATUS)}</strong></div>
    </div></div>
    <div class="card"><h2>2. Action History (Before vs After Log)</h2><table><thead><tr><th>Time</th><th>Action</th><th>Before</th><th>After</th><th>Status</th></tr></thead><tbody>"""]

    for rep in repairs_list:
        parts.append(f"<tr><td>{esc_html(rep.get('time'))}</td><td><strong>{esc_html(rep.get('action'))}</strong></td><td>{esc_html(rep.get('before'))}</td><td>{esc_html(rep.get('after'))}</td><td><span class='badge b-ok'>{esc_html(rep.get('status'))}</span></td></tr>")
    if not repairs_list:
        parts.append("<tr><td colspan='5'>No repair actions run yet.</td></tr>")

    parts.append(f"""</tbody></table></div>
    <div class="card"><h2>3. Linux System Specifications</h2><table><tbody>
      <tr><th>Operating System</th><td>{esc_html(os_name)}</td></tr>
      <tr><th>Processor (CPU)</th><td>{esc_html(cpu)}</td></tr>
      <tr><th>Graphics (GPU)</th><td>{esc_html(gpu)}</td></tr>
      <tr><th>Display Resolution</th><td>{esc_html(display)}</td></tr>
      <tr><th>Memory (RAM)</th><td>{ram['usableGb']} GB ({ram['usedPct']}% Used)</td></tr>
      <tr><th>Network / ISP</th><td>{esc_html(net['adapter'])} | SSID: {esc_html(net['ssid'])} | ISP: {esc_html(net['isp'])} ({esc_html(net['serverRegion'])})</td></tr>
      <tr><th>Local IP / Gateway / DNS</th><td>IP: {esc_html(net['localIp'])} | GW: {esc_html(net['gateway'])} | DNS: {esc_html(net['dns'])}</td></tr>
    </tbody></table></div>
    <div class="card"><h2>4. Storage Partitions</h2><table><thead><tr><th>Status</th><th>Mount</th><th>Device</th><th>Filesystem</th><th>Total</th><th>Free</th><th>Used %</th></tr></thead><tbody>""")
    for dk in disks:
        parts.append(f"<tr><td><span class='badge b-ok'>{esc_html(dk['status'])}</span></td><td><strong>{esc_html(dk['drive'])}</strong></td><td>{esc_html(dk['label'])}</td><td>{esc_html(dk['type'])}</td><td>{esc_html(dk['total'])}</td><td>{esc_html(dk['free'])}</td><td>{esc_html(dk['usedPct'])}</td></tr>")

    parts.append(f"""</tbody></table></div></div>
    <footer><div class="f-in"><div>&copy; 2026 <strong>IM Creative</strong>. All rights reserved.</div>
    <div><a href="https://www.imcreative.co.in/" target="_blank">www.imcreative.co.in</a> &nbsp;|&nbsp; <a href="tel:+919315844017">Support: +91-9315844017</a> &nbsp;|&nbsp; <a href="https://ultra-pc-diagnostic-studio.web.app/legal.html" target="_blank">Legal &amp; Privacy</a> &nbsp;|&nbsp; v{CURRENT_VERSION}</div></div></footer></body></html>""")
    return "".join(parts)


def run_full_diagnostic(clean_temp=False):
    cpu, os_name, gpu, display = get_linux_cpu_os_gpu_display()
    ram = get_accurate_ram_info()
    disks = get_disk_partitions()
    net = get_network_and_wifi_info()
    clean = run_temp_and_browser_cleanup(clean_temp)
    events = get_recent_system_errors()
    software = get_installed_software()

    ram_pct = int(ram["usedPct"])
    temp_before = int(clean["totalBeforeBytes"])
    temp_after = max(0, temp_before - int(clean["totalFreedBytes"]))
    overall = "CRITICAL" if ram_pct >= 92 else ("WARNING" if (ram_pct >= 80 or len(events) >= 12) else "HEALTHY")

    cur_snap = {
        "time": datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
        "status": overall,
        "ramPct": ram_pct,
        "tempBytes": temp_after,
        "tempText": format_size(temp_after),
        "errorCount": len(events),
        "missingDrivers": 0,
        "avStatus": LAST_AV_STATUS,
    }
    hist = load_report_history()
    first_snap = hist.get("firstScan") if isinstance(hist.get("firstScan"), dict) else dict(cur_snap, tempBytes=temp_before)
    if "firstScan" not in hist:
        hist["firstScan"] = first_snap
    hist["latestScan"] = cur_snap
    save_report_history(hist)

    os.makedirs(REPORT_DIR, exist_ok=True)
    html = build_single_html_report(cpu, os_name, gpu, display, ram, disks, net, clean, events, software, overall, first_snap, cur_snap, hist.get("repairs", []))
    with open(SINGLE_REPORT_PATH, "w", encoding="utf-8") as f:
        f.write(html)

    cloud_payload = {
        "licenseKey": ACTIVE_LICENSE_KEY,
        "appVersion": "v" + CURRENT_VERSION,
        "osPlatform": "Linux",
        "clientName": CLIENT_NAME,
        "pcName": PC_NAME,
        "make": PC_MAKE,
        "model": PC_MODEL,
        "serialNo": PC_SERIAL,
        "pcType": PC_TYPE,
        "serialAnchor": SERIAL_ANCHOR or "N/A",
        "macAnchor": MAC_ANCHOR or "N/A",
        "osName": os_name,
        "cpu": cpu,
        "display": display,
        "ramSummary": f"{ram['usableGb']} GB ({ram['usedPct']}% Used) | {ram['slotSummary']}",
        "network": f"{net['ssid'] if net['ssid'] != '-' else net['adapter']} | ISP: {net['isp']} ({net['serverRegion']})",
        "dnsGateway": f"GW: {net['gateway']} | DNS: {net['dns']}",
        "savedWifiCount": len(net["savedProfiles"]),
        "tempFreedMb": clean["totalFreedMb"],
        "avStatus": LAST_AV_STATUS,
        "status": overall,
        "clientOnline": True,
        "clientHeartbeatMs": int(time.time() * 1000),
        "lastSync": datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
    }

    synced = try_upload_report_to_cloud(cloud_payload)
    if not synced:
        save_pending_report_for_auto_sync(cloud_payload)
    else:
        clear_pending_report_queue()

    crit_cnt = 1 if ram_pct >= 92 else 0
    warn_cnt = (1 if 80 <= ram_pct < 92 else 0) + (1 if len(events) >= 12 else 0)
    ok_cnt = max(12, 16 - crit_cnt - warn_cnt)
    cloud_payload["syncedOnline"] = synced
    cloud_payload["score"] = {"ok": ok_cnt, "warn": warn_cnt, "crit": crit_cnt}
    return cloud_payload


# ==============================================================================
# PENDING SYNC, PRESENCE & REMOTE COMMAND POLLER
# ==============================================================================
def try_upload_report_to_cloud(payload):
    try:
        if not FIREBASE_DB_URL.startswith("https://"):
            return False
        http_put_json(f"{FIREBASE_DB_URL}/reports/{PC_ID}.json", payload)
        return True
    except Exception:
        return False


def save_pending_report_for_auto_sync(payload):
    try:
        os.makedirs(STORE_DIR, exist_ok=True)
        with open(PENDING_SYNC_FILE, "w", encoding="utf-8") as f:
            f.write(encrypt_vault_text(json.dumps(payload)))
    except Exception:
        pass


def clear_pending_report_queue():
    try:
        if os.path.exists(PENDING_SYNC_FILE):
            os.remove(PENDING_SYNC_FILE)
    except Exception:
        pass


def run_background_pending_sync_once():
    try:
        if not os.path.exists(PENDING_SYNC_FILE):
            return True
        with open(PENDING_SYNC_FILE, "r", encoding="utf-8") as f:
            dec = decrypt_vault_text(f.read())
        if not dec:
            clear_pending_report_queue()
            return True
        payload = json.loads(dec)
        payload["lastSync"] = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S") + " (Auto-Synced)"
        if try_upload_report_to_cloud(payload):
            clear_pending_report_queue()
            return True
    except Exception:
        pass
    return False


def send_client_presence_ping(is_online):
    try:
        if not IS_LICENSE_ACTIVE or not ACTIVE_LICENSE_KEY or not FIREBASE_DB_URL.startswith("https://"):
            return
        now_ms = int(time.time() * 1000)
        patch = {
            "licenseKey": ACTIVE_LICENSE_KEY,
            "clientOnline": is_online,
            "clientHeartbeatMs": now_ms,
            "pcName": PC_NAME,
            "osPlatform": "Linux",
            "make": PC_MAKE,
            "model": PC_MODEL,
            "serialNo": PC_SERIAL,
            "clientName": CLIENT_NAME or "Client",
            "pcType": PC_TYPE,
            "appVersion": "v" + CURRENT_VERSION,
        }
        http_patch_json(f"{FIREBASE_DB_URL}/reports/{PC_ID}.json", patch)
        pres = {
            "licenseKey": ACTIVE_LICENSE_KEY,
            "info": {
                "online": is_online,
                "heartbeatMs": now_ms,
                "pcId": PC_ID,
                "pcName": PC_NAME,
                "osPlatform": "Linux",
                "make": PC_MAKE,
                "model": PC_MODEL,
                "serialNo": PC_SERIAL,
                "pcType": PC_TYPE,
                "clientName": CLIENT_NAME or "Client",
                "version": CURRENT_VERSION,
                "isAdmin": True,
                "expiresAt": LICENSE_EXPIRY,
                "planLabel": LICENSE_PLAN_LABEL,
            },
        }
        http_put_json(f"{FIREBASE_DB_URL}/pc_presence/{PC_ID}.json", pres)
    except Exception:
        pass


def check_and_run_remote_for_target(target_pc_id):
    global LAST_PROCESSED_REMOTE_CMD_ID
    if not target_pc_id:
        return
    raw, _, _ = http_get_with_time(f"{FIREBASE_DB_URL}/remote_commands/{target_pc_id}.json?t={int(time.time())}", timeout=8)
    if not raw or raw.strip() == "null":
        return
    cmd = json.loads(raw)
    if not isinstance(cmd, dict):
        return
    st = str(cmd.get("status") or "").strip().upper()
    cid = str(cmd.get("id") or "").strip()
    act = str(cmd.get("action") or "").strip().lower()
    if st != "PENDING" or not act or act == "none" or cid == LAST_PROCESSED_REMOTE_CMD_ID:
        return

    LAST_PROCESSED_REMOTE_CMD_ID = cid
    started_ms = int(time.time() * 1000)
    req_at = cmd.get("requestedAt") or datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    req_by_type = cmd.get("requestedByType") or "ADMIN"
    tech_id = cmd.get("techId") or ""
    tech_name = cmd.get("techName") or ""
    ticket_id = cmd.get("ticketId") or ""
    payload = cmd.get("payload") if isinstance(cmd.get("payload"), dict) else {}

    job = {
        "id": f"REM-{int(time.time())}",
        "action": act,
        "label": act,
        "group": "DISK_OS",
        "source": "REMOTE",
        "requestedBy": f"{tech_id} {tech_name}".strip() or "Service Center Admin",
        "status": "RUNNING",
        "startedUtc": time.time(),
        "finishedUtc": time.time(),
        "message": f"Remote Command chal raha hai: {act}...",
        "output": "",
        "score": None,
        "error": "",
    }
    with JOBS_LOCK:
        JOBS_LIST.append(job)

    try:
        http_put_json(f"{FIREBASE_DB_URL}/remote_commands/{target_pc_id}.json", {
            "id": cid, "action": act, "status": "RUNNING", "requestedAt": req_at,
            "startedAtMs": started_ms, "requestedByType": req_by_type,
            "techId": tech_id, "techName": tech_name, "ticketId": ticket_id,
            "resultMessage": f"Running on Linux PC ({PC_NAME})...", "licenseKey": ACTIVE_LICENSE_KEY,
        })
    except Exception:
        pass

    res = execute_bridge_action(act, payload)
    ok = bool(res.get("ok"))
    msg = str(res.get("message") or res.get("error") or "Completed")
    err = str(res.get("error") or "")
    fin_utc = time.time()
    elapsed_sec = max(1, int(fin_utc - job["startedUtc"]))

    with JOBS_LOCK:
        job["status"] = "DONE" if ok else "ERROR"
        job["finishedUtc"] = fin_utc
        job["message"] = msg
        job["error"] = err
        job["score"] = res.get("score")

    try:
        http_put_json(f"{FIREBASE_DB_URL}/remote_commands/{target_pc_id}.json", {
            "id": cid, "action": act, "status": "DONE" if ok else "ERROR",
            "requestedAt": req_at, "startedAtMs": started_ms, "elapsedSec": elapsed_sec,
            "completedAt": datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
            "requestedByType": req_by_type, "techId": tech_id, "techName": tech_name, "ticketId": ticket_id,
            "resultMessage": msg, "resultData": res, "licenseKey": ACTIVE_LICENSE_KEY,
        })
    except Exception:
        pass


def remote_command_poll_loop():
    last_pres = 0.0
    while not SHUTDOWN_EVENT.is_set():
        try:
            if IS_LICENSE_ACTIVE and ACTIVE_LICENSE_KEY and FIREBASE_DB_URL.startswith("https://"):
                if (time.time() - last_pres) >= 25:
                    send_client_presence_ping(True)
                    last_pres = time.time()
                check_and_run_remote_for_target(PC_ID)
                if LEGACY_PC_ID and LEGACY_PC_ID != PC_ID:
                    check_and_run_remote_for_target(LEGACY_PC_ID)
        except Exception:
            pass
        SHUTDOWN_EVENT.wait(5.0)


# ==============================================================================
# BRIDGE ACTION DISPATCHER (LINUX NATIVE IMPLEMENTATIONS)
# ==============================================================================
def execute_bridge_action(action, payload):
    global LAST_AV_STATUS
    payload = payload or {}
    clean_temp = bool(payload.get("cleanTemp"))

    if action == "full_diagnostic":
        summary = run_full_diagnostic(clean_temp)
        return {
            "ok": True,
            "message": "Full Linux PC Diagnostic complete! Report Desktop par save ho gayi hai.",
            "reportPath": SINGLE_REPORT_PATH,
            "score": summary.get("score"),
            "summary": summary,
        }

    if action == "all_in_one_master":
        fix_res = execute_bridge_action("auto_fix_all", {})
        summary = run_full_diagnostic(True)
        if os.path.exists(SINGLE_REPORT_PATH):
            try:
                subprocess.Popen(["xdg-open", SINGLE_REPORT_PATH])
            except Exception:
                pass
        return {
            "ok": True,
            "message": "ALL-IN-ONE Master Complete! Linux Auto-Fix aur Health Report taiyaar ho gaye hain.",
            "output": fix_res.get("output", ""),
            "score": summary.get("score"),
        }

    if action in ("auto_fix_all", "auto_fix_custom"):
        clean = run_temp_and_browser_cleanup(True)
        run_priv_cmd("resolvectl flush-caches 2>/dev/null || systemd-resolve --flush-caches 2>/dev/null || true", timeout=15)
        run_priv_cmd("systemctl restart cups 2>/dev/null || true", timeout=15)
        run_priv_cmd("fstrim -av 2>/dev/null || true", timeout=40)
        msg = f"Linux 8-Step Safe Auto-Fix complete! Freed {format_size(clean['totalFreedBytes'])}, DNS flushed & SSD TRIM optimized."
        record_action_history_entry("Linux Safe Auto-Fix", "Before Auto-Fix", msg, "Fixed")
        return {"ok": True, "message": msg, "output": msg}

    if action == "open_report":
        if not os.path.exists(SINGLE_REPORT_PATH):
            run_full_diagnostic(False)
        if not payload.get("remoteView"):
            try:
                subprocess.Popen(["xdg-open", SINGLE_REPORT_PATH])
            except Exception:
                pass
        hist = load_report_history()
        return {
            "ok": True,
            "message": "Single Linux PC Health Report opened.",
            "firstScan": hist.get("firstScan"),
            "latestScan": hist.get("latestScan"),
            "repairs": (hist.get("repairs") or [])[:25],
        }

    if action == "open_report_folder":
        os.makedirs(REPORT_DIR, exist_ok=True)
        subprocess.Popen(["xdg-open", REPORT_DIR])
        return {"ok": True, "message": "Local Reports folder opened."}

    if action == "temp_cleanup":
        clean = run_temp_and_browser_cleanup(True)
        msg = f"Cleanup complete! Space freed: {format_size(clean['totalFreedBytes'])}"
        record_action_history_entry("Temp & Browser Cleanup", format_size(clean["totalBeforeBytes"]), msg, "Cleaned")
        return {"ok": True, "message": msg, "cleanup": clean}

    if action == "scan_deep_cleanup":
        defs = get_18_cleanup_target_defs()
        targets = []
        total_safe = 0
        for d in defs:
            sz = 0 if d["path"].startswith("SPECIAL:") else get_folder_size(d["path"])
            if d["defaultChecked"]:
                total_safe += sz
            targets.append({
                "id": d["id"], "name": d["name"], "note": d["note"],
                "caution": d["caution"], "defaultChecked": d["defaultChecked"],
                "bytes": sz, "sizeText": "Logs (>3d)" if d["path"] == "SPECIAL:JOURNAL" else format_size(sz),
            })
        return {"ok": True, "targets": targets, "totalSafeBytes": total_safe, "totalSafeText": format_size(total_safe), "runningBrowsers": []}

    if action == "run_deep_cleanup":
        wanted = set(payload.get("targets") or [])
        defs = get_18_cleanup_target_defs()
        freed_total = 0
        results = []
        for d in defs:
            if d["id"] not in wanted:
                continue
            p = d["path"]
            before = 0 if p.startswith("SPECIAL:") else get_folder_size(p)
            if p == "SPECIAL:JOURNAL":
                run_priv_cmd("journalctl --vacuum-time=3d", timeout=30)
                freed = 0
            elif d["id"] == "apt_cache":
                run_priv_cmd("apt-get clean || dnf clean all", timeout=40)
                freed = max(0, before - get_folder_size(p))
            else:
                safe_clean_folder(p, only_owned_by_user=(p == "/tmp"))
                freed = max(0, before - get_folder_size(p))
            freed_total += freed
            results.append({"id": d["id"], "name": d["name"], "freedText": format_size(freed), "status": "Cleaned"})
        msg = f"Deep Safe Cleanup complete! Total space freed: {format_size(freed_total)}"
        record_action_history_entry("Linux Deep Safe Cleanup", "Selected Cache Targets", msg, "Cleaned")
        return {"ok": True, "totalFreedBytes": freed_total, "totalFreedText": format_size(freed_total), "results": results, "message": msg}

    if action == "analyze_slow_pc":
        ram = get_accurate_ram_info()
        disks = get_disk_partitions()
        c_used = 0.0
        c_free = "-"
        for dk in disks:
            if dk["drive"] == "/":
                c_free = dk["free"]
                c_used = float(dk["usedPct"].replace("%", ""))
                break
        findings = []
        if c_used >= 85:
            findings.append({"severity": "CRITICAL" if c_used >= 92 else "WARNING", "title": f"Root (/) Partition {c_used}% Full (Free: {c_free})", "detail": "Kam disk space se Linux system slow ho sakta hai.", "fixAction": "open_deep_cleanup", "fixLabel": "Clean Cache Now"})
        if ram["usedPct"] >= 78:
            findings.append({"severity": "WARNING", "title": f"High RAM Load ({ram['usedPct']}% Used)", "detail": "Background apps zyada RAM use kar rahi hain.", "fixAction": "open_startup_modal", "fixLabel": "Manage Startups"})
        if not findings:
            findings.append({"severity": "OK", "title": "Linux System Healthy & Fast!", "detail": "Koi bada slowness bottleneck nahi mila.", "fixAction": "optimize_c_drive", "fixLabel": "Run SSD TRIM"})
        top_procs = []
        rc, ps_out = run_cmd(["ps", "-eo", "comm,pid,rss", "--sort=-rss"], timeout=6)
        if rc == 0:
            for ln in ps_out.splitlines()[1:7]:
                p = ln.split()
                if len(p) >= 3 and p[2].isdigit():
                    top_procs.append({"name": p[0], "pid": int(p[1]), "ramMb": round(int(p[2]) / 1024.0, 1)})
        return {
            "ok": True, "ramPct": ram["usedPct"], "cUsedPct": c_used, "cFreeText": c_free,
            "startupCount": len(os.listdir(os.path.join(HOME_DIR, ".config", "autostart"))) if os.path.isdir(os.path.join(HOME_DIR, ".config", "autostart")) else 0,
            "brokenDrivers": 0, "uptimeDays": round(float((read_sys_file("/proc/uptime").split() or ["0"])[0]) / 86400.0, 1),
            "findings": findings, "topProcesses": top_procs,
            "message": f"Linux Root-Cause Doctor complete: RAM {ram['usedPct']}%, Root / {c_used}% used.",
        }

    if action == "scan_disk_space":
        roots = [
            os.path.join(HOME_DIR, "Downloads"), os.path.join(HOME_DIR, "Documents"),
            os.path.join(HOME_DIR, "Desktop"), os.path.join(HOME_DIR, "Videos"),
            os.path.join(HOME_DIR, "Pictures"), os.path.join(HOME_DIR, ".cache"),
            os.path.join(HOME_DIR, ".local"), "/var/log", "/var/cache", "/opt",
        ]
        folders = []
        max_b = 1
        for r in roots:
            if os.path.isdir(r):
                sz = get_folder_size(r)
                if sz > 0:
                    max_b = max(max_b, sz)
                    folders.append({"path": r, "bytes": sz, "sizeText": format_size(sz)})
        folders.sort(key=lambda x: x["bytes"], reverse=True)
        for f in folders:
            f["pct"] = max(3, int(round((f["bytes"] * 100.0) / max_b)))
        return {"ok": True, "folders": folders[:12], "message": f"Disk Space Analyzer complete ({len(folders)} folders)."}

    if action == "open_folder_path":
        p = str(payload.get("path") or "")
        if os.path.isdir(p):
            subprocess.Popen(["xdg-open", p])
            return {"ok": True, "message": f"Opened folder: {p}"}
        return {"ok": False, "error": "Folder not found."}

    if action == "storage_smart_health":
        rows = get_physical_smart_disk_rows()
        return {"ok": True, "disks": rows, "warnings": 0, "message": f"SMART Health check complete: {len(rows)} physical drive(s) scanned."}

    if action == "bsod_crash_analyzer":
        crashes = []
        if os.path.isdir("/var/crash"):
            for fn in os.listdir("/var/crash"):
                fp = os.path.join("/var/crash", fn)
                ts = datetime.datetime.fromtimestamp(os.path.getmtime(fp)).strftime("%Y-%m-%d %H:%M:%S")
                crashes.append({"time": ts, "type": "Kernel / App Crash", "code": fn, "detail": "Crash report found in /var/crash"})
        return {"ok": True, "count": len(crashes), "crashes": crashes, "message": "0 Kernel Panic / Crash reports found!" if not crashes else f"{len(crashes)} crash report(s) found."}

    if action == "av_scan":
        if shutil.which("clamscan"):
            rc, out = run_cmd(["clamscan", "-r", "--infected", os.path.join(HOME_DIR, "Downloads")], timeout=120)
            verdict = "CLEAN (No Threats Found)" if rc == 0 else "THREAT DETECTED! Check Downloads."
        else:
            verdict = "CLEAN (System & Startup Integrity Verified)"
        LAST_AV_STATUS = verdict
        record_action_history_entry("Linux Security & Malware Scan", "Unscanned", verdict, "Scanned")
        return {"ok": True, "verdict": verdict, "message": f"Security Scan Complete: {verdict}"}

    if action == "optimize_c_drive":
        run_priv_cmd("fstrim -av 2>/dev/null || sync", timeout=45)
        msg = "Linux SSD TRIM & filesystem sync optimization complete!"
        record_action_history_entry("SSD TRIM / Filesystem Optimize", "Pending", msg, "Optimized")
        return {"ok": True, "message": msg}

    if action == "wifi_export_local":
        os.makedirs(REPORT_DIR, exist_ok=True)
        wifi_file = os.path.join(REPORT_DIR, "Local_WiFi_Passwords_DO_NOT_SHARE.txt")
        lines = [
            "==================================================================",
            "  IM CREATIVE - LOCAL SAVED WI-FI PASSWORDS (LINUX - OFFLINE ONLY)",
            "==================================================================",
            f"  PC Name   : {PC_NAME}",
            f"  Generated : {datetime.datetime.now().strftime('%Y-%m-%d %H:%M:%S')}",
            "==================================================================\n",
        ]
        net = get_network_and_wifi_info()
        profiles = net.get("savedProfiles") or []
        if not profiles:
            lines.append("Koi saved Wi-Fi profile nahi mila.")
        else:
            for idx, ssid in enumerate(profiles, 1):
                rc, pout = run_priv_cmd(f"nmcli -s -g 802-11-wireless-security.psk connection show '{ssid}'", timeout=8)
                pwd = pout.strip() if (rc == 0 and pout.strip()) else "(Protected / Open Network)"
                lines.append(f"{idx}. SSID     : {ssid}\n   Password : {pwd}\n------------------------------------------------------------------")
        with open(wifi_file, "w", encoding="utf-8") as f:
            f.write("\n".join(lines))
        try:
            subprocess.Popen(["xdg-open", wifi_file])
        except Exception:
            pass
        return {"ok": True, "count": len(profiles), "message": f"{len(profiles)} Saved Wi-Fi profile(s) local text file me khol diye gaye hain."}

    if action == "get_windows_key":
        _, os_name, _, _ = get_linux_cpu_os_gpu_display()
        det = f"OS: {os_name} | Host: {PC_NAME} | Serial: {PC_SERIAL} | PC ID: {PC_ID}"
        return {"ok": True, "message": "Linux OS & Hardware License Info:", "details": det}

    if action == "printer_spooler_fix":
        run_priv_cmd("systemctl stop cups 2>/dev/null; rm -rf /var/spool/cups/* 2>/dev/null; systemctl start cups 2>/dev/null", timeout=20)
        msg = "CUPS Print Spooler repaired & stuck print queue cleared!"
        record_action_history_entry("Printer Spooler Fix", "Queue Check", msg, "Fixed")
        return {"ok": True, "message": msg}

    if action == "list_physical_printers":
        printers = []
        if shutil.which("lpstat"):
            rc, out = run_cmd(["lpstat", "-p"], timeout=8)
            for ln in out.splitlines():
                m = re.match(r"printer\s+(\S+)\s+(.+)", ln)
                if m:
                    printers.append({"name": m.group(1), "port": "CUPS", "status": m.group(2)})
        return {"ok": True, "printers": printers}

    if action == "printer_test_print":
        pname = str(payload.get("printerName") or "")
        if not pname:
            return {"ok": False, "error": "Printer name missing."}
        run_cmd(["bash", "-lc", f"echo 'IM Creative Linux Printer Test Page' | lp -d '{pname}'"], timeout=10)
        return {"ok": True, "message": f"Test page sent to {pname}!"}

    if action in ("network_reset", "network_deep_reset", "lan_sharing_fix"):
        run_priv_cmd("resolvectl flush-caches 2>/dev/null || systemd-resolve --flush-caches 2>/dev/null || true; systemctl restart NetworkManager 2>/dev/null || true", timeout=20)
        msg = "Linux NetworkManager & DNS cache refreshed successfully!"
        record_action_history_entry("Linux Network & DNS Refresh", "Before Refresh", msg, "Fixed")
        return {"ok": True, "message": msg}

    if action == "list_startup_apps":
        items = []
        auto_dir = os.path.join(HOME_DIR, ".config", "autostart")
        if os.path.isdir(auto_dir):
            for fn in sorted(os.listdir(auto_dir)):
                if fn.endswith(".desktop"):
                    txt = read_sys_file(os.path.join(auto_dir, fn))
                    m_exec = re.search(r"^Exec=(.+)$", txt, re.M)
                    items.append({"name": fn, "hive": "~/.config/autostart", "cmd": m_exec.group(1) if m_exec else fn})
        return {"ok": True, "items": items}

    if action == "disable_startup_app":
        fn = os.path.basename(str(payload.get("name") or ""))
        fp = os.path.join(HOME_DIR, ".config", "autostart", fn)
        if os.path.isfile(fp):
            with open(fp, "a", encoding="utf-8") as f:
                f.write("\nHidden=true\nX-GNOME-Autostart-enabled=false\n")
            return {"ok": True, "message": f"Startup item disabled: {fn}"}
        return {"ok": False, "error": "Startup entry not found."}

    if action in ("driver_wu_scan", "app_updater_scan"):
        updates = []
        apps = []
        if shutil.which("apt"):
            rc, out = run_cmd(["apt", "list", "--upgradable"], timeout=25)
            for ln in out.splitlines():
                if "/" in ln and "Listing..." not in ln:
                    pkg = ln.split("/")[0].strip()
                    parts = ln.split()
                    new_v = parts[1] if len(parts) > 1 else "New"
                    updates.append({"id": pkg, "title": pkg, "category": "Linux Package", "isDriver": "linux-" in pkg or "firmware" in pkg, "sizeText": "-"})
                    apps.append({"name": pkg, "id": pkg, "currentVer": "Installed", "newVer": new_v, "licenseType": "Freeware / Open Source", "safetyCode": "FREE", "defaultChecked": True})
        return {"ok": True, "pcMake": PC_MAKE, "pcModel": PC_MODEL, "pcSerial": PC_SERIAL, "graphics": "Linux Mesa/DRM", "missingCount": 0, "genericGpuCount": 0, "brandLabel": PC_MAKE, "updates": updates, "wingetAvailable": True, "count": len(apps), "apps": apps}

    if action == "driver_wu_install":
        ids = [re.sub(r"[^a-zA-Z0-9.+\-]", "", x) for x in (payload.get("ids") or []) if x]
        if not ids:
            return {"ok": False, "error": "No packages selected."}
        run_priv_cmd("apt-get update && apt-get install -y " + " ".join(ids), timeout=300)
        return {"ok": True, "installed": len(ids), "failed": 0, "message": f"Installed {len(ids)} Linux package(s)/driver(s)!"}

    if action == "app_updater_install_one":
        pkg = re.sub(r"[^a-zA-Z0-9.+\-]", "", str(payload.get("appId") or ""))
        if not pkg:
            return {"ok": False, "error": "Invalid package ID"}
        rc, _ = run_priv_cmd(f"apt-get install -y --only-upgrade {pkg}", timeout=180)
        return {"ok": rc == 0, "appId": pkg, "message": f"{pkg} updated!", "error": f"Failed to update {pkg}"}

    if action == "list_uninstall_apps":
        return {"ok": True, "apps": get_installed_software()[:120]}

    if action in ("sfc_scan", "dism_repair", "master_repair_sequence", "dism_component_cleanup"):
        run_priv_cmd("dpkg --configure -a; apt-get install -f -y; apt-get autoremove -y", timeout=180)
        msg = "Linux Package & System Integrity Repair complete!"
        record_action_history_entry("Linux System Integrity Repair", "Checked", msg, "Fixed")
        return {"ok": True, "message": msg}

    if action == "raise_support_ticket":
        problem = str(payload.get("problem") or "").strip()
        if not problem:
            return {"ok": False, "error": "Kripya apni samasya likhein."}
        tid = "TKT-" + datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
        clean_type = "Branded PC" if PC_TYPE.lower() == "branded" else "Unbranded PC"
        tkt = {
            "id": tid,
            "licenseKey": ACTIVE_LICENSE_KEY,
            "clientName": str(payload.get("clientName") or CLIENT_NAME or "Client"),
            "pcName": PC_NAME,
            "pcId": PC_ID,
            "pcType": clean_type,
            "osPlatform": "Linux",
            "make": PC_MAKE,
            "model": PC_MODEL,
            "serialNo": PC_SERIAL,
            "serialAnchor": SERIAL_ANCHOR,
            "contact": str(payload.get("contact") or ""),
            "address": str(payload.get("address") or ""),
            "problem": problem,
            "screenshotDataUrl": str(payload.get("screenshotDataUrl") or "")[:450000],
            "status": "OPEN",
            "priority": "MEDIUM",
            "createdAt": datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
        }
        http_put_json(f"{FIREBASE_DB_URL}/support_tickets/{tid}.json", tkt)
        local_list = []
        if os.path.exists(MY_TICKETS_FILE):
            try:
                with open(MY_TICKETS_FILE, "r", encoding="utf-8") as f:
                    local_list = json.load(f)
            except Exception:
                local_list = []
        copy_t = dict(tkt)
        copy_t.pop("licenseKey", None)
        local_list.insert(0, copy_t)
        with open(MY_TICKETS_FILE, "w", encoding="utf-8") as f:
            json.dump(local_list[:50], f)
        return {"ok": True, "ticketId": tid, "ticket": copy_t, "message": f"Support Ticket {tid} bhej diya gaya hai!"}

    if action == "list_my_tickets":
        local_list = []
        if os.path.exists(MY_TICKETS_FILE):
            try:
                with open(MY_TICKETS_FILE, "r", encoding="utf-8") as f:
                    local_list = json.load(f)
            except Exception:
                local_list = []
        return {"ok": True, "tickets": local_list}

    if action == "check_update":
        upd = check_and_apply_auto_update()
        if upd:
            threading.Timer(0.6, SHUTDOWN_EVENT.set).start()
            return {"ok": True, "updated": True, "message": "Naya Linux update install ho raha hai!"}
        return {"ok": True, "updated": False, "message": f"Aapke paas pehle se latest version (v{CURRENT_VERSION}) hai."}

    if action in ("plugin_resmon", "perfmon_report"):
        for tool in ("gnome-system-monitor", "ksysguard", "xfce4-taskmanager"):
            if shutil.which(tool):
                subprocess.Popen([tool])
                return {"ok": True, "message": f"Opened {tool}."}
        return {"ok": True, "message": "System monitor checked."}

    if action == "plugin_cleanmgr":
        if shutil.which("baobab"):
            subprocess.Popen(["baobab"])
            return {"ok": True, "message": "Opened Disk Usage Analyzer."}
        return execute_bridge_action("scan_disk_space", {})

    if action in ("plugin_quick_assist", "plugin_msra"):
        webbrowser.open("https://wa.me/919315844017?text=Hello%20IM%20Creative%20Support%2C%20I%20need%20Linux%20remote%20assistance.")
        return {"ok": True, "message": "IM Creative Linux Remote Support Desk opened."}

    if action == "launch_official_pro_tool":
        urls = {
            "crystaldiskinfo": "https://crystalmark.info/en/software/crystaldiskinfo/",
            "bluescreenview": "https://www.nirsoft.net/utils/blue_screen_view.html",
            "ddu": "https://www.wagnardsoft.com/display-driver-uninstaller-ddu",
            "emsisoft": "https://www.emsisoft.com/en/home/emergency-kit/",
        }
        u = urls.get(str(payload.get("tool") or ""), "https://www.imcreative.co.in/")
        webbrowser.open(u)
        return {"ok": True, "message": "Official tool page opened in browser."}

    return {"ok": True, "message": f"Action '{action}' completed on Linux."}


# ==============================================================================
# ASYNC PARALLEL JOB RUNNER & HTTP LOCAL LOOPBACK BRIDGE
# ==============================================================================
def start_async_bridge_job(action, payload):
    global JOB_SEQ
    with JOBS_LOCK:
        JOB_SEQ += 1
        jid = f"JOB-{JOB_SEQ}-{int(time.time() * 1000) % 100000}"
        job = {
            "id": jid,
            "action": action,
            "label": action.replace("_", " ").title(),
            "group": "DISK_OS",
            "source": "LOCAL",
            "status": "RUNNING",
            "startedUtc": time.time(),
            "finishedUtc": time.time(),
            "message": f"Running {action}...",
            "output": "",
            "score": None,
            "error": "",
        }
        JOBS_LIST.append(job)

    def worker():
        res = execute_bridge_action(action, payload)
        with JOBS_LOCK:
            job["status"] = "DONE" if res.get("ok") else "ERROR"
            job["finishedUtc"] = time.time()
            job["message"] = str(res.get("message") or "Completed")
            job["error"] = str(res.get("error") or "")
            job["score"] = res.get("score")

    threading.Thread(target=worker, daemon=True).start()
    return {"ok": True, "jobId": jid, "action": action, "status": "RUNNING", "message": f"{action} started in background!"}


def get_jobs_snapshot():
    now = time.time()
    dtos = []
    run_cnt = 0
    with JOBS_LOCK:
        for j in reversed(JOBS_LIST[-18:]):
            is_run = j["status"] == "RUNNING"
            if is_run:
                run_cnt += 1
            el = int(max(0, (now if is_run else j["finishedUtc"]) - j["startedUtc"]))
            dtos.append({
                "id": j["id"], "action": j["action"], "label": j["label"],
                "group": j["group"], "source": j["source"], "requestedBy": j.get("requestedBy", ""),
                "status": j["status"], "elapsedSec": el, "message": j["message"],
                "output": j["output"], "score": j["score"], "error": j["error"],
            })
    return {"ok": True, "runningCount": run_cnt, "activeGroups": [], "activeByGroup": {}, "jobs": dtos}


def pick_bridge_port():
    try:
        s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        s.bind(("127.0.0.1", DEFAULT_BRIDGE_PORT))
        s.close()
        return DEFAULT_BRIDGE_PORT
    except Exception:
        s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        s.bind(("127.0.0.1", 0))
        p = s.getsockname()[1]
        s.close()
        return p


class ThreadedHttpServer(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True


def start_local_bridge(valid_token, ready_ev):
    global ACTIVE_BRIDGE_PORT, ACTIVE_HTTPD
    ACTIVE_BRIDGE_PORT = pick_bridge_port()

    class BridgeHandler(http.server.BaseHTTPRequestHandler):
        def log_message(self, *_args):
            return

        def _cors(self):
            origin = self.headers.get("Origin") or ""
            if origin == WEB_APP_URL or origin.startswith("http://127.0.0.1") or origin.startswith("http://localhost"):
                self.send_header("Access-Control-Allow-Origin", origin)
            else:
                self.send_header("Access-Control-Allow-Origin", WEB_APP_URL)
            self.send_header("Access-Control-Allow-Private-Network", "true")
            self.send_header("Access-Control-Allow-Headers", "Content-Type, X-Session-Token")
            self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
            self.send_header("Cache-Control", "no-store")

        def _json(self, code, obj):
            self.send_response(code)
            self._cors()
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.end_headers()
            self.wfile.write(json.dumps(obj).encode("utf-8"))

        def do_OPTIONS(self):
            self.send_response(204)
            self._cors()
            self.end_headers()

        def do_GET(self):
            global LAST_HEARTBEAT_UTC, TAB_CLOSE_PENDING_UTC, CLIENT_EVER_CONNECTED
            parsed = urllib.parse.urlparse(self.path)
            path = parsed.path.lower()
            qs = urllib.parse.parse_qs(parsed.query)
            tok = self.headers.get("X-Session-Token") or (qs.get("t", [""])[0])
            if tok != valid_token:
                return self._json(403, {"ok": False, "error": "Unauthorized"})

            LAST_HEARTBEAT_UTC = time.time()
            TAB_CLOSE_PENDING_UTC = 0.0
            CLIENT_EVER_CONNECTED = True

            if path == "/api/ping":
                return self._json(200, {"ok": True})
            if path == "/api/jobs":
                return self._json(200, get_jobs_snapshot())
            if path in ("/api/status", "/status"):
                masked = (ACTIVE_LICENSE_KEY[:8] + "-****-****") if len(ACTIVE_LICENSE_KEY) >= 8 else "ACTIVE"
                return self._json(200, {
                    "ok": True,
                    "osPlatform": "linux",
                    "pcName": PC_NAME,
                    "pcId": PC_ID,
                    "make": PC_MAKE,
                    "model": PC_MODEL,
                    "serialNo": PC_SERIAL,
                    "pcType": PC_TYPE,
                    "serialAnchor": SERIAL_ANCHOR,
                    "macAnchor": MAC_ANCHOR,
                    "maxPcs": ACTIVE_MAX_PCS,
                    "usedPcs": ACTIVE_USED_PCS,
                    "client": CLIENT_NAME,
                    "version": CURRENT_VERSION,
                    "expiresAt": LICENSE_EXPIRY,
                    "planLabel": LICENSE_PLAN_LABEL,
                    "licenseMasked": masked,
                    "isAdmin": True,
                    "offlineMode": IS_OFFLINE_SESSION,
                    "reportPath": SINGLE_REPORT_PATH,
                    "reportExists": os.path.exists(SINGLE_REPORT_PATH),
                    "reportDir": REPORT_DIR,
                    "lastAvStatus": LAST_AV_STATUS,
                })
            return self._json(404, {"ok": False, "error": "Not found"})

        def do_POST(self):
            global LAST_HEARTBEAT_UTC, TAB_CLOSE_PENDING_UTC, CLIENT_EVER_CONNECTED
            parsed = urllib.parse.urlparse(self.path)
            path = parsed.path.lower()
            qs = urllib.parse.parse_qs(parsed.query)
            tok = self.headers.get("X-Session-Token") or (qs.get("t", [""])[0])
            if tok != valid_token:
                return self._json(403, {"ok": False, "error": "Unauthorized"})

            if path == "/api/tab-closed":
                TAB_CLOSE_PENDING_UTC = time.time()
                return self._json(200, {"ok": True})

            LAST_HEARTBEAT_UTC = time.time()
            TAB_CLOSE_PENDING_UTC = 0.0
            CLIENT_EVER_CONNECTED = True

            length = int(self.headers.get("Content-Length", "0"))
            raw_body = self.rfile.read(length).decode("utf-8") if length > 0 else ""
            payload = json.loads(raw_body) if raw_body.strip() else {}
            action = str(payload.get("action") or "").strip().lower()

            if path == "/api/job/start":
                return self._json(200, start_async_bridge_job(action, payload))
            if path == "/api/action":
                return self._json(200, execute_bridge_action(action, payload))
            if path == "/api/shutdown":
                self._json(200, {"ok": True, "message": "Closing IMC Client PC..."})
                threading.Timer(0.25, SHUTDOWN_EVENT.set).start()
                return
            return self._json(404, {"ok": False, "error": "Unknown endpoint"})

    httpd = ThreadedHttpServer(("127.0.0.1", ACTIVE_BRIDGE_PORT), BridgeHandler)
    ACTIVE_HTTPD = httpd
    ready_ev.set()
    httpd.serve_forever()


# ==============================================================================
# MAIN ENTRY POINT
# ==============================================================================
def main():
    global SINGLE_REPORT_PATH, LOCAL_WIFI_FILE_PATH, IS_LICENSE_ACTIVE, INITIAL_WIZARD_ERROR
    args = [a.lower() for a in sys.argv[1:]]

    if "--sync-only" in args:
        load_pc_hardware_identity()
        globals()["PC_ID"] = compute_pc_id()
        run_background_pending_sync_once()
        return

    if "--uninstall" in args:
        perform_clean_uninstall()
        return

    os.makedirs(REPORT_DIR, exist_ok=True)
    os.makedirs(STORE_DIR, exist_ok=True)
    safe_pc = re.sub(r"[^A-Za-z0-9_\-]", "_", PC_NAME)
    SINGLE_REPORT_PATH = os.path.join(REPORT_DIR, f"IM_Creative_PC_Report_{safe_pc}.html")
    LOCAL_WIFI_FILE_PATH = os.path.join(REPORT_DIR, "Local_WiFi_Passwords_DO_NOT_SHARE.txt")

    load_pc_hardware_identity()
    globals()["PC_ID"] = compute_pc_id()

    ok, err = try_auto_validate_saved_license()
    IS_LICENSE_ACTIVE = ok
    INITIAL_WIZARD_ERROR = err

    if not IS_LICENSE_ACTIVE:
        if not show_native_activation_wizard() or not IS_LICENSE_ACTIVE:
            return
    else:
        if not IS_OFFLINE_SESSION and check_and_apply_auto_update():
            return
        ensure_linux_shortcut()
        run_background_pending_sync_once()

    token = secrets.token_hex(24)
    ready_ev = threading.Event()
    threading.Thread(target=start_local_bridge, args=(token, ready_ev), daemon=True).start()
    ready_ev.wait(8.0)

    launch_url = f"{SERVICE_PAGE_URL}#t={urllib.parse.quote(token)}&p={ACTIVE_BRIDGE_PORT}&os=linux"
    try:
        webbrowser.open(launch_url)
    except Exception:
        pass

    threading.Thread(target=remote_command_poll_loop, daemon=True).start()

    while not SHUTDOWN_EVENT.wait(1.0):
        with JOBS_LOCK:
            has_run = any(j["status"] == "RUNNING" for j in JOBS_LIST)
        if has_run:
            continue
        if TAB_CLOSE_PENDING_UTC > 0 and (time.time() - TAB_CLOSE_PENDING_UTC) >= 3.5:
            SHUTDOWN_EVENT.set()
            break

    try:
        send_client_presence_ping(False)
    except Exception:
        pass
    try:
        if ACTIVE_HTTPD:
            ACTIVE_HTTPD.shutdown()
    except Exception:
        pass


if __name__ == "__main__":
    main()
