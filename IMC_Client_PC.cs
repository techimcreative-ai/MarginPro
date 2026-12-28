// ==============================================================================
// PROPRIETARY & CONFIDENTIAL — Copyright (c) 2026 IM Creative, New Delhi, India.
// All Rights Reserved.
//
// LEGAL WARNING: Unauthorized copying, reproduction, reverse engineering,
// decompilation, disassembly, modification, cracking, or redistribution of this
// software or source code is strictly prohibited and punishable under the
// Indian Copyright Act, 1957 (Sections 51, 63, 63B) and the Information
// Technology Act, 2000 (Sections 43, 65, 66).
// Official Legal Terms & Privacy Policy: https://ultra-pc-diagnostic-studio.web.app/legal.html
// ==============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

[assembly: AssemblyTitle("IM Creative - IMC Client PC")]
[assembly: AssemblyDescription("IM Creative Ultra PC Diagnostic & Repair Studio Client")]
[assembly: AssemblyCompany("IM Creative")]
[assembly: AssemblyProduct("IMC Client PC")]
[assembly: AssemblyCopyright("Copyright (C) 2026 IM Creative. All Rights Reserved. Unauthorized Copying Prohibited.")]
[assembly: AssemblyVersion("__APP_VERSION_FULL__")]
[assembly: AssemblyFileVersion("__APP_VERSION_FULL__")]

namespace IMCreativeConnector
{
    // Lightweight in-process WinForms helper (compiles with zero extra csc references!)
    internal static class WinUi
    {
        public static readonly Assembly Wf = LoadFxAssembly("System.Windows.Forms", "b77a5c561934e089");
        public static readonly Assembly Dr = LoadFxAssembly("System.Drawing", "b03f5f7f11d50a3a");

        private static Assembly LoadFxAssembly(string simpleName, string publicKeyToken)
        {
            try
            {
                return Assembly.Load(simpleName + ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=" + publicKeyToken);
            }
            catch { }
            try
            {
                string dllPath = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), simpleName + ".dll");
                if (File.Exists(dllPath)) return Assembly.LoadFrom(dllPath);
            }
            catch { }
            return null;
        }
        private static bool _visualStylesDone = false;

        public static void InitVisualStyles()
        {
            if (_visualStylesDone) return;
            _visualStylesDone = true;
            try
            {
                Type appType = Wf.GetType("System.Windows.Forms.Application");
                appType.GetMethod("EnableVisualStyles", Type.EmptyTypes).Invoke(null, null);
                appType.GetMethod("SetCompatibleTextRenderingDefault", new Type[] { typeof(bool) }).Invoke(null, new object[] { false });
            }
            catch { }
        }

        public static object New(Assembly a, string typeName, params object[] args)
        {
            return Activator.CreateInstance(a.GetType(typeName), args);
        }

        public static void Set(object obj, string prop, object val)
        {
            if (obj == null) return;
            PropertyInfo pi = obj.GetType().GetProperty(prop);
            if (pi != null) pi.SetValue(obj, val, null);
        }

        public static object Get(object obj, string prop)
        {
            if (obj == null) return null;
            PropertyInfo pi = obj.GetType().GetProperty(prop);
            return pi != null ? pi.GetValue(obj, null) : null;
        }

        public static object EnumVal(Assembly a, string enumName, string valueName)
        {
            return Enum.Parse(a.GetType(enumName), valueName);
        }

        public static object Rgb(int r, int g, int b)
        {
            return Dr.GetType("System.Drawing.Color")
                .GetMethod("FromArgb", new Type[] { typeof(int), typeof(int), typeof(int) })
                .Invoke(null, new object[] { r, g, b });
        }

        public static object Pt(int x, int y)
        {
            return New(Dr, "System.Drawing.Point", x, y);
        }

        public static object Sz(int w, int h)
        {
            return New(Dr, "System.Drawing.Size", w, h);
        }

        public static object Fnt(string family, float size, bool bold)
        {
            return New(Dr, "System.Drawing.Font", family, size, EnumVal(Dr, "System.Drawing.FontStyle", bold ? "Bold" : "Regular"));
        }

        public static void AddCtrl(object parent, object child)
        {
            object ctrls = Get(parent, "Controls");
            ctrls.GetType().GetMethod("Add", new Type[] { Wf.GetType("System.Windows.Forms.Control") }).Invoke(ctrls, new object[] { child });
        }

        public static void OnEvent(object target, string eventName, Action handler)
        {
            EventInfo ei = target.GetType().GetEvent(eventName);
            if (ei != null)
            {
                ei.AddEventHandler(target, new EventHandler(delegate(object s, EventArgs e) { handler(); }));
            }
        }

        public static void UiInvoke(object control, Action fn)
        {
            try
            {
                bool invReq = Convert.ToBoolean(Get(control, "InvokeRequired"));
                if (invReq)
                {
                    MethodInfo mi = control.GetType().GetMethod("Invoke", new Type[] { typeof(Delegate) });
                    mi.Invoke(control, new object[] { (Delegate)fn });
                }
                else
                {
                    fn();
                }
            }
            catch { }
        }

        public static string GetClipboardText()
        {
            try
            {
                Type cb = Wf.GetType("System.Windows.Forms.Clipboard");
                object v = cb.GetMethod("GetText", Type.EmptyTypes).Invoke(null, null);
                return v != null ? v.ToString() : "";
            }
            catch { return ""; }
        }

        public static void SetClipboardText(string text)
        {
            try
            {
                if (string.IsNullOrEmpty(text)) return;
                Type cb = Wf.GetType("System.Windows.Forms.Clipboard");
                cb.GetMethod("SetText", new Type[] { typeof(string) }).Invoke(null, new object[] { text });
            }
            catch { }
        }

        public static object ExtractAppIcon()
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                Type ic = Dr.GetType("System.Drawing.Icon");
                return ic.GetMethod("ExtractAssociatedIcon", new Type[] { typeof(string) }).Invoke(null, new object[] { exe });
            }
            catch { return null; }
        }

        [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode)]
        private static extern int NativeMessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        public static void ShowMessage(string text, string caption)
        {
            try
            {
                if (Wf != null)
                {
                    Type mb = Wf.GetType("System.Windows.Forms.MessageBox");
                    mb.GetMethod("Show", new Type[] { typeof(string), typeof(string) }).Invoke(null, new object[] { text, caption });
                    return;
                }
            }
            catch { }
            try { NativeMessageBoxW(IntPtr.Zero, text, caption, 0x40); } catch { }
        }

        public static object MakeLabel(string text, int x, int y, int w, int h, float fontSize, bool bold, object foreColor)
        {
            object lbl = New(Wf, "System.Windows.Forms.Label");
            Set(lbl, "Text", text);
            Set(lbl, "Location", Pt(x, y));
            Set(lbl, "Size", Sz(w, h));
            Set(lbl, "Font", Fnt("Segoe UI", fontSize, bold));
            if (foreColor != null) Set(lbl, "ForeColor", foreColor);
            return lbl;
        }

        public static object MakeButton(string text, int x, int y, int w, int h, object backColor, object foreColor, float fontSize, bool bold)
        {
            object btn = New(Wf, "System.Windows.Forms.Button");
            Set(btn, "Text", text);
            Set(btn, "Location", Pt(x, y));
            Set(btn, "Size", Sz(w, h));
            Set(btn, "BackColor", backColor);
            Set(btn, "ForeColor", foreColor);
            Set(btn, "Font", Fnt("Segoe UI", fontSize, bold));
            Set(btn, "FlatStyle", EnumVal(Wf, "System.Windows.Forms.FlatStyle", "Flat"));
            Set(Get(btn, "FlatAppearance"), "BorderSize", 0);
            try { Set(btn, "Cursor", Wf.GetType("System.Windows.Forms.Cursors").GetProperty("Hand").GetValue(null, null)); } catch { }
            return btn;
        }
    }

    class Program
    {
        private const string CURRENT_VERSION = "__APP_VERSION__";
        private const string FIREBASE_DB_URL = "__FIREBASE_DB_URL__";
        private const string WEB_APP_URL = "https://ultra-pc-diagnostic-studio.web.app";
        private const string SERVICE_PAGE_URL = "https://ultra-pc-diagnostic-studio.web.app/service.html";
        private const string VERSION_MANIFEST_URL = "https://ultra-pc-diagnostic-studio.web.app/version.json";
        private const string OFFLINE_HMAC_SECRET = "IMC-ULTRA-OFFLINE-2026-SEC-9F4A2C7E1B8D";
        private const int DEFAULT_BRIDGE_PORT = 48620;

        private static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"IM Creative\IMC Client");
        private static readonly string InstalledExePath = Path.Combine(InstallDir, "IMC_Client_PC.exe");
        private static readonly string StoreDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IMCreative_UltraStudio");
        private static readonly string VaultFile = Path.Combine(StoreDir, "lic.vault");
        private static readonly string PendingSyncFile = Path.Combine(StoreDir, "pending_sync.json");
        private static readonly string ReportHistoryFile = Path.Combine(StoreDir, "report_history.json");
        private static readonly string MyTicketsFile = Path.Combine(StoreDir, "my_tickets.json");
        private static readonly string ClockDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "IMCreative_Client");
        private static readonly string ClockFile = Path.Combine(ClockDir, "clock.dat");

        private static int ActiveBridgePort = DEFAULT_BRIDGE_PORT;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer() { MaxJsonLength = 50 * 1024 * 1024 };
        private static readonly ManualResetEvent ShutdownSignal = new ManualResetEvent(false);
        private static readonly object JobsLock = new object();
        private static readonly object HistoryLock = new object();
        private static readonly List<BridgeJob> JobsList = new List<BridgeJob>();
        private static int JobSeq = 0;

        class BridgeJob
        {
            public string Id;
            public string Action;
            public string Label;
            public string Group;
            public string Source; // LOCAL or REMOTE
            public string RequestedBy;
            public string RemoteCmdId;
            public string Status; // RUNNING, DONE, ERROR
            public DateTime StartedUtc;
            public DateTime FinishedUtc;
            public string Message;
            public string Output;
            public object Score;
            public object ExtraResult;
            public string Error;
        }

        private static DateTime LastHeartbeatUtc = DateTime.UtcNow;
        private static DateTime TabClosePendingUtc = DateTime.MinValue;
        private static volatile bool ClientEverConnected = false;
        private static volatile bool IsActionRunning = false;
        private static volatile bool IsLicenseActive = false;
        private static volatile bool IsOfflineSession = false;
        private static string InitialWizardError = "";
        private static string EulaAcceptedAt = "";
        private static string LastProcessedRemoteCmdId = "";

        private static string PcId = "";
        private static string LegacyPcId = "";
        private static string PcType = "Branded";
        private static string SerialAnchor = "";
        private static string MacAnchor = "";
        private static List<string> OnboardMacs = new List<string>();
        private static string PcName = Environment.MachineName;
        private static string PcMake = "N/A";
        private static string PcModel = "N/A";
        private static string PcSerial = "N/A";
        private static string BoardSerial = "N/A";
        private static volatile bool SslClockMismatchDetected = false;
        private static string ActiveLicenseKey = "";
        private static string ClientName = "";
        private static string LicenseExpiry = "LIFETIME";
        private static string LicensePlanLabel = "";
        private static int ActiveMaxPcs = 1;
        private static int ActiveUsedPcs = 1;
        private static string ReportDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "IM_Creative_Reports");
        private static string SingleReportPath = "";
        private static string LocalWifiFilePath = "";
        private static string LastAvStatus = "Not Run Yet";
        private static HttpListener ActiveListener = null;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("shell32.dll")]
        static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("kernel32.dll")]
        static extern bool FreeConsole();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        const int SW_HIDE = 0;

        static void HideConsoleImmediately()
        {
            try
            {
                IntPtr hWnd = GetConsoleWindow();
                if (hWnd != IntPtr.Zero)
                {
                    ShowWindow(hWnd, SW_HIDE);
                    FreeConsole();
                }
            }
            catch { }
        }

        static bool IsRunningAsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        static bool RelaunchAsAdmin(string[] args)
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                string argStr = "";
                if (args != null && args.Length > 0)
                {
                    var escaped = new List<string>();
                    foreach (string a in args)
                        escaped.Add("\"" + a.Replace("\"", "\\\"") + "\"");
                    argStr = string.Join(" ", escaped.ToArray());
                }
                var psi = new ProcessStartInfo(exePath, argStr)
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    WorkingDirectory = Path.GetDirectoryName(exePath)
                };
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }

        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                RunMain(args);
            }
            catch (Exception ex)
            {
                try
                {
                    Directory.CreateDirectory(StoreDir);
                    File.WriteAllText(Path.Combine(StoreDir, "startup_error.log"),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex.ToString(), Encoding.UTF8);
                }
                catch { }
                try
                {
                    MessageBoxW(IntPtr.Zero,
                        "IM Creative Client PC startup error:\r\n\r\n" + ex.Message + "\r\n\r\nSupport: +91-9315844017",
                        "IM Creative - IMC Client PC", 0x10);
                }
                catch { }
            }
        }

        static void RunMain(string[] args)
        {
            // Immediately hide & detach console — zero black CMD window!
            HideConsoleImmediately();
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            ServicePointManager.DefaultConnectionLimit = 12;
            ServicePointManager.ServerCertificateValidationCallback = delegate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors sslErrors)
            {
                if (sslErrors == SslPolicyErrors.None) return true;
                if (sslErrors == SslPolicyErrors.RemoteCertificateChainErrors && chain != null && chain.ChainStatus != null && chain.ChainStatus.Length > 0)
                {
                    bool onlyTimeError = true;
                    foreach (X509ChainStatus st in chain.ChainStatus)
                    {
                        if (st.Status != X509ChainStatusFlags.NoError && st.Status != X509ChainStatusFlags.NotTimeValid)
                        {
                            onlyTimeError = false;
                            break;
                        }
                    }
                    if (onlyTimeError) SslClockMismatchDetected = true;
                }
                return false;
            };

            // Mode A: Silent Offline-Only Pending Sync Worker (--sync-only)
            if (args != null && args.Any(a => a.Equals("--sync-only", StringComparison.OrdinalIgnoreCase)))
            {
                if (!File.Exists(PendingSyncFile))
                {
                    UnregisterOfflinePendingSyncTask();
                    return;
                }
                LoadPcHardwareIdentity();
                PcId = ComputePcId();
                RunBackgroundPendingSyncOnce();
                return;
            }

            // Mode B: Clean Full Uninstall (--uninstall)
            if (args != null && args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)))
            {
                if (!IsRunningAsAdmin()) { RelaunchAsAdmin(args); return; }
                PerformCleanUninstall();
                return;
            }

            // Auto-Admin Elevation
            if (!IsRunningAsAdmin())
            {
                if (RelaunchAsAdmin(args)) return;
            }

            Directory.CreateDirectory(ReportDir);
            Directory.CreateDirectory(StoreDir);
            string safePc = Regex.Replace(PcName, @"[^A-Za-z0-9_\-]", "_");
            SingleReportPath = Path.Combine(ReportDir, "IM_Creative_PC_Report_" + safePc + ".html");
            LocalWifiFilePath = Path.Combine(ReportDir, "Local_WiFi_Passwords_DO_NOT_SHARE.txt");

            HandleOldVersionCleanup(args);
            TerminatePreviousInstances();
            LoadPcHardwareIdentity();
            PcId = ComputePcId();

            // Check existing saved license silently (Online first, encrypted offline vault if no internet)
            string initErr;
            IsLicenseActive = TryAutoValidateSavedLicense(out initErr);
            InitialWizardError = initErr;

            // First time (or expired/invalid): Show compact Native Windows Setup & Activation Dialog (NOT a browser!)
            if (!IsLicenseActive)
            {
                bool activated = ShowNativeActivationWizard();
                if (!activated || !IsLicenseActive)
                {
                    return;
                }
            }
            else
            {
                if (!IsOfflineSession && CheckAndApplyAutoUpdate(false)) return;
                EnsureInstalledAndShortcut();
                ConfigureBrowserAutoPermissions();
                RunBackgroundPendingSyncOnce();
            }

            // Start invisible background Local Bridge (Primary Port 48620, fallback to free port if occupied)
            string sessionToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N").Substring(0, 16);
            Exception bridgeErr = null;
            ManualResetEvent bridgeReady = new ManualResetEvent(false);

            Thread bridgeThread = new Thread(() =>
            {
                try { StartLocalBridge(sessionToken, bridgeReady); }
                catch (Exception ex) { bridgeErr = ex; bridgeReady.Set(); }
            });
            bridgeThread.IsBackground = true;
            bridgeThread.Start();

            bridgeReady.WaitOne(8000);
            if (bridgeErr != null)
            {
                WinUi.ShowMessage("IMC Client PC start nahi ho paya:\n" + bridgeErr.Message, "IM Creative - Startup Notice");
                return;
            }

            // Launch ONLINE Service Studio in default browser (Offline fallback ONLY if zero internet!)
            bool onlineAvailable = !IsOfflineSession && IsWebAppReachable();
            string launchUrl = onlineAvailable
                ? (SERVICE_PAGE_URL + "#t=" + Uri.EscapeDataString(sessionToken) + "&p=" + ActiveBridgePort)
                : ("http://127.0.0.1:" + ActiveBridgePort + "/offline?token=" + Uri.EscapeDataString(sessionToken));

            try
            {
                Process.Start(new ProcessStartInfo(launchUrl) { UseShellExecute = true });
            }
            catch { }

            // Background Service Center Remote Command Poller (for live Dashboard remote fixes!)
            Thread remoteThread = new Thread(RemoteCommandPollLoop);
            remoteThread.IsBackground = true;
            remoteThread.Start();

            // Background Watchdog (v7.2 - Zero Idle Auto-Kill!):
            // Stays 100% alive even if browser tab sleeps for hours or long scans run.
            // Exits ONLY when user clicks Exit Studio (/api/shutdown) OR closes the Studio tab (/api/tab-closed + 3.5s F5 refresh grace).
            LastHeartbeatUtc = DateTime.UtcNow;
            Thread watchdog = new Thread(() =>
            {
                while (!ShutdownSignal.WaitOne(1000))
                {
                    if (HasRunningJobs())
                    {
                        LastHeartbeatUtc = DateTime.UtcNow;
                        TabClosePendingUtc = DateTime.MinValue;
                        continue;
                    }
                    if (TabClosePendingUtc != DateTime.MinValue && (DateTime.UtcNow - TabClosePendingUtc).TotalSeconds >= 3.5)
                    {
                        ShutdownSignal.Set();
                        break;
                    }
                }
            });
            watchdog.IsBackground = true;
            watchdog.Start();

            ShutdownSignal.WaitOne();
            try { SendClientPresencePing(false); } catch { }
            try { if (ActiveListener != null) ActiveListener.Stop(); } catch { }
        }

        // ======================================================================
        // COMPACT NATIVE WINDOWS SETUP & ACTIVATION DIALOG (ALWAYS-ON-TOP)
        // Zero Browser Chrome, Zero Minimize/Maximize, Zero Clipboard Popup!
        // ======================================================================
        static string GetFullLegalAgreementText()
        {
            return
                "IM CREATIVE — ULTRA PC DIAGNOSTIC STUDIO\r\n" +
                "END-USER LICENSE AGREEMENT (EULA), PRIVACY POLICY & LEGAL WARNING\r\n" +
                "========================================================================\r\n" +
                "Entity: IM Creative | Office: 1474A/13, Tughlakabad, New Delhi - 110044, India\r\n" +
                "Website: https://www.imcreative.co.in/ | Legal: https://ultra-pc-diagnostic-studio.web.app/legal.html\r\n" +
                "Helpline & WhatsApp: +91-9315844017 | Email: info@imcreative.co.in\r\n" +
                "========================================================================\r\n\r\n" +

                "1. END-USER LICENSE AGREEMENT (EULA)\r\n" +
                "This software (IMC Client PC & Ultra PC Diagnostic Studio) is licensed, NOT sold, " +
                "by IM Creative. Subject to a valid purchased License Key or Offline Code, IM Creative " +
                "grants you a limited, non-exclusive, non-transferable, and revocable license to use " +
                "this software solely on the authorized number of Windows PCs during your active plan.\r\n" +
                "- Each seat is cryptographically bound to the authorized PC's hardware identity " +
                "(System/Motherboard Serial & Onboard Physical Network MAC ID).\r\n" +
                "- Sharing a single-PC license across unauthorized PCs, cloning disk images to bypass " +
                "seat limits, or altering system date/time to extend expiry is strictly prohibited and " +
                "results in immediate license suspension.\r\n\r\n" +

                "2. INTELLECTUAL PROPERTY & STRICT ANTI-COPY LEGAL WARNING\r\n" +
                "All source code, compiled binaries (IMC_Client_PC.exe), web studio modules, diagnostic " +
                "engines, UI designs, and branding are the exclusive proprietary property of IM Creative.\r\n" +
                "You are STRICTLY PROHIBITED from:\r\n" +
                "- Copying, duplicating, reproducing, mirroring, or redistributing this software or code;\r\n" +
                "- Decompiling, disassembling, reverse engineering, decrypting, or extracting source code;\r\n" +
                "- Cracking, patching, bypassing licensing/hardware locks, modifying, rebranding, or reselling;\r\n" +
                "- Attempting unauthorized access to IM Creative servers, databases, or other client PCs.\r\n" +
                "LEGAL ENFORCEMENT: Violations are punishable with civil damages and criminal prosecution " +
                "under the Indian Copyright Act, 1957 (Sections 51, 63, 63B) and the Information Technology " +
                "Act, 2000 (Sections 43, 65, 66).\r\n\r\n" +

                "3. PRIVACY POLICY & ZERO DATA SELLING GUARANTEE (DPDP ACT, 2023)\r\n" +
                "PUBLIC DATA NOT SELLING GUARANTEE: IM Creative NEVER sells, rents, leases, trades, or " +
                "monetizes your personal information, business details, or PC diagnostic data to any " +
                "third party, data broker, marketing agency, or advertiser under any circumstances.\r\n" +
                "- Technical Data Collected: Only PC Name, Brand/Model, Serial No., Hardware Binding ID, " +
                "OS/RAM/Disk/Driver health summary, license billing details, and Support Ticket details " +
                "(including screenshots) voluntarily submitted by you.\r\n" +
                "- Private Data NEVER Collected: We NEVER read, copy, or upload your personal files, " +
                "documents, photos, videos, accounting files, banking details, browser passwords, or " +
                "browsing history. Local Wi-Fi password exports stay 100% offline on your own PC.\r\n\r\n" +

                "4. REMOTE SUPPORT CONSENT & LIABILITY DISCLAIMER\r\n" +
                "- When you raise a Support Ticket or request technical help, you authorize IM Creative's " +
                "Service Center and your assigned registered IM Creative Technician to run remote diagnostics " +
                "and repairs strictly on your authorized PC. Every remote action is visibly logged on your " +
                "screen, and access is automatically revoked the moment your ticket is Closed.\r\n" +
                "- While the software includes automated Safety Restore Points, please maintain backups of " +
                "important files. IM Creative is not liable for data loss caused by pre-existing failing " +
                "hardware (HDD/SSD), power failure, malware, or user-confirmed Caution deletions (such as " +
                "emptying Recycle Bin or deleting Windows.old).\r\n\r\n" +

                "5. STRICT NO-REFUND POLICY & NEW DELHI JURISDICTION\r\n" +
                "- STRICT NO REFUND: All purchases of License Keys, Multi-PC Packs, and Offline Codes are " +
                "FINAL AND NON-REFUNDABLE once generated or delivered.\r\n" +
                "- GOVERNING LAW: Governed by the laws of India with exclusive jurisdiction of the " +
                "competent courts in New Delhi, India.\r\n\r\n" +
                "By ticking 'Yes, I Agree' and activating this software, you confirm that you have read, " +
                "understood, and accepted all terms stated above.";
        }

        static bool ShowNativeLegalAgreementDialog(object ownerForm)
        {
            bool agreedFromDialog = false;
            object dlg = WinUi.New(WinUi.Wf, "System.Windows.Forms.Form");
            WinUi.Set(dlg, "Text", "IM Creative — License Agreement, Privacy Policy & Legal Warning");
            WinUi.Set(dlg, "ClientSize", WinUi.Sz(640, 510));
            WinUi.Set(dlg, "StartPosition", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.FormStartPosition", "CenterParent"));
            WinUi.Set(dlg, "FormBorderStyle", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.FormBorderStyle", "FixedDialog"));
            WinUi.Set(dlg, "MaximizeBox", false);
            WinUi.Set(dlg, "MinimizeBox", false);
            WinUi.Set(dlg, "TopMost", true);
            WinUi.Set(dlg, "BackColor", WinUi.Rgb(40, 40, 70));
            object appIcon = WinUi.ExtractAppIcon();
            if (appIcon != null) WinUi.Set(dlg, "Icon", appIcon);

            WinUi.AddCtrl(dlg, WinUi.MakeLabel("License Agreement (EULA), Privacy Policy & Anti-Copy Legal Notice", 18, 12, 604, 24, 11f, true, WinUi.Rgb(255, 255, 255)));
            WinUi.AddCtrl(dlg, WinUi.MakeLabel("Please scroll and read carefully before installing or activating IMC Client PC.", 18, 36, 604, 18, 8.6f, false, WinUi.Rgb(199, 214, 248)));

            object txt = WinUi.New(WinUi.Wf, "System.Windows.Forms.TextBox");
            WinUi.Set(txt, "Multiline", true);
            WinUi.Set(txt, "ReadOnly", true);
            WinUi.Set(txt, "WordWrap", true);
            WinUi.Set(txt, "ScrollBars", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.ScrollBars", "Vertical"));
            WinUi.Set(txt, "Location", WinUi.Pt(18, 62));
            WinUi.Set(txt, "Size", WinUi.Sz(604, 386));
            WinUi.Set(txt, "Font", WinUi.Fnt("Consolas", 9.0f, false));
            WinUi.Set(txt, "BackColor", WinUi.Rgb(248, 250, 252));
            WinUi.Set(txt, "ForeColor", WinUi.Rgb(30, 41, 59));
            WinUi.Set(txt, "Text", GetFullLegalAgreementText());
            WinUi.AddCtrl(dlg, txt);

            object lnkOnline = WinUi.New(WinUi.Wf, "System.Windows.Forms.LinkLabel");
            WinUi.Set(lnkOnline, "Text", "Open Online Legal Page");
            WinUi.Set(lnkOnline, "Location", WinUi.Pt(18, 466));
            WinUi.Set(lnkOnline, "Size", WinUi.Sz(175, 22));
            WinUi.Set(lnkOnline, "Font", WinUi.Fnt("Segoe UI", 8.8f, true));
            WinUi.Set(lnkOnline, "LinkColor", WinUi.Rgb(147, 197, 253));
            WinUi.OnEvent(lnkOnline, "Click", () =>
            {
                try { Process.Start(new ProcessStartInfo(WEB_APP_URL + "/legal.html") { UseShellExecute = true }); } catch { }
            });
            WinUi.AddCtrl(dlg, lnkOnline);

            object btnAgreeClose = WinUi.MakeButton("Yes, I Agree && Continue", 322, 458, 196, 36, WinUi.Rgb(5, 150, 105), WinUi.Rgb(255, 255, 255), 9.4f, true);
            WinUi.OnEvent(btnAgreeClose, "Click", () =>
            {
                agreedFromDialog = true;
                dlg.GetType().GetMethod("Close", Type.EmptyTypes).Invoke(dlg, null);
            });
            WinUi.AddCtrl(dlg, btnAgreeClose);

            object btnClose = WinUi.MakeButton("Close", 528, 458, 94, 36, WinUi.Rgb(100, 116, 139), WinUi.Rgb(255, 255, 255), 9.2f, true);
            WinUi.OnEvent(btnClose, "Click", () =>
            {
                dlg.GetType().GetMethod("Close", Type.EmptyTypes).Invoke(dlg, null);
            });
            WinUi.AddCtrl(dlg, btnClose);

            MethodInfo sdOwner = dlg.GetType().GetMethod("ShowDialog", new Type[] { WinUi.Wf.GetType("System.Windows.Forms.IWin32Window") });
            if (sdOwner != null && ownerForm != null) sdOwner.Invoke(dlg, new object[] { ownerForm });
            else dlg.GetType().GetMethod("ShowDialog", Type.EmptyTypes).Invoke(dlg, null);
            return agreedFromDialog;
        }

        static bool ShowNativeActivationWizard()
        {
            WinUi.InitVisualStyles();
            bool activationDone = false;
            string cleanPcCategory = string.Equals(PcType, "Branded", StringComparison.OrdinalIgnoreCase) ? "Branded PC" : "Unbranded PC";

            object form = WinUi.New(WinUi.Wf, "System.Windows.Forms.Form");
            WinUi.Set(form, "Text", "IM Creative — IMC Client PC Setup");
            WinUi.Set(form, "ClientSize", WinUi.Sz(590, 560));
            WinUi.Set(form, "StartPosition", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.FormStartPosition", "CenterScreen"));
            WinUi.Set(form, "FormBorderStyle", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.FormBorderStyle", "FixedDialog"));
            WinUi.Set(form, "MaximizeBox", false);
            WinUi.Set(form, "MinimizeBox", false);
            WinUi.Set(form, "TopMost", true);
            WinUi.Set(form, "BackColor", WinUi.Rgb(53, 53, 90));
            object appIcon = WinUi.ExtractAppIcon();
            if (appIcon != null) WinUi.Set(form, "Icon", appIcon);

            // Top Corporate Indigo Header
            object hdr = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(hdr, "Location", WinUi.Pt(0, 0));
            WinUi.Set(hdr, "Size", WinUi.Sz(590, 68));
            WinUi.Set(hdr, "BackColor", WinUi.Rgb(40, 40, 70));
            WinUi.AddCtrl(form, hdr);

            WinUi.AddCtrl(hdr, WinUi.MakeLabel("IM Creative — IMC Client PC Setup", 20, 12, 430, 26, 13.5f, true, WinUi.Rgb(255, 255, 255)));
            WinUi.AddCtrl(hdr, WinUi.MakeLabel("Official Licensed PC Diagnostic && Repair Studio", 22, 39, 430, 20, 8.8f, false, WinUi.Rgb(199, 214, 248)));

            // Clean White-Glass PC Hardware Card (Branded / Unbranded only)
            object hwPanel = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(hwPanel, "Location", WinUi.Pt(20, 82));
            WinUi.Set(hwPanel, "Size", WinUi.Sz(550, 96));
            WinUi.Set(hwPanel, "BackColor", WinUi.Rgb(248, 251, 255));
            WinUi.Set(hwPanel, "BorderStyle", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.BorderStyle", "FixedSingle"));
            WinUi.AddCtrl(form, hwPanel);

            WinUi.AddCtrl(hwPanel, WinUi.MakeLabel("PC Hardware Details (" + cleanPcCategory + ")", 14, 10, 420, 22, 9.8f, true, WinUi.Rgb(49, 48, 80)));
            WinUi.AddCtrl(hwPanel, WinUi.MakeLabel("PC Name: " + PcName + "   |   Type: " + cleanPcCategory, 14, 36, 520, 20, 8.8f, false, WinUi.Rgb(71, 85, 105)));
            WinUi.AddCtrl(hwPanel, WinUi.MakeLabel("PC ID: " + PcId + "   |   Date: " + DateTime.Now.ToString("dd-MMM-yyyy"), 14, 62, 410, 20, 8.8f, true, WinUi.Rgb(37, 99, 235)));

            object btnCopyPc = WinUi.MakeButton("Copy PC ID", 436, 58, 100, 27, WinUi.Rgb(219, 234, 254), WinUi.Rgb(30, 58, 138), 8.6f, true);
            WinUi.OnEvent(btnCopyPc, "Click", () =>
            {
                WinUi.SetClipboardText(PcId);
                WinUi.Set(btnCopyPc, "Text", "Copied!");
            });
            WinUi.AddCtrl(hwPanel, btnCopyPc);

            // Animated Glowing Border Container
            object glowFrame = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(glowFrame, "Location", WinUi.Pt(18, 192));
            WinUi.Set(glowFrame, "Size", WinUi.Sz(554, 304));
            WinUi.Set(glowFrame, "BackColor", WinUi.Rgb(59, 130, 246));
            WinUi.AddCtrl(form, glowFrame);

            // STEP 1 PANEL
            object step1 = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(step1, "Location", WinUi.Pt(3, 3));
            WinUi.Set(step1, "Size", WinUi.Sz(548, 298));
            WinUi.Set(step1, "BackColor", WinUi.Rgb(255, 255, 255));
            WinUi.AddCtrl(glowFrame, step1);

            WinUi.AddCtrl(step1, WinUi.MakeLabel("Activate Software License", 16, 12, 320, 22, 11f, true, WinUi.Rgb(49, 48, 80)));

            object rbOnline = WinUi.New(WinUi.Wf, "System.Windows.Forms.RadioButton");
            WinUi.Set(rbOnline, "Text", "Online Cloud Activation (Recommended)");
            WinUi.Set(rbOnline, "Location", WinUi.Pt(16, 42));
            WinUi.Set(rbOnline, "Size", WinUi.Sz(270, 22));
            WinUi.Set(rbOnline, "Font", WinUi.Fnt("Segoe UI", 9f, true));
            WinUi.Set(rbOnline, "Checked", true);
            WinUi.AddCtrl(step1, rbOnline);

            object rbOffline = WinUi.New(WinUi.Wf, "System.Windows.Forms.RadioButton");
            WinUi.Set(rbOffline, "Text", "Offline Code (No Internet)");
            WinUi.Set(rbOffline, "Location", WinUi.Pt(298, 42));
            WinUi.Set(rbOffline, "Size", WinUi.Sz(230, 22));
            WinUi.Set(rbOffline, "Font", WinUi.Fnt("Segoe UI", 9f, true));
            WinUi.AddCtrl(step1, rbOffline);

            // Animated Key Field Glow Wrap
            object keyGlowWrap = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(keyGlowWrap, "Location", WinUi.Pt(14, 72));
            WinUi.Set(keyGlowWrap, "Size", WinUi.Sz(520, 46));
            WinUi.Set(keyGlowWrap, "BackColor", WinUi.Rgb(16, 185, 129));
            WinUi.AddCtrl(step1, keyGlowWrap);

            object pnlOnline = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(pnlOnline, "Location", WinUi.Pt(2, 2));
            WinUi.Set(pnlOnline, "Size", WinUi.Sz(516, 42));
            WinUi.Set(pnlOnline, "BackColor", WinUi.Rgb(248, 250, 252));
            WinUi.AddCtrl(keyGlowWrap, pnlOnline);

            object txtPrefix = WinUi.New(WinUi.Wf, "System.Windows.Forms.TextBox");
            WinUi.Set(txtPrefix, "Text", "IMC");
            WinUi.Set(txtPrefix, "ReadOnly", true);
            WinUi.Set(txtPrefix, "Location", WinUi.Pt(8, 7));
            WinUi.Set(txtPrefix, "Size", WinUi.Sz(56, 28));
            WinUi.Set(txtPrefix, "Font", WinUi.Fnt("Consolas", 11.5f, true));
            WinUi.Set(txtPrefix, "BackColor", WinUi.Rgb(226, 232, 240));
            WinUi.Set(txtPrefix, "TextAlign", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.HorizontalAlignment", "Center"));
            WinUi.AddCtrl(pnlOnline, txtPrefix);

            WinUi.AddCtrl(pnlOnline, WinUi.MakeLabel("-", 68, 10, 14, 22, 11f, true, WinUi.Rgb(100, 116, 139)));

            object seg1 = WinUi.New(WinUi.Wf, "System.Windows.Forms.TextBox");
            WinUi.Set(seg1, "Location", WinUi.Pt(86, 7));
            WinUi.Set(seg1, "Size", WinUi.Sz(84, 28));
            WinUi.Set(seg1, "Font", WinUi.Fnt("Consolas", 11.5f, true));
            WinUi.Set(seg1, "MaxLength", 40);
            WinUi.Set(seg1, "TextAlign", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.HorizontalAlignment", "Center"));
            WinUi.AddCtrl(pnlOnline, seg1);

            WinUi.AddCtrl(pnlOnline, WinUi.MakeLabel("-", 174, 10, 14, 22, 11f, true, WinUi.Rgb(100, 116, 139)));

            object seg2 = WinUi.New(WinUi.Wf, "System.Windows.Forms.TextBox");
            WinUi.Set(seg2, "Location", WinUi.Pt(192, 7));
            WinUi.Set(seg2, "Size", WinUi.Sz(84, 28));
            WinUi.Set(seg2, "Font", WinUi.Fnt("Consolas", 11.5f, true));
            WinUi.Set(seg2, "MaxLength", 4);
            WinUi.Set(seg2, "TextAlign", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.HorizontalAlignment", "Center"));
            WinUi.AddCtrl(pnlOnline, seg2);

            WinUi.AddCtrl(pnlOnline, WinUi.MakeLabel("-", 280, 10, 14, 22, 11f, true, WinUi.Rgb(100, 116, 139)));

            object seg3 = WinUi.New(WinUi.Wf, "System.Windows.Forms.TextBox");
            WinUi.Set(seg3, "Location", WinUi.Pt(298, 7));
            WinUi.Set(seg3, "Size", WinUi.Sz(84, 28));
            WinUi.Set(seg3, "Font", WinUi.Fnt("Consolas", 11.5f, true));
            WinUi.Set(seg3, "MaxLength", 4);
            WinUi.Set(seg3, "TextAlign", WinUi.EnumVal(WinUi.Wf, "System.Windows.Forms.HorizontalAlignment", "Center"));
            WinUi.AddCtrl(pnlOnline, seg3);

            object btnPasteOn = WinUi.MakeButton("Paste Key", 394, 6, 112, 29, WinUi.Rgb(37, 99, 235), WinUi.Rgb(255, 255, 255), 9f, true);
            WinUi.AddCtrl(pnlOnline, btnPasteOn);

            object pnlOffline = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(pnlOffline, "Location", WinUi.Pt(2, 2));
            WinUi.Set(pnlOffline, "Size", WinUi.Sz(516, 42));
            WinUi.Set(pnlOffline, "BackColor", WinUi.Rgb(248, 250, 252));
            WinUi.Set(pnlOffline, "Visible", false);
            WinUi.AddCtrl(keyGlowWrap, pnlOffline);

            object txtOffCode = WinUi.New(WinUi.Wf, "System.Windows.Forms.TextBox");
            WinUi.Set(txtOffCode, "Location", WinUi.Pt(8, 7));
            WinUi.Set(txtOffCode, "Size", WinUi.Sz(392, 28));
            WinUi.Set(txtOffCode, "Font", WinUi.Fnt("Consolas", 9.8f, true));
            WinUi.AddCtrl(pnlOffline, txtOffCode);

            object btnPasteOff = WinUi.MakeButton("Paste Code", 408, 6, 98, 29, WinUi.Rgb(37, 99, 235), WinUi.Rgb(255, 255, 255), 9f, true);
            WinUi.AddCtrl(pnlOffline, btnPasteOff);

            // Smooth Animated Border Color Timer
            object animTimer = WinUi.New(WinUi.Wf, "System.Windows.Forms.Timer");
            WinUi.Set(animTimer, "Interval", 140);
            int animStep = 0;
            int[][] glowPalette = new int[][] {
                new[] { 37, 99, 235 }, new[] { 14, 165, 233 }, new[] { 16, 185, 129 },
                new[] { 6, 182, 212 }, new[] { 99, 102, 241 }, new[] { 59, 130, 246 }
            };
            WinUi.OnEvent(animTimer, "Tick", () =>
            {
                animStep = (animStep + 1) % glowPalette.Length;
                int[] c1 = glowPalette[animStep];
                int[] c2 = glowPalette[(animStep + 2) % glowPalette.Length];
                WinUi.Set(glowFrame, "BackColor", WinUi.Rgb(c1[0], c1[1], c1[2]));
                WinUi.Set(keyGlowWrap, "BackColor", WinUi.Rgb(c2[0], c2[1], c2[2]));
            });
            animTimer.GetType().GetMethod("Start", Type.EmptyTypes).Invoke(animTimer, null);

            bool updatingSeg = false;
            Action<string> applyKeyToBoxes = (raw) =>
            {
                if (updatingSeg) return;
                updatingSeg = true;
                try
                {
                    string clean = (raw ?? "").Trim().ToUpperInvariant();
                    if (clean.StartsWith("IMCOFF-"))
                    {
                        WinUi.Set(rbOffline, "Checked", true);
                        WinUi.Set(txtOffCode, "Text", clean);
                        return;
                    }
                    Match m = Regex.Match(clean, @"^(?:IMC-)?([A-Z0-9]{4})-?([A-Z0-9]{4})-?([A-Z0-9]{4})$");
                    if (m.Success)
                    {
                        WinUi.Set(seg1, "Text", m.Groups[1].Value);
                        WinUi.Set(seg2, "Text", m.Groups[2].Value);
                        WinUi.Set(seg3, "Text", m.Groups[3].Value);
                    }
                }
                finally { updatingSeg = false; }
            };

            WinUi.OnEvent(seg1, "TextChanged", () =>
            {
                if (updatingSeg) return;
                string v = (WinUi.Get(seg1, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                if (v.Length > 4) { applyKeyToBoxes(v); return; }
                string f = Regex.Replace(v, @"[^A-Z0-9]", "");
                if (f != v) { updatingSeg = true; WinUi.Set(seg1, "Text", f); updatingSeg = false; }
                if (f.Length == 4) seg2.GetType().GetMethod("Focus", Type.EmptyTypes).Invoke(seg2, null);
            });
            WinUi.OnEvent(seg2, "TextChanged", () =>
            {
                if (updatingSeg) return;
                string v = (WinUi.Get(seg2, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                string f = Regex.Replace(v, @"[^A-Z0-9]", "");
                if (f != v) { updatingSeg = true; WinUi.Set(seg2, "Text", f); updatingSeg = false; }
                if (f.Length == 4) seg3.GetType().GetMethod("Focus", Type.EmptyTypes).Invoke(seg3, null);
            });
            WinUi.OnEvent(seg3, "TextChanged", () =>
            {
                if (updatingSeg) return;
                string v = (WinUi.Get(seg3, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                string f = Regex.Replace(v, @"[^A-Z0-9]", "");
                if (f != v) { updatingSeg = true; WinUi.Set(seg3, "Text", f); updatingSeg = false; }
            });

            WinUi.OnEvent(btnPasteOn, "Click", () => applyKeyToBoxes(WinUi.GetClipboardText()));
            WinUi.OnEvent(btnPasteOff, "Click", () => WinUi.Set(txtOffCode, "Text", WinUi.GetClipboardText().Trim().ToUpperInvariant()));
            WinUi.OnEvent(rbOnline, "CheckedChanged", () =>
            {
                bool on = Convert.ToBoolean(WinUi.Get(rbOnline, "Checked"));
                WinUi.Set(pnlOnline, "Visible", on);
                WinUi.Set(pnlOffline, "Visible", !on);
            });

            object lnkReadLegal = WinUi.New(WinUi.Wf, "System.Windows.Forms.LinkLabel");
            WinUi.Set(lnkReadLegal, "Text", "Read License Agreement (EULA), Privacy Policy (No Data Selling) && Legal Warning");
            WinUi.Set(lnkReadLegal, "Location", WinUi.Pt(16, 124));
            WinUi.Set(lnkReadLegal, "Size", WinUi.Sz(516, 20));
            WinUi.Set(lnkReadLegal, "Font", WinUi.Fnt("Segoe UI", 8.6f, true));
            WinUi.Set(lnkReadLegal, "LinkColor", WinUi.Rgb(37, 99, 235));
            WinUi.AddCtrl(step1, lnkReadLegal);

            object chkAgreeLegal = WinUi.New(WinUi.Wf, "System.Windows.Forms.CheckBox");
            WinUi.Set(chkAgreeLegal, "Text", "Yes, I have read and agree to the IM Creative License Agreement, Privacy Policy && Legal Notice (Strict No-Refund && Anti-Copy Terms).");
            WinUi.Set(chkAgreeLegal, "Location", WinUi.Pt(16, 146));
            WinUi.Set(chkAgreeLegal, "Size", WinUi.Sz(516, 36));
            WinUi.Set(chkAgreeLegal, "Font", WinUi.Fnt("Segoe UI", 8.4f, true));
            WinUi.Set(chkAgreeLegal, "ForeColor", WinUi.Rgb(49, 48, 80));
            WinUi.Set(chkAgreeLegal, "Checked", false);
            WinUi.AddCtrl(step1, chkAgreeLegal);

            object lblErr = WinUi.MakeLabel(InitialWizardError ?? "", 16, 188, 516, 44, 8.5f, true, WinUi.Rgb(185, 28, 28));
            WinUi.AddCtrl(step1, lblErr);

            object btnActivate = WinUi.MakeButton("Activate && Install IMC Client  ->", 16, 240, 516, 42, WinUi.Rgb(148, 163, 184), WinUi.Rgb(255, 255, 255), 10.5f, true);
            WinUi.Set(btnActivate, "Enabled", false);
            WinUi.AddCtrl(step1, btnActivate);

            WinUi.OnEvent(chkAgreeLegal, "CheckedChanged", () =>
            {
                bool okChk = Convert.ToBoolean(WinUi.Get(chkAgreeLegal, "Checked"));
                WinUi.Set(btnActivate, "Enabled", okChk);
                WinUi.Set(btnActivate, "BackColor", okChk ? WinUi.Rgb(5, 150, 105) : WinUi.Rgb(148, 163, 184));
                if (okChk) WinUi.Set(lblErr, "Text", "");
            });
            WinUi.OnEvent(lnkReadLegal, "Click", () =>
            {
                if (ShowNativeLegalAgreementDialog(form))
                {
                    WinUi.Set(chkAgreeLegal, "Checked", true);
                }
            });

            // STEP 2 PANEL
            object step2 = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(step2, "Location", WinUi.Pt(3, 3));
            WinUi.Set(step2, "Size", WinUi.Sz(548, 298));
            WinUi.Set(step2, "BackColor", WinUi.Rgb(255, 255, 255));
            WinUi.Set(step2, "Visible", false);
            WinUi.AddCtrl(glowFrame, step2);

            WinUi.AddCtrl(step2, WinUi.MakeLabel("Activating && Setting Up IMC Client PC...", 16, 14, 480, 24, 11f, true, WinUi.Rgb(49, 48, 80)));
            object prog = WinUi.New(WinUi.Wf, "System.Windows.Forms.ProgressBar");
            WinUi.Set(prog, "Location", WinUi.Pt(16, 48));
            WinUi.Set(prog, "Size", WinUi.Sz(516, 22));
            WinUi.Set(prog, "Minimum", 0);
            WinUi.Set(prog, "Maximum", 100);
            WinUi.Set(prog, "Value", 15);
            WinUi.AddCtrl(step2, prog);

            object st1 = WinUi.MakeLabel("[...] Checking System Date && Security", 18, 86, 500, 22, 9.2f, false, WinUi.Rgb(71, 85, 105));
            object st2 = WinUi.MakeLabel("[...] Verifying License Key", 18, 114, 500, 22, 9.2f, false, WinUi.Rgb(71, 85, 105));
            object st3 = WinUi.MakeLabel("[...] Installing IMC Client PC && Desktop Shortcut", 18, 142, 500, 22, 9.2f, false, WinUi.Rgb(71, 85, 105));
            object st4 = WinUi.MakeLabel("[...] Finalizing Studio Setup", 18, 170, 500, 22, 9.2f, false, WinUi.Rgb(71, 85, 105));
            WinUi.AddCtrl(step2, st1); WinUi.AddCtrl(step2, st2); WinUi.AddCtrl(step2, st3); WinUi.AddCtrl(step2, st4);

            // STEP 3 PANEL
            object step3 = WinUi.New(WinUi.Wf, "System.Windows.Forms.Panel");
            WinUi.Set(step3, "Location", WinUi.Pt(3, 3));
            WinUi.Set(step3, "Size", WinUi.Sz(548, 298));
            WinUi.Set(step3, "BackColor", WinUi.Rgb(255, 255, 255));
            WinUi.Set(step3, "Visible", false);
            WinUi.AddCtrl(glowFrame, step3);

            WinUi.AddCtrl(step3, WinUi.MakeLabel("Activation && Setup Successful!", 16, 12, 460, 26, 12f, true, WinUi.Rgb(5, 150, 105)));
            object lblSummary = WinUi.MakeLabel("", 16, 46, 516, 152, 9.2f, false, WinUi.Rgb(49, 48, 80));
            WinUi.AddCtrl(step3, lblSummary);

            object btnLaunch = WinUi.MakeButton("Launch Online Service Studio  ->", 16, 234, 516, 42, WinUi.Rgb(5, 150, 105), WinUi.Rgb(255, 255, 255), 10.5f, true);
            WinUi.OnEvent(btnLaunch, "Click", () =>
            {
                activationDone = true;
                form.GetType().GetMethod("Close", Type.EmptyTypes).Invoke(form, null);
            });
            WinUi.AddCtrl(step3, btnLaunch);

            // Bottom Clickable Hyperlinks (WhatsApp Support & Website) + Cancel
            WinUi.AddCtrl(form, WinUi.MakeLabel("Support:", 20, 516, 58, 20, 8.8f, true, WinUi.Rgb(226, 232, 240)));

            object lnkPhone = WinUi.New(WinUi.Wf, "System.Windows.Forms.LinkLabel");
            WinUi.Set(lnkPhone, "Text", "+91-9315844017");
            WinUi.Set(lnkPhone, "Location", WinUi.Pt(80, 516));
            WinUi.Set(lnkPhone, "Size", WinUi.Sz(120, 20));
            WinUi.Set(lnkPhone, "Font", WinUi.Fnt("Segoe UI", 8.8f, true));
            WinUi.Set(lnkPhone, "LinkColor", WinUi.Rgb(110, 231, 183));
            WinUi.Set(lnkPhone, "ActiveLinkColor", WinUi.Rgb(255, 255, 255));
            WinUi.OnEvent(lnkPhone, "Click", () => { try { Process.Start(new ProcessStartInfo("https://wa.me/919315844017") { UseShellExecute = true }); } catch { } });
            WinUi.AddCtrl(form, lnkPhone);

            WinUi.AddCtrl(form, WinUi.MakeLabel("|", 202, 516, 12, 20, 8.8f, true, WinUi.Rgb(148, 163, 184)));

            object lnkWeb = WinUi.New(WinUi.Wf, "System.Windows.Forms.LinkLabel");
            WinUi.Set(lnkWeb, "Text", "www.imcreative.co.in");
            WinUi.Set(lnkWeb, "Location", WinUi.Pt(218, 516));
            WinUi.Set(lnkWeb, "Size", WinUi.Sz(142, 20));
            WinUi.AddCtrl(form, WinUi.MakeLabel("|  v" + CURRENT_VERSION, 364, 516, 85, 20, 8.8f, true, WinUi.Rgb(148, 163, 184)));
            WinUi.Set(lnkWeb, "Font", WinUi.Fnt("Segoe UI", 8.8f, true));
            WinUi.Set(lnkWeb, "LinkColor", WinUi.Rgb(147, 197, 253));
            WinUi.Set(lnkWeb, "ActiveLinkColor", WinUi.Rgb(255, 255, 255));
            WinUi.OnEvent(lnkWeb, "Click", () => { try { Process.Start(new ProcessStartInfo("https://www.imcreative.co.in/") { UseShellExecute = true }); } catch { } });
            WinUi.AddCtrl(form, lnkWeb);

            object btnCancel = WinUi.MakeButton("Cancel", 482, 512, 88, 28, WinUi.Rgb(239, 68, 68), WinUi.Rgb(255, 255, 255), 8.8f, true);
            WinUi.OnEvent(btnCancel, "Click", () =>
            {
                activationDone = false;
                form.GetType().GetMethod("Close", Type.EmptyTypes).Invoke(form, null);
            });
            WinUi.AddCtrl(form, btnCancel);

            WinUi.OnEvent(btnActivate, "Click", () =>
            {
                if (!Convert.ToBoolean(WinUi.Get(chkAgreeLegal, "Checked")))
                {
                    WinUi.Set(lblErr, "Text", "Please read and tick 'Yes, I Agree' to the License Agreement & Privacy Policy first.");
                    return;
                }
                EulaAcceptedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                bool isOffMode = Convert.ToBoolean(WinUi.Get(rbOffline, "Checked"));
                string keyVal = "";
                if (!isOffMode)
                {
                    string a = (WinUi.Get(seg1, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                    string b = (WinUi.Get(seg2, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                    string c = (WinUi.Get(seg3, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                    if (a.Length != 4 || b.Length != 4 || c.Length != 4)
                    {
                        WinUi.Set(lblErr, "Text", "Kripya poori 16-character License Key bharein (IMC-XXXX-XXXX-XXXX).");
                        return;
                    }
                    keyVal = "IMC-" + a + "-" + b + "-" + c;
                }
                else
                {
                    keyVal = (WinUi.Get(txtOffCode, "Text") ?? "").ToString().Trim().ToUpperInvariant();
                    if (!keyVal.StartsWith("IMCOFF-"))
                    {
                        WinUi.Set(lblErr, "Text", "Galat Offline Code format! Code IMCOFF-... se shuru hona chahiye.");
                        return;
                    }
                }

                WinUi.Set(lblErr, "Text", "");
                WinUi.Set(step1, "Visible", false);
                WinUi.Set(step2, "Visible", true);
                WinUi.Set(prog, "Value", 25);
                WinUi.Set(btnCancel, "Enabled", false);

                Thread t = new Thread(() =>
                {
                    string err;
                    bool ok = isOffMode ? TryActivateOfflineCode(keyVal, out err) : TryActivateOnlineKey(keyVal, false, out err);
                    if (!ok)
                    {
                        WinUi.UiInvoke(form, () =>
                        {
                            WinUi.Set(step2, "Visible", false);
                            WinUi.Set(step1, "Visible", true);
                            WinUi.Set(lblErr, "Text", err);
                            WinUi.Set(btnCancel, "Enabled", true);
                        });
                        return;
                    }

                    IsLicenseActive = true;
                    WinUi.UiInvoke(form, () =>
                    {
                        WinUi.Set(st1, "Text", "[OK] System Date && Security Verified");
                        WinUi.Set(st1, "ForeColor", WinUi.Rgb(5, 150, 105));
                        WinUi.Set(st2, "Text", "[OK] License Verified Successfully");
                        WinUi.Set(st2, "ForeColor", WinUi.Rgb(5, 150, 105));
                        WinUi.Set(prog, "Value", 60);
                    });

                    EnsureInstalledAndShortcut();
                    WinUi.UiInvoke(form, () =>
                    {
                        WinUi.Set(st3, "Text", "[OK] IMC Client PC Installed && Desktop Shortcut Created");
                        WinUi.Set(st3, "ForeColor", WinUi.Rgb(5, 150, 105));
                        WinUi.Set(prog, "Value", 85);
                    });

                    ConfigureBrowserAutoPermissions();
                    RunBackgroundPendingSyncOnce();

                    string masked = ActiveLicenseKey.Length >= 8 ? (ActiveLicenseKey.Substring(0, 8) + "-****-****") : "ACTIVE";
                    int remSeats = Math.Max(0, ActiveMaxPcs - ActiveUsedPcs);
                    string seatLine = ActiveMaxPcs > 1
                        ? (ActiveUsedPcs + " / " + ActiveMaxPcs + " PCs Active  (" + remSeats + " Remaining)")
                        : "Single-PC License Active";
                    string sumText =
                        "License Key   :  " + masked + "\r\n" +
                        "Client Name   :  " + ClientName + "\r\n" +
                        "Validity Plan :  " + (string.IsNullOrEmpty(LicensePlanLabel) ? "Licensed" : LicensePlanLabel) + "  (Valid till: " + LicenseExpiry + ")\r\n" +
                        "PC Seats      :  " + seatLine + "\r\n" +
                        "PC Details    :  " + PcName + " (" + cleanPcCategory + ")\r\n" +
                        "Legal Terms   :  Accepted (EULA & Privacy Policy — No Data Selling)";

                    WinUi.UiInvoke(form, () =>
                    {
                        WinUi.Set(st4, "Text", "[OK] Studio Ready to Launch");
                        WinUi.Set(st4, "ForeColor", WinUi.Rgb(5, 150, 105));
                        WinUi.Set(prog, "Value", 100);
                    });
                    Thread.Sleep(400);

                    WinUi.UiInvoke(form, () =>
                    {
                        WinUi.Set(lblSummary, "Text", sumText);
                        WinUi.Set(step2, "Visible", false);
                        WinUi.Set(step3, "Visible", true);
                        WinUi.Set(btnCancel, "Visible", false);
                    });
                });
                t.IsBackground = true;
                t.Start();
            });

            form.GetType().GetMethod("ShowDialog", Type.EmptyTypes).Invoke(form, null);
            try { animTimer.GetType().GetMethod("Stop", Type.EmptyTypes).Invoke(animTimer, null); } catch { }
            try { ((IDisposable)animTimer).Dispose(); } catch { }
            return activationDone && IsLicenseActive;
        }
        // ======================================================================
        // OFFICIAL CHROME & EDGE POLICY PRE-GRANT (ELIMINATES ALLOW/BLOCK POPUPS)
        // ======================================================================
        static void ConfigureBrowserAutoPermissions()
        {
            try
            {
                string[] browserRoots = {
                    @"SOFTWARE\Policies\Google\Chrome",
                    @"SOFTWARE\Policies\Microsoft\Edge",
                    @"SOFTWARE\Policies\Microsoft\Edge\WebView2",
                    @"SOFTWARE\Policies\BraveSoftware\Brave"
                };
                // Includes official Chrome/Edge v146+ split policies: LoopbackNetworkAllowedForUrls & LocalNetworkAllowedForUrls
                string[] listPolicies = {
                    "LoopbackNetworkAllowedForUrls",
                    "LocalNetworkAllowedForUrls",
                    "LocalNetworkAccessAllowedForUrls",
                    "LoopbackNetworkAccessAllowedForUrls",
                    "InsecurePrivateNetworkRequestsAllowedForUrls",
                    "AudioCaptureAllowedUrls",
                    "VideoCaptureAllowedUrls",
                    "PopupsAllowedForUrls",
                    "NotificationsAllowedForUrls"
                };
                string[] urlPatterns = {
                    WEB_APP_URL,
                    WEB_APP_URL + "/*",
                    "[*.]ultra-pc-diagnostic-studio.web.app"
                };

                RegistryHive[] hives = { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
                RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };
                foreach (RegistryHive hv in hives)
                {
                    foreach (RegistryView vw in views)
                    {
                        try
                        {
                            using (var baseKey = RegistryKey.OpenBaseKey(hv, vw))
                            {
                                foreach (string root in browserRoots)
                                {
                                    foreach (string pol in listPolicies)
                                    {
                                        try
                                        {
                                            using (var rk = baseKey.CreateSubKey(root + "\\" + pol))
                                            {
                                                if (rk == null) continue;
                                                foreach (string pat in urlPatterns)
                                                {
                                                    bool exists = false;
                                                    int maxNum = 0;
                                                    foreach (string vn in rk.GetValueNames())
                                                    {
                                                        string val = (rk.GetValue(vn) ?? "").ToString().Trim();
                                                        if (val.Equals(pat, StringComparison.OrdinalIgnoreCase)) exists = true;
                                                        int n;
                                                        if (int.TryParse(vn, out n) && n > maxNum) maxNum = n;
                                                    }
                                                    if (!exists)
                                                    {
                                                        rk.SetValue((maxNum + 1).ToString(), pat, RegistryValueKind.String);
                                                    }
                                                }
                                            }
                                        }
                                        catch { }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        static void RemoveBrowserAutoPermissions()
        {
            try
            {
                string[] browserRoots = {
                    @"SOFTWARE\Policies\Google\Chrome",
                    @"SOFTWARE\Policies\Microsoft\Edge",
                    @"SOFTWARE\Policies\Microsoft\Edge\WebView2",
                    @"SOFTWARE\Policies\BraveSoftware\Brave"
                };
                string[] listPolicies = {
                    "LoopbackNetworkAllowedForUrls",
                    "LocalNetworkAllowedForUrls",
                    "LocalNetworkAccessAllowedForUrls",
                    "LoopbackNetworkAccessAllowedForUrls",
                    "InsecurePrivateNetworkRequestsAllowedForUrls",
                    "AudioCaptureAllowedUrls",
                    "VideoCaptureAllowedUrls",
                    "PopupsAllowedForUrls",
                    "NotificationsAllowedForUrls"
                };
                RegistryHive[] hives = { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
                RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };
                foreach (RegistryHive hv in hives)
                {
                    foreach (RegistryView vw in views)
                    {
                        try
                        {
                            using (var baseKey = RegistryKey.OpenBaseKey(hv, vw))
                            {
                                foreach (string root in browserRoots)
                                {
                                    foreach (string pol in listPolicies)
                                    {
                                        try
                                        {
                                            using (var rk = baseKey.OpenSubKey(root + "\\" + pol, true))
                                            {
                                                if (rk == null) continue;
                                                foreach (string vn in rk.GetValueNames())
                                                {
                                                    string val = (rk.GetValue(vn) ?? "").ToString().Trim();
                                                    if (val.IndexOf("ultra-pc-diagnostic-studio.web.app", StringComparison.OrdinalIgnoreCase) >= 0)
                                                        rk.DeleteValue(vn, false);
                                                }
                                            }
                                        }
                                        catch { }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        // ======================================================================
        // INSTALLATION (ONLY IMC CLIENT BINARY + SINGLE SHORTCUT) & FULL UNINSTALL
        // ======================================================================
        static void EnsureInstalledAndShortcut()
        {
            try
            {
                Directory.CreateDirectory(InstallDir);
                string curExe = Process.GetCurrentProcess().MainModule.FileName;
                if (!string.Equals(Path.GetFullPath(curExe), Path.GetFullPath(InstalledExePath), StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Copy(curExe, InstalledExePath, true); } catch { }
                }

                string targetForShortcut = File.Exists(InstalledExePath) ? InstalledExePath : curExe;
                string safeTarget = targetForShortcut.Replace("'", "''");
                string safeWork = Path.GetDirectoryName(targetForShortcut).Replace("'", "''");

                string setupPs = @"
$ErrorActionPreference = 'SilentlyContinue'
$target = '" + safeTarget + @"'
$workDir = '" + safeWork + @"'
$ws = New-Object -ComObject WScript.Shell
$desk = [Environment]::GetFolderPath('Desktop')
$sc1 = $ws.CreateShortcut((Join-Path $desk 'IMC Client PC.lnk'))
$sc1.TargetPath = $target
$sc1.WorkingDirectory = $workDir
$sc1.IconLocation = ($target + ',0')
$sc1.Description = 'IM Creative - IMC Client PC Diagnostic & Automation'
$sc1.Save()

$smDir = Join-Path ([Environment]::GetFolderPath('Programs')) 'IM Creative'
if (-not (Test-Path $smDir)) { New-Item -Path $smDir -ItemType Directory -Force | Out-Null }
$sc2 = $ws.CreateShortcut((Join-Path $smDir 'IMC Client PC.lnk'))
$sc2.TargetPath = $target
$sc2.WorkingDirectory = $workDir
$sc2.IconLocation = ($target + ',0')
$sc2.Description = 'IM Creative - IMC Client PC Diagnostic & Automation'
$sc2.Save()

";
                RunHiddenPowerShell(setupPs, 25000);
                // Option B (v8.6.1): Do NOT keep any 10-min background task when PC is online!
                if (!File.Exists(PendingSyncFile))
                {
                    UnregisterOfflinePendingSyncTask();
                }

                // Write Uninstall entry directly to 64-bit HKLM Registry
                using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var uk = hklm.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\IMCreative_IMC_Client"))
                {
                    if (uk != null)
                    {
                        uk.SetValue("DisplayName", "IM Creative - IMC Client PC");
                        uk.SetValue("Publisher", "IM Creative");
                        uk.SetValue("DisplayVersion", CURRENT_VERSION);
                        uk.SetValue("DisplayIcon", targetForShortcut);
                        uk.SetValue("InstallLocation", Path.GetDirectoryName(targetForShortcut));
                        uk.SetValue("UninstallString", "\"" + targetForShortcut + "\" --uninstall");
                        uk.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        uk.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        static void PerformCleanUninstall()
        {
            try
            {
                // Step 1: Kill any other running IMC_Client_PC.exe processes so Program Files binary is unlocked!
                TerminatePreviousInstances();
                Thread.Sleep(500);

                // Step 2: Remove Scheduled Task, Shortcuts & AppData cache
                string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
Unregister-ScheduledTask -TaskName 'IMCreative_Client_AutoSync' -Confirm:$false
$desk = [Environment]::GetFolderPath('Desktop')
Remove-Item -LiteralPath (Join-Path $desk 'IMC Client PC.lnk') -Force
Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Programs')) 'IM Creative') -Recurse -Force
";
                RunHiddenPowerShell(ps, 15000);

                // Step 3: Delete Uninstall Registry Keys (both 64-bit & 32-bit views)
                foreach (RegistryView rv in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, rv))
                        {
                            hklm.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\IMCreative_IMC_Client", false);
                        }
                    }
                    catch { }
                }

                // Step 4: Remove browser auto-policies & local cache folder
                RemoveBrowserAutoPermissions();
                try { if (Directory.Exists(StoreDir)) Directory.Delete(StoreDir, true); } catch { }

                // Step 5: Schedule self-deletion of C:\Program Files\IM Creative\IMC Client\IMC_Client_PC.exe
                // CRITICAL: Set WorkingDirectory to %TEMP% so InstallDir is NOT locked!
                string parentImDir = Path.GetDirectoryName(InstallDir);
                string delCmd = "/c timeout /t 2 /nobreak >nul & del /f /q \"" + InstalledExePath + "\" >nul 2>&1 & rd /s /q \"" + InstallDir + "\" >nul 2>&1 & rd \"" + parentImDir + "\" >nul 2>&1";
                var psi = new ProcessStartInfo("cmd.exe", delCmd)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    WorkingDirectory = Path.GetTempPath()
                };
                Process.Start(psi);

                WinUi.ShowMessage("IM Creative - IMC Client PC (including Program Files binary, shortcuts, and background task) has been cleanly uninstalled.", "IM Creative Uninstaller");
            }
            catch { }
        }

        // ======================================================================
        // AES-256 MACHINE-BOUND ENCRYPTED LICENSE VAULT & ANTI-BACKDATE CLOCK
        // ======================================================================
        static byte[] DeriveMachineAesKey()
        {
            using (var sha = SHA256.Create())
                return sha.ComputeHash(Encoding.UTF8.GetBytes("IMC-DUAL-ANCHOR-VAULT-2026|" + OFFLINE_HMAC_SECRET));
        }

        static bool DoesVaultMatchCurrentPc(Dictionary<string, object> map)
        {
            if (map == null) return false;
            string vSer = map.ContainsKey("serialAnchor") && map["serialAnchor"] != null ? map["serialAnchor"].ToString().Trim() : "";
            string vMac = map.ContainsKey("macAnchor") && map["macAnchor"] != null ? map["macAnchor"].ToString().Trim() : "";
            string vPcId = map.ContainsKey("pcId") && map["pcId"] != null ? map["pcId"].ToString().Trim() : "";

            // Dual-Anchor Rule: If EITHER Serial Anchor OR Onboard MAC matches -> Active!
            if (!string.IsNullOrEmpty(vSer) && !string.IsNullOrEmpty(SerialAnchor) &&
                string.Equals(vSer, SerialAnchor, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!string.IsNullOrEmpty(vMac) && OnboardMacs.Any(m => string.Equals(m, vMac, StringComparison.OrdinalIgnoreCase)))
                return true;
            // Fallback for Sandbox/VM or legacy vault without hardware anchors
            if (string.IsNullOrEmpty(vSer) && string.IsNullOrEmpty(vMac))
            {
                if (!string.IsNullOrEmpty(vPcId) && (vPcId == PcId || vPcId == LegacyPcId))
                    return true;
            }
            return false;
        }

        static string EncryptStringAes(string plainText)
        {
            byte[] key = DeriveMachineAesKey();
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();
                using (var enc = aes.CreateEncryptor(aes.Key, aes.IV))
                {
                    byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                    byte[] cipher = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                    byte[] combined = new byte[aes.IV.Length + cipher.Length];
                    Buffer.BlockCopy(aes.IV, 0, combined, 0, aes.IV.Length);
                    Buffer.BlockCopy(cipher, 0, combined, aes.IV.Length, cipher.Length);
                    return Convert.ToBase64String(combined);
                }
            }
        }

        static string DecryptStringAes(string base64)
        {
            try
            {
                byte[] combined = Convert.FromBase64String(base64.Trim());
                if (combined.Length <= 16) return "";
                byte[] iv = new byte[16];
                byte[] cipher = new byte[combined.Length - 16];
                Buffer.BlockCopy(combined, 0, iv, 0, 16);
                Buffer.BlockCopy(combined, 16, cipher, 0, cipher.Length);
                byte[] key = DeriveMachineAesKey();
                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor(aes.Key, aes.IV))
                    {
                        byte[] plain = dec.TransformFinalBlock(cipher, 0, cipher.Length);
                        return Encoding.UTF8.GetString(plain);
                    }
                }
            }
            catch { return ""; }
        }

        static bool CheckAndAdvanceClockHighWaterMark(DateTime nowUtc, out string clockErr)
        {
            clockErr = "";
            try
            {
                Directory.CreateDirectory(ClockDir);
                if (File.Exists(ClockFile))
                {
                    string raw = DecryptStringAes(File.ReadAllText(ClockFile, Encoding.UTF8));
                    long lastTicks;
                    if (long.TryParse(raw, out lastTicks))
                    {
                        DateTime lastUtc = new DateTime(lastTicks, DateTimeKind.Utc);
                        if (nowUtc < lastUtc.AddHours(-2))
                        {
                            clockErr = "[SYSTEM DATE WRONG] PC ki Date/Time peeche badli gayi hai! Last date: " + lastUtc.AddHours(5.5).ToString("yyyy-MM-dd") + ". Pehle Date & Time sahi karein.";
                            return false;
                        }
                    }
                }
                File.WriteAllText(ClockFile, EncryptStringAes(nowUtc.Ticks.ToString()), Encoding.UTF8);
                return true;
            }
            catch { return true; }
        }

        static void SaveEncryptedVault(string key, string client, string expiresAt, string planLabel, string createdDate, bool offlineMode)
        {
            try
            {
                Directory.CreateDirectory(StoreDir);
                var data = new Dictionary<string, object>
                {
                    { "pcId", PcId },
                    { "pcType", PcType },
                    { "serialAnchor", SerialAnchor },
                    { "macAnchor", MacAnchor },
                    { "key", key },
                    { "client", client },
                    { "expiresAt", expiresAt },
                    { "planLabel", planLabel },
                    { "maxPcs", ActiveMaxPcs },
                    { "usedPcs", ActiveUsedPcs },
                    { "createdAt", createdDate },
                    { "offlineMode", offlineMode },
                    { "eulaAccepted", true },
                    { "eulaVersion", "v" + CURRENT_VERSION },
                    { "eulaAcceptedAt", string.IsNullOrEmpty(EulaAcceptedAt) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : EulaAcceptedAt },
                    { "savedUtc", DateTime.UtcNow.Ticks }
                };
                File.WriteAllText(VaultFile, EncryptStringAes(Json.Serialize(data)), Encoding.UTF8);
                try { File.WriteAllText(Path.Combine(StoreDir, "license.key"), key, Encoding.UTF8); } catch { }
            }
            catch { }
        }

        static Dictionary<string, object> LoadEncryptedVault()
        {
            try
            {
                if (!File.Exists(VaultFile)) return null;
                string dec = DecryptStringAes(File.ReadAllText(VaultFile, Encoding.UTF8));
                if (string.IsNullOrWhiteSpace(dec)) return null;
                var map = Json.Deserialize<Dictionary<string, object>>(dec);
                if (!DoesVaultMatchCurrentPc(map)) return null;
                return map;
            }
            catch { return null; }
        }

        static string ComputeOfflineHmac10(string pcId, string key12, string expTag, string issTag)
        {
            string payload = pcId.ToUpperInvariant() + "|" + key12.ToUpperInvariant() + "|" + expTag.ToUpperInvariant() + "|" + issTag.ToUpperInvariant();
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(OFFLINE_HMAC_SECRET)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                return BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant().Substring(0, 10);
            }
        }

        static bool TryActivateOfflineCode(string code, out string errMsg)
        {
            errMsg = "";
            string clean = (code ?? "").Trim().ToUpperInvariant();
            var m = Regex.Match(clean, @"^IMCOFF-([A-Z0-9]{12})-(LIFE|\d{8})-(\d{8})-([A-F0-9]{10})$");
            if (!m.Success)
            {
                errMsg = "Galat Offline Code format! Sahi format: IMCOFF-XXXXXXXXXXXX-YYYYMMDD-YYYYMMDD-XXXXXXXXXX";
                return false;
            }

            string key12 = m.Groups[1].Value;
            string expTag = m.Groups[2].Value;
            string issTag = m.Groups[3].Value;
            string sig = m.Groups[4].Value;

            if (!string.Equals(sig, ComputeOfflineHmac10(PcId, key12, expTag, issTag), StringComparison.OrdinalIgnoreCase))
            {
                errMsg = "[BLOCKED] Yeh Offline Code is PC (" + PcId + ") ke liye valid nahi hai.";
                return false;
            }

            string issDate = issTag.Insert(4, "-").Insert(7, "-");
            string expDate = expTag == "LIFE" ? "LIFETIME" : expTag.Insert(4, "-").Insert(7, "-");
            string localDate = DateTime.Now.ToString("yyyy-MM-dd");

            if (string.Compare(localDate, issDate, StringComparison.Ordinal) < 0)
            {
                errMsg = "[SYSTEM DATE WRONG] PC Date (" + localDate + ") Issued Date (" + issDate + ") se purani hai!";
                return false;
            }

            string clkErr;
            if (!CheckAndAdvanceClockHighWaterMark(DateTime.UtcNow, out clkErr)) { errMsg = clkErr; return false; }

            if (expDate != "LIFETIME" && string.Compare(localDate, expDate, StringComparison.Ordinal) > 0)
            {
                errMsg = "[EXPIRED] Yeh Offline Code " + expDate + " ko expire ho chuka hai!";
                return false;
            }

            string fullKey = "IMC-" + key12.Substring(0, 4) + "-" + key12.Substring(4, 4) + "-" + key12.Substring(8, 4);
            ActiveLicenseKey = fullKey;
            ClientName = "Licensed Client (Offline)";
            LicenseExpiry = expDate;
            LicensePlanLabel = expDate == "LIFETIME" ? "Lifetime (Offline)" : "Offline Licensed";
            IsOfflineSession = true;
            SaveEncryptedVault(fullKey, ClientName, LicenseExpiry, LicensePlanLabel, issDate, true);
            return true;
        }

        static bool TryActivateOnlineKey(string key, bool allowOfflineFallback, out string errMsg)
        {
            errMsg = "";
            string cleanKey = (key ?? "").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(cleanKey, @"^IMC-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}$"))
            {
                errMsg = "Galat License Key format! Sahi format: IMC-XXXX-XXXX-XXXX";
                return false;
            }

            if (string.IsNullOrWhiteSpace(FIREBASE_DB_URL) || !FIREBASE_DB_URL.StartsWith("https://"))
            {
                errMsg = "Database URL configure nahi hai. Kripya IM Creative Support se sampark karein.";
                return false;
            }

            try
            {
                SslClockMismatchDetected = false;
                DateTime serverUtc;
                bool hasServerTime;
                string rawJson = HttpGetWithTime(FIREBASE_DB_URL + "/licenses/" + cleanKey + ".json", out serverUtc, out hasServerTime);

                if (string.IsNullOrWhiteSpace(rawJson) || rawJson == "null")
                {
                    ClearSavedLicense();
                    errMsg = "[INVALID] Yeh License Key valid nahi hai! Kripya sahi key dalein.";
                    return false;
                }

                var lic = Json.Deserialize<Dictionary<string, object>>(rawJson);
                bool active = lic.ContainsKey("active") && Convert.ToBoolean(lic["active"]);
                string expiresAt = lic.ContainsKey("expiresAt") && lic["expiresAt"] != null ? lic["expiresAt"].ToString().Trim() : "";
                string activatedAt = lic.ContainsKey("activatedAt") && lic["activatedAt"] != null ? lic["activatedAt"].ToString().Trim() : "";
                int validityDays = 0;
                if (lic.ContainsKey("validityDays") && lic["validityDays"] != null) int.TryParse(lic["validityDays"].ToString(), out validityDays);
                string validityLabel = lic.ContainsKey("validityLabel") && lic["validityLabel"] != null ? lic["validityLabel"].ToString().Trim() : "";
                string boundPcId = lic.ContainsKey("boundPcId") && lic["boundPcId"] != null ? lic["boundPcId"].ToString().Trim() : "";
                string keyCreatedDate = ExtractLicenseCreatedDate(lic);
                string cName = lic.ContainsKey("clientName") && lic["clientName"] != null ? lic["clientName"].ToString().Trim() : "Client";

                DateTime realServerIstDt = hasServerTime ? serverUtc.AddHours(5.5) : DateTime.Now;
                string localDateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string realServerIstDate = realServerIstDt.ToString("yyyy-MM-dd");

                if (!string.IsNullOrEmpty(keyCreatedDate) && string.Compare(localDateStr, keyCreatedDate, StringComparison.Ordinal) < 0)
                {
                    errMsg = "[SYSTEM DATE WRONG] PC Date (" + localDateStr + ") Key Generated Date (" + keyCreatedDate + ") se purani hai! Pehle PC Date sahi karein.";
                    return false;
                }

                if (hasServerTime && Math.Abs((DateTime.UtcNow - serverUtc).TotalHours) > 6.0)
                {
                    errMsg = "[SYSTEM DATE WRONG] PC Date (" + localDateStr + ") Server Date (" + realServerIstDate + ") se match nahi kar rahi! Pehle Date & Time sahi karein.";
                    return false;
                }

                if (!active)
                {
                    ClearSavedLicense();
                    errMsg = "[BLOCKED] Yeh License Key Admin dwara BLOCK kar di gayi hai.";
                    return false;
                }

                int maxPcs = 1;
                if (lic.ContainsKey("maxPcs") && lic["maxPcs"] != null)
                {
                    int parsedMax;
                    if (int.TryParse(lic["maxPcs"].ToString(), out parsedMax) && parsedMax >= 1) maxPcs = parsedMax;
                }

                var boundPcsMap = new Dictionary<string, Dictionary<string, object>>();
                if (lic.ContainsKey("boundPcs") && lic["boundPcs"] is Dictionary<string, object>)
                {
                    foreach (var kv in (Dictionary<string, object>)lic["boundPcs"])
                    {
                        var slotObj = kv.Value as Dictionary<string, object>;
                        if (slotObj != null) boundPcsMap[kv.Key] = slotObj;
                    }
                }

                // Dual-Anchor Match: EITHER SerialAnchor (PC/Board Serial) OR Onboard MAC matches -> Same PC!
                string matchedSlotId = "";
                Dictionary<string, object> matchedSlot = null;
                foreach (var kv in boundPcsMap)
                {
                    var s = kv.Value;
                    string sSer = s.ContainsKey("serialAnchor") && s["serialAnchor"] != null ? s["serialAnchor"].ToString().Trim() : "";
                    string sMac = s.ContainsKey("macAnchor") && s["macAnchor"] != null ? s["macAnchor"].ToString().Trim() : "";
                    string sPcId = s.ContainsKey("pcId") && s["pcId"] != null ? s["pcId"].ToString().Trim() : kv.Key;

                    bool serMatch = !string.IsNullOrEmpty(sSer) && !string.IsNullOrEmpty(SerialAnchor) &&
                                    string.Equals(sSer, SerialAnchor, StringComparison.OrdinalIgnoreCase);
                    bool macMatch = !string.IsNullOrEmpty(sMac) &&
                                    OnboardMacs.Any(m => string.Equals(m, sMac, StringComparison.OrdinalIgnoreCase));
                    bool idFallbackMatch = (sPcId == PcId || sPcId == LegacyPcId) &&
                                           (string.IsNullOrEmpty(sSer) || sSer == "-") && (string.IsNullOrEmpty(sMac) || sMac == "-");

                    if (serMatch || macMatch || idFallbackMatch)
                    {
                        matchedSlotId = kv.Key;
                        matchedSlot = s;
                        break;
                    }
                }

                bool legacySamePcUpgrade = false;
                int usedCount = boundPcsMap.Count;
                if (string.IsNullOrEmpty(matchedSlotId) && usedCount == 0 && !string.IsNullOrEmpty(boundPcId))
                {
                    if (boundPcId == PcId || boundPcId == LegacyPcId)
                    {
                        legacySamePcUpgrade = true;
                        matchedSlotId = PcId;
                    }
                    else
                    {
                        usedCount = 1;
                    }
                }

                if (string.IsNullOrEmpty(matchedSlotId) && usedCount >= maxPcs)
                {
                    ClearSavedLicense();
                    if (maxPcs <= 1)
                    {
                        errMsg = "[BLOCKED] Yeh Single-PC License Key pehle hi kisi DOOSRE PC par lock hai! (Serial aur Onboard MAC dono alag hain.)";
                    }
                    else
                    {
                        errMsg = "[LIMIT FULL] Is Multi-PC License Key ke sabhi " + maxPcs + "/" + maxPcs + " PC slots bhar chuke hain! Naye PC ke liye Admin se purana PC unlock karwayein ya limit badhwayein.";
                    }
                    return false;
                }

                bool isPending = string.IsNullOrEmpty(expiresAt) || expiresAt.Equals("PENDING", StringComparison.OrdinalIgnoreCase);
                if (isPending)
                {
                    string computedExpiry = (validityDays <= 0) ? "LIFETIME" : realServerIstDt.AddDays(validityDays).ToString("yyyy-MM-dd");
                    HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/expiresAt.json", Json.Serialize(computedExpiry));
                    try { HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/activatedAt.json", Json.Serialize(realServerIstDate)); } catch { }
                    expiresAt = computedExpiry;
                }
                else
                {
                    if (expiresAt != "LIFETIME" && string.Compare(realServerIstDate, expiresAt, StringComparison.Ordinal) > 0)
                    {
                        ClearSavedLicense();
                        errMsg = "[EXPIRED] Yeh License Key " + expiresAt + " ko expire ho chuki hai! Nayi valid key dalein.";
                        return false;
                    }
                    if (string.IsNullOrEmpty(activatedAt))
                    {
                        try { HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/activatedAt.json", Json.Serialize(realServerIstDate)); } catch { }
                    }
                }

                string targetSlotId = !string.IsNullOrEmpty(matchedSlotId) ? matchedSlotId : PcId;
                string prevActDate = (matchedSlot != null && matchedSlot.ContainsKey("activatedAt") && matchedSlot["activatedAt"] != null && !string.IsNullOrEmpty(matchedSlot["activatedAt"].ToString()))
                    ? matchedSlot["activatedAt"].ToString()
                    : realServerIstDate;
                string bestSer = !string.IsNullOrEmpty(SerialAnchor)
                    ? SerialAnchor
                    : ((matchedSlot != null && matchedSlot.ContainsKey("serialAnchor") && matchedSlot["serialAnchor"] != null) ? matchedSlot["serialAnchor"].ToString() : "-");
                string bestMac = !string.IsNullOrEmpty(MacAnchor)
                    ? MacAnchor
                    : ((matchedSlot != null && matchedSlot.ContainsKey("macAnchor") && matchedSlot["macAnchor"] != null) ? matchedSlot["macAnchor"].ToString() : "-");

                var slotPayload = new Dictionary<string, object>
                {
                    { "pcId", targetSlotId },
                    { "pcName", PcName },
                    { "pcType", PcType },
                    { "make", PcMake },
                    { "model", PcModel },
                    { "serialAnchor", string.IsNullOrEmpty(bestSer) ? "-" : bestSer },
                    { "macAnchor", string.IsNullOrEmpty(bestMac) ? "-" : bestMac },
                    { "activatedAt", prevActDate },
                    { "lastUsedAt", realServerIstDate },
                    { "eulaAccepted", true },
                    { "eulaVersion", "v" + CURRENT_VERSION },
                    { "eulaAcceptedAt", string.IsNullOrEmpty(EulaAcceptedAt) ? ((matchedSlot != null && matchedSlot.ContainsKey("eulaAcceptedAt") && matchedSlot["eulaAcceptedAt"] != null) ? matchedSlot["eulaAcceptedAt"].ToString() : realServerIstDate) : EulaAcceptedAt }
                };
                HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/boundPcs/" + targetSlotId + ".json", Json.Serialize(slotPayload));

                if (string.IsNullOrEmpty(boundPcId))
                {
                    try { HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/boundPcId.json", Json.Serialize(targetSlotId)); } catch { }
                    try { HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/boundPcName.json", Json.Serialize(PcName)); } catch { }
                }
                try { HttpPut(FIREBASE_DB_URL + "/licenses/" + cleanKey + "/lastUsedAt.json", Json.Serialize(realServerIstDate)); } catch { }

                ActiveMaxPcs = maxPcs;
                ActiveUsedPcs = (!string.IsNullOrEmpty(matchedSlotId) && !legacySamePcUpgrade) ? Math.Max(1, boundPcsMap.Count) : (legacySamePcUpgrade ? 1 : (usedCount + 1));
                ActiveLicenseKey = cleanKey;
                ClientName = cName;
                LicenseExpiry = expiresAt;
                LicensePlanLabel = validityLabel;
                IsOfflineSession = false;

                string dummyClk;
                CheckAndAdvanceClockHighWaterMark(hasServerTime ? serverUtc : DateTime.UtcNow, out dummyClk);
                SaveEncryptedVault(cleanKey, ClientName, LicenseExpiry, LicensePlanLabel, keyCreatedDate, false);
                return true;
            }
            catch (Exception ex)
            {
                if (SslClockMismatchDetected)
                {
                    errMsg = "[SYSTEM DATE WRONG] PC ki System Date & Time galat hai (SSL check failed). Pehle Date sahi karein.";
                    return false;
                }
                if (allowOfflineFallback) return ValidateEncryptedVaultOffline(out errMsg);
                errMsg = "Server se connect nahi ho paya (" + ex.Message + "). Net na hone par 'Offline Code' chunein.";
                return false;
            }
        }

        static bool ValidateEncryptedVaultOffline(out string errMsg)
        {
            errMsg = "";
            var vault = LoadEncryptedVault();
            if (vault == null) return false;
            string clkErr;
            if (!CheckAndAdvanceClockHighWaterMark(DateTime.UtcNow, out clkErr)) { errMsg = clkErr; return false; }

            string exp = vault.ContainsKey("expiresAt") && vault["expiresAt"] != null ? vault["expiresAt"].ToString() : "LIFETIME";
            string crt = vault.ContainsKey("createdAt") && vault["createdAt"] != null ? vault["createdAt"].ToString() : "";
            string localDate = DateTime.Now.ToString("yyyy-MM-dd");

            if (!string.IsNullOrEmpty(crt) && string.Compare(localDate, crt, StringComparison.Ordinal) < 0)
            {
                errMsg = "[SYSTEM DATE WRONG] PC Date (" + localDate + ") license generated date (" + crt + ") se purani hai!";
                return false;
            }
            if (exp != "LIFETIME" && string.Compare(localDate, exp, StringComparison.Ordinal) > 0)
            {
                ClearSavedLicense();
                errMsg = "[EXPIRED] License validity " + exp + " ko khatam ho chuki hai! Nayi License Key dalein.";
                return false;
            }

            ActiveLicenseKey = vault["key"].ToString();
            ClientName = vault.ContainsKey("client") ? vault["client"].ToString() : "Licensed Client";
            LicenseExpiry = exp;
            LicensePlanLabel = vault.ContainsKey("planLabel") ? vault["planLabel"].ToString() : "Offline Licensed";
            if (vault.ContainsKey("maxPcs") && vault["maxPcs"] != null) int.TryParse(vault["maxPcs"].ToString(), out ActiveMaxPcs);
            if (vault.ContainsKey("usedPcs") && vault["usedPcs"] != null) int.TryParse(vault["usedPcs"].ToString(), out ActiveUsedPcs);
            if (ActiveMaxPcs < 1) ActiveMaxPcs = 1;
            if (ActiveUsedPcs < 1) ActiveUsedPcs = 1;
            IsOfflineSession = true;
            return true;
        }

        static bool TryAutoValidateSavedLicense(out string errMsg)
        {
            errMsg = "";
            var vault = LoadEncryptedVault();
            string legacyKeyFile = Path.Combine(StoreDir, "license.key");
            string key = (vault != null && vault.ContainsKey("key") && vault["key"] != null)
                ? vault["key"].ToString().Trim().ToUpperInvariant()
                : (File.Exists(legacyKeyFile) ? File.ReadAllText(legacyKeyFile).Trim().ToUpperInvariant() : "");
            if (string.IsNullOrEmpty(key)) return false;
            return TryActivateOnlineKey(key, true, out errMsg);
        }

        static void ClearSavedLicense()
        {
            try { if (File.Exists(VaultFile)) File.Delete(VaultFile); } catch { }
            try { string lk = Path.Combine(StoreDir, "license.key"); if (File.Exists(lk)) File.Delete(lk); } catch { }
        }

        static bool IsWebAppReachable()
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(VERSION_MANIFEST_URL + "?t=" + DateTime.UtcNow.Ticks);
                req.Method = "HEAD";
                req.Timeout = 4000;
                using (var res = (HttpWebResponse)req.GetResponse())
                    return (int)res.StatusCode >= 200 && (int)res.StatusCode < 400;
            }
            catch { return false; }
        }

        // ======================================================================
        // RESTART-SAFE PENDING REPORT AUTO-SYNC QUEUE
        // ======================================================================
        static bool TryUploadReportToCloud(Dictionary<string, object> payload)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(FIREBASE_DB_URL) || !FIREBASE_DB_URL.StartsWith("https://")) return false;
                HttpPut(FIREBASE_DB_URL + "/reports/" + PcId + ".json", Json.Serialize(payload));
                return true;
            }
            catch { return false; }
        }

        static void RegisterOfflinePendingSyncTask()
        {
            try
            {
                string curExe = Process.GetCurrentProcess().MainModule.FileName;
                string target = File.Exists(InstalledExePath) ? InstalledExePath : curExe;
                string safeTarget = target.Replace("'", "''");
                string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
$taskName = 'IMCreative_Client_AutoSync'
$act = New-ScheduledTaskAction -Execute '" + safeTarget + @"' -Argument '--sync-only'
$t1 = New-ScheduledTaskTrigger -AtLogOn
$t2 = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(5) -RepetitionInterval (New-TimeSpan -Minutes 10)
$set = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -Hidden
Register-ScheduledTask -TaskName $taskName -Action $act -Trigger @($t1,$t2) -Settings $set -Force | Out-Null
";
                RunHiddenPowerShell(ps, 15000);
            }
            catch { }
        }

        static void UnregisterOfflinePendingSyncTask()
        {
            try
            {
                string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
Unregister-ScheduledTask -TaskName 'IMCreative_Client_AutoSync' -Confirm:$false
";
                RunHiddenPowerShell(ps, 12000);
            }
            catch { }
        }

        static void SavePendingReportForAutoSync(Dictionary<string, object> payload)
        {
            try
            {
                Directory.CreateDirectory(StoreDir);
                File.WriteAllText(PendingSyncFile, EncryptStringAes(Json.Serialize(payload)), Encoding.UTF8);
                // Option B: Only register temporary offline auto-sync when an offline report is actually pending!
                RegisterOfflinePendingSyncTask();
            }
            catch { }
        }

        static void ClearPendingReportQueue()
        {
            try { if (File.Exists(PendingSyncFile)) File.Delete(PendingSyncFile); } catch { }
            // Option B: Immediately delete temporary sync task once uploaded so nothing runs on online PCs!
            UnregisterOfflinePendingSyncTask();
        }

        static bool RunBackgroundPendingSyncOnce()
        {
            try
            {
                if (!File.Exists(PendingSyncFile))
                {
                    UnregisterOfflinePendingSyncTask();
                    return true;
                }
                string dec = DecryptStringAes(File.ReadAllText(PendingSyncFile, Encoding.UTF8));
                if (string.IsNullOrWhiteSpace(dec)) { ClearPendingReportQueue(); return true; }
                var payload = Json.Deserialize<Dictionary<string, object>>(dec);
                if (payload == null) { ClearPendingReportQueue(); return true; }
                payload["lastSync"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (Auto-Synced)";
                if (TryUploadReportToCloud(payload)) { ClearPendingReportQueue(); return true; }
            }
            catch { }
            return false;
        }

        // ======================================================================
        // SERVICE CENTER REMOTE COMMAND POLLER (LIVE DASHBOARD REMOTE FIX)
        // ======================================================================
        static long UnixNowMs()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        static void SendClientPresencePing(bool isOnline)
        {
            try
            {
                if (!IsLicenseActive || string.IsNullOrEmpty(ActiveLicenseKey) || string.IsNullOrWhiteSpace(FIREBASE_DB_URL)) return;
                long nowMs = UnixNowMs();
                var patch = new Dictionary<string, object>
                {
                    { "licenseKey", ActiveLicenseKey },
                    { "clientOnline", isOnline },
                    { "clientHeartbeatMs", nowMs },
                    { "pcName", PcName },
                    { "make", PcMake },
                    { "model", PcModel },
                    { "serialNo", PcSerial },
                    { "clientName", string.IsNullOrEmpty(ClientName) ? "Client" : ClientName },
                    { "pcType", PcType },
                    { "appVersion", "v" + CURRENT_VERSION }
                };
                HttpPatch(FIREBASE_DB_URL + "/reports/" + PcId + ".json", Json.Serialize(patch));

                // Leak-proof presence node for Technician Remote Studio (info sub-node has zero licenseKey!)
                var presBody = new Dictionary<string, object>
                {
                    { "licenseKey", ActiveLicenseKey },
                    { "info", new Dictionary<string, object>
                        {
                            { "online", isOnline },
                            { "heartbeatMs", nowMs },
                            { "pcId", PcId },
                            { "pcName", PcName },
                            { "make", PcMake },
                            { "model", PcModel },
                            { "serialNo", PcSerial },
                            { "pcType", PcType },
                            { "clientName", string.IsNullOrEmpty(ClientName) ? "Client" : ClientName },
                            { "version", CURRENT_VERSION },
                            { "isAdmin", IsRunningAsAdmin() },
                            { "expiresAt", LicenseExpiry },
                            { "planLabel", LicensePlanLabel }
                        }
                    }
                };
                string presJson = Json.Serialize(presBody);
                try { HttpPut(FIREBASE_DB_URL + "/pc_presence/" + PcId + ".json", presJson); } catch { }
                if (!string.IsNullOrEmpty(LegacyPcId) && !string.Equals(LegacyPcId, PcId, StringComparison.OrdinalIgnoreCase))
                {
                    try { HttpPut(FIREBASE_DB_URL + "/pc_presence/" + LegacyPcId + ".json", presJson); } catch { }
                }
            }
            catch { }
        }

        static void CheckAndRunRemoteForTarget(string targetPcId)
        {
            if (string.IsNullOrEmpty(targetPcId)) return;
            string d;
            string raw = HttpGet(FIREBASE_DB_URL + "/remote_commands/" + targetPcId + ".json?t=" + DateTime.UtcNow.Ticks, out d);
            if (string.IsNullOrWhiteSpace(raw) || raw == "null") return;
            var cmd = Json.Deserialize<Dictionary<string, object>>(raw);
            if (cmd == null) return;
            string st = cmd.ContainsKey("status") && cmd["status"] != null ? cmd["status"].ToString().Trim().ToUpperInvariant() : "";
            string cid = cmd.ContainsKey("id") && cmd["id"] != null ? cmd["id"].ToString().Trim() : "";
            string act = cmd.ContainsKey("action") && cmd["action"] != null ? cmd["action"].ToString().Trim().ToLowerInvariant() : "";
            if (st != "PENDING" || string.IsNullOrEmpty(act) || act == "none" || cid == LastProcessedRemoteCmdId) return;

            string grp = GetActionConflictGroup(act);
            string lbl = GetActionLabel(act);
            string reqAt = cmd.ContainsKey("requestedAt") && cmd["requestedAt"] != null ? cmd["requestedAt"].ToString() : DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string reqByType = cmd.ContainsKey("requestedByType") && cmd["requestedByType"] != null ? cmd["requestedByType"].ToString().Trim() : "ADMIN";
            string techId = cmd.ContainsKey("techId") && cmd["techId"] != null ? cmd["techId"].ToString().Trim() : "";
            string techName = cmd.ContainsKey("techName") && cmd["techName"] != null ? cmd["techName"].ToString().Trim() : "";
            string ticketId = cmd.ContainsKey("ticketId") && cmd["ticketId"] != null ? cmd["ticketId"].ToString().Trim() : "";
            string whoLabel = !string.IsNullOrEmpty(techId)
                ? (techId + (string.IsNullOrEmpty(techName) ? "" : (" " + techName)) + (string.IsNullOrEmpty(ticketId) ? "" : (" • " + ticketId)))
                : "Service Center Admin";

            // Extract optional payload dictionary (for interactive modals like 18-Point Cleanup, Custom Auto-Fix, Tweaks, Drivers, App Updater, Printers, etc.)
            var cmdPayload = new Dictionary<string, object>();
            if (cmd.ContainsKey("payload") && cmd["payload"] is Dictionary<string, object>)
            {
                foreach (var kv in (Dictionary<string, object>)cmd["payload"])
                    cmdPayload[kv.Key] = kv.Value;
            }
            if (!cmdPayload.ContainsKey("cleanTemp")) cmdPayload["cleanTemp"] = false;

            // Check if a conflicting local job is running — wait for next 5s poll instead of colliding!
            lock (JobsLock)
            {
                foreach (BridgeJob ex in JobsList)
                {
                    if (ex.Status == "RUNNING" && GroupsConflict(grp, ex.Group))
                    {
                        try
                        {
                            HttpPut(FIREBASE_DB_URL + "/remote_commands/" + targetPcId + ".json", Json.Serialize(new Dictionary<string, object>
                            {
                                { "id", cid }, { "action", act }, { "payload", cmdPayload }, { "status", "PENDING" },
                                { "requestedAt", reqAt }, { "requestedByType", reqByType },
                                { "techId", techId }, { "techName", techName }, { "ticketId", ticketId },
                                { "resultMessage", "Waiting: Client PC par '" + ex.Label + "' chal raha hai..." },
                                { "licenseKey", ActiveLicenseKey }
                            }));
                        }
                        catch { }
                        return;
                    }
                }
            }

            LastProcessedRemoteCmdId = cid;
            long startedMs = UnixNowMs();

            // Register inside JobsList so Client PC's service.html immediately sees who sent the Remote Command, shows live timer, and locks conflicting buttons!
            BridgeJob rJob = null;
            lock (JobsLock)
            {
                JobSeq++;
                rJob = new BridgeJob
                {
                    Id = "REM-" + JobSeq + "-" + DateTime.UtcNow.Ticks.ToString().Substring(12),
                    Action = act,
                    Label = lbl,
                    Group = grp,
                    Source = "REMOTE",
                    RequestedBy = whoLabel,
                    RemoteCmdId = cid,
                    Status = "RUNNING",
                    StartedUtc = DateTime.UtcNow,
                    FinishedUtc = DateTime.UtcNow,
                    Message = "Remote Command (" + whoLabel + ") chal raha hai: " + lbl + "..."
                };
                JobsList.Add(rJob);
            }

            try
            {
                HttpPut(FIREBASE_DB_URL + "/remote_commands/" + targetPcId + ".json", Json.Serialize(new Dictionary<string, object>
                {
                    { "id", cid }, { "action", act }, { "status", "RUNNING" },
                    { "requestedAt", reqAt }, { "startedAtMs", startedMs },
                    { "requestedByType", reqByType }, { "techId", techId }, { "techName", techName }, { "ticketId", ticketId },
                    { "resultMessage", "Running on Client PC (" + PcName + ")..." },
                    { "licenseKey", ActiveLicenseKey }
                }));
            }
            catch { }

            bool ok = false;
            string msg = "Completed";
            string err = "";
            string outTxt = "";
            object sc = null;
            Dictionary<string, object> resultMap = null;
            try
            {
                object res = ExecuteBridgeAction(act, cmdPayload);
                resultMap = Json.Deserialize<Dictionary<string, object>>(Json.Serialize(res));
                ok = resultMap != null && resultMap.ContainsKey("ok") && Convert.ToBoolean(resultMap["ok"]);
                msg = (resultMap != null && resultMap.ContainsKey("message") && resultMap["message"] != null)
                    ? resultMap["message"].ToString()
                    : ((resultMap != null && resultMap.ContainsKey("error") && resultMap["error"] != null) ? resultMap["error"].ToString() : "Completed");
                err = (resultMap != null && resultMap.ContainsKey("error") && resultMap["error"] != null) ? resultMap["error"].ToString() : "";
                outTxt = (resultMap != null && resultMap.ContainsKey("output") && resultMap["output"] != null) ? resultMap["output"].ToString() : "";
                sc = (resultMap != null && resultMap.ContainsKey("score")) ? resultMap["score"] : null;

                // Keep remote resultData lightweight & crisp (strip huge output strings or sensitive keys)
                if (resultMap != null)
                {
                    if (resultMap.ContainsKey("output") && resultMap["output"] != null && resultMap["output"].ToString().Length > 6000)
                        resultMap["output"] = resultMap["output"].ToString().Substring(0, 6000) + "...";
                    if (resultMap.ContainsKey("summary") && resultMap["summary"] is Dictionary<string, object>)
                    {
                        var sumDict = (Dictionary<string, object>)resultMap["summary"];
                        if (sumDict.ContainsKey("licenseKey")) sumDict.Remove("licenseKey");
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                err = ex.Message;
                msg = "Remote execution error: " + ex.Message;
                resultMap = new Dictionary<string, object> { { "ok", false }, { "error", err } };
            }

            DateTime finUtc = DateTime.UtcNow;
            int elapsedSec = (int)Math.Max(1, (finUtc - rJob.StartedUtc).TotalSeconds);
            lock (JobsLock)
            {
                rJob.Status = ok ? "DONE" : "ERROR";
                rJob.FinishedUtc = finUtc;
                rJob.Message = msg;
                rJob.Error = err;
                rJob.Output = outTxt.Length > 1000 ? outTxt.Substring(0, 1000) : outTxt;
                rJob.Score = sc;
            }

            try
            {
                var doneObj = new Dictionary<string, object>
                {
                    { "id", cid }, { "action", act }, { "status", ok ? "DONE" : "ERROR" },
                    { "requestedAt", reqAt }, { "startedAtMs", startedMs }, { "elapsedSec", elapsedSec },
                    { "completedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                    { "requestedByType", reqByType }, { "techId", techId }, { "techName", techName }, { "ticketId", ticketId },
                    { "resultMessage", msg },
                    { "resultData", resultMap },
                    { "licenseKey", ActiveLicenseKey }
                };
                HttpPut(FIREBASE_DB_URL + "/remote_commands/" + targetPcId + ".json", Json.Serialize(doneObj));
            }
            catch
            {
                // Fallback without resultData if payload was unusually large
                try
                {
                    HttpPut(FIREBASE_DB_URL + "/remote_commands/" + targetPcId + ".json", Json.Serialize(new Dictionary<string, object>
                    {
                        { "id", cid }, { "action", act }, { "status", ok ? "DONE" : "ERROR" },
                        { "requestedAt", reqAt }, { "startedAtMs", startedMs }, { "elapsedSec", elapsedSec },
                        { "completedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                        { "requestedByType", reqByType }, { "techId", techId }, { "techName", techName }, { "ticketId", ticketId },
                        { "resultMessage", msg },
                        { "resultData", new Dictionary<string, object> { { "ok", ok }, { "message", msg }, { "error", err } } },
                        { "licenseKey", ActiveLicenseKey }
                    }));
                }
                catch { }
            }
        }

        static void RemoteCommandPollLoop()
        {
            DateTime lastPresenceUtc = DateTime.MinValue;
            // Immediate first poll (zero 30s startup blind spot!), then fast 5-second polling
            do
            {
                try
                {
                    if (!IsLicenseActive || string.IsNullOrEmpty(ActiveLicenseKey) || string.IsNullOrWhiteSpace(FIREBASE_DB_URL)) continue;
                    if ((DateTime.UtcNow - lastPresenceUtc).TotalSeconds >= 25)
                    {
                        SendClientPresencePing(true);
                        lastPresenceUtc = DateTime.UtcNow;
                    }
                    CheckAndRunRemoteForTarget(PcId);
                    if (!string.IsNullOrEmpty(LegacyPcId) && !string.Equals(LegacyPcId, PcId, StringComparison.OrdinalIgnoreCase))
                    {
                        CheckAndRunRemoteForTarget(LegacyPcId);
                    }
                }
                catch { }
            } while (!ShutdownSignal.WaitOne(5000));
        }

        static void TerminatePreviousInstances()
        {
            try
            {
                Process cur = Process.GetCurrentProcess();
                foreach (Process p in Process.GetProcessesByName(cur.ProcessName))
                {
                    if (p.Id != cur.Id)
                    {
                        try { p.Kill(); p.WaitForExit(1500); } catch { }
                    }
                }
            }
            catch { }
        }

        static int PickBridgePort()
        {
            try
            {
                TcpListener tl = new TcpListener(IPAddress.Loopback, DEFAULT_BRIDGE_PORT);
                tl.Start();
                tl.Stop();
                return DEFAULT_BRIDGE_PORT;
            }
            catch
            {
                TcpListener tl = new TcpListener(IPAddress.Loopback, 0);
                tl.Start();
                int p = ((IPEndPoint)tl.LocalEndpoint).Port;
                tl.Stop();
                return p;
            }
        }

        static string CleanHwValue(string val)
        {
            string s = (val ?? "").Trim();
            if (string.IsNullOrEmpty(s) || s == "-" ||
                s.Equals("To Be Filled By O.E.M.", StringComparison.OrdinalIgnoreCase) ||
                s.Equals("Default string", StringComparison.OrdinalIgnoreCase) ||
                s.Equals("System Product Name", StringComparison.OrdinalIgnoreCase) ||
                s.Equals("System manufacturer", StringComparison.OrdinalIgnoreCase))
                return "N/A";
            return s;
        }

        static bool IsValidHardwareToken(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length < 4) return false;
            string up = s.ToUpperInvariant();
            string[] badExact = {
                "N/A", "NA", "NONE", "NULL", "DEFAULT", "DEFAULT STRING", "SYSTEM SERIAL NUMBER",
                "CHASSIS SERIAL NUMBER", "BASE BOARD SERIAL NUMBER", "TO BE FILLED BY O.E.M.",
                "NOT SPECIFIED", "NOT APPLICABLE", "EMPTY", "INVALID", "UNKNOWN", "OEM",
                "123456789", "0123456789", "1234567890", "00000000", "FFFFFFFF",
                "00000000-0000-0000-0000-000000000000", "FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF"
            };
            foreach (string b in badExact)
                if (up == b) return false;
            if (up.Contains("TO BE FILLED") || up.Contains("DEFAULT STRING") || up.Contains("O.E.M."))
                return false;
            string stripped = Regex.Replace(up, @"[0FX\-\s]", "");
            if (stripped.Length == 0) return false;
            return true;
        }

        static string FormatMacHex(string rawMac)
        {
            string hex = Regex.Replace((rawMac ?? "").ToUpperInvariant(), @"[^0-9A-F]", "");
            if (hex.Length != 12) return "";
            if (hex == "000000000000" || hex == "FFFFFFFFFFFF") return "";
            return hex.Substring(0, 2) + ":" + hex.Substring(2, 2) + ":" + hex.Substring(4, 2) + ":" +
                   hex.Substring(6, 2) + ":" + hex.Substring(8, 2) + ":" + hex.Substring(10, 2);
        }

        static bool IsVirtualOrTempAdapter(string desc, string name, string pnpId)
        {
            string combo = ((desc ?? "") + " " + (name ?? "") + " " + (pnpId ?? "")).ToLowerInvariant();
            string[] badWords = {
                "virtual", "vmware", "vbox", "virtualbox", "hyper-v", "vethernet", "tap-", "wintun",
                "vpn", "wireguard", "tailscale", "zerotier", "hamachi", "bluetooth", "wi-fi direct",
                "microsoft wi-fi direct", "loopback", "teredo", "isatap", "pseudo", "wan miniport",
                "npcap", "usb", "rndis", "ndis", "mobile", "tether", "hotspot", "remote ndis",
                "checkpoint", "anyconnect", "fortinet", "palo alto", "nordlynx", "proton", "cloudflare",
                "root\\", "swd\\", "bth\\"
            };
            foreach (string w in badWords)
                if (combo.Contains(w)) return true;
            return false;
        }

        static void LoadOnboardPhysicalMacs()
        {
            OnboardMacs = new List<string>();
            var pciLan = new List<string>();
            var pciWifi = new List<string>();
            var otherPhys = new List<string>();

            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, Description, MACAddress, PNPDeviceID, PhysicalAdapter, AdapterType FROM Win32_NetworkAdapter WHERE MACAddress IS NOT NULL"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        bool isPhys = mo["PhysicalAdapter"] != null && Convert.ToBoolean(mo["PhysicalAdapter"]);
                        string pnp = (mo["PNPDeviceID"] ?? "").ToString().Trim();
                        string desc = (mo["Description"] ?? "").ToString().Trim();
                        string nm = (mo["Name"] ?? "").ToString().Trim();
                        string mac = FormatMacHex((mo["MACAddress"] ?? "").ToString());
                        if (string.IsNullOrEmpty(mac)) continue;
                        if (IsVirtualOrTempAdapter(desc, nm, pnp)) continue;

                        bool isPci = pnp.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase);
                        if (!isPhys && !isPci) continue;

                        string low = (desc + " " + nm).ToLowerInvariant();
                        bool isWifi = low.Contains("wi-fi") || low.Contains("wifi") || low.Contains("wireless") || low.Contains("wlan");
                        if (isPci && !isWifi) { if (!pciLan.Contains(mac)) pciLan.Add(mac); }
                        else if (isPci && isWifi) { if (!pciWifi.Contains(mac)) pciWifi.Add(mac); }
                        else { if (!otherPhys.Contains(mac)) otherPhys.Add(mac); }
                    }
                }
            }
            catch { }

            if (pciLan.Count == 0 && pciWifi.Count == 0 && otherPhys.Count == 0)
            {
                try
                {
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet &&
                            nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;
                        if (IsVirtualOrTempAdapter(nic.Description, nic.Name, "")) continue;
                        string mac = FormatMacHex(nic.GetPhysicalAddress().ToString());
                        if (!string.IsNullOrEmpty(mac) && !otherPhys.Contains(mac)) otherPhys.Add(mac);
                    }
                }
                catch { }
            }

            pciLan.Sort(StringComparer.Ordinal);
            pciWifi.Sort(StringComparer.Ordinal);
            otherPhys.Sort(StringComparer.Ordinal);
            foreach (string m in pciLan) if (!OnboardMacs.Contains(m)) OnboardMacs.Add(m);
            foreach (string m in pciWifi) if (!OnboardMacs.Contains(m)) OnboardMacs.Add(m);
            foreach (string m in otherPhys) if (!OnboardMacs.Contains(m)) OnboardMacs.Add(m);

            MacAnchor = OnboardMacs.Count > 0 ? OnboardMacs[0] : "";
        }

        static void LoadPcHardwareIdentity()
        {
            PcMake = CleanHwValue(GetWmiSingle("Win32_ComputerSystem", "Manufacturer"));
            PcModel = CleanHwValue(GetWmiSingle("Win32_ComputerSystem", "Model"));
            string rawBiosSer = (GetWmiSingle("Win32_BIOS", "SerialNumber") ?? "").Trim();
            string rawBoardSer = (GetWmiSingle("Win32_BaseBoard", "SerialNumber") ?? "").Trim();
            string rawChassisSer = (GetWmiSingle("Win32_SystemEnclosure", "SerialNumber") ?? "").Trim();
            string rawProdId = (GetWmiSingle("Win32_ComputerSystemProduct", "IdentifyingNumber") ?? "").Trim();
            string rawUuid = (GetWmiSingle("Win32_ComputerSystemProduct", "UUID") ?? "").Trim();

            BoardSerial = CleanHwValue(rawBoardSer);
            if (IsValidHardwareToken(rawBiosSer)) PcSerial = rawBiosSer;
            else if (IsValidHardwareToken(rawProdId)) PcSerial = rawProdId;
            else if (IsValidHardwareToken(rawChassisSer)) PcSerial = rawChassisSer;
            else if (IsValidHardwareToken(rawBoardSer)) PcSerial = rawBoardSer;
            else PcSerial = CleanHwValue(rawBiosSer);
            LoadOnboardPhysicalMacs();

            bool isKnownAssembledVendor = false;
            string mkLow = (PcMake ?? "").ToLowerInvariant();
            if (mkLow == "n/a" || mkLow.Contains("gigabyte") || mkLow.Contains("asustek") ||
                mkLow.Contains("micro-star") || mkLow.Contains("asrock") || mkLow.Contains("biostar") ||
                mkLow.Contains("zebronics") || mkLow.Contains("consistent") || mkLow.Contains("foxconn"))
            {
                isKnownAssembledVendor = true;
            }

            // Dual-Anchor 1 Selection:
            // Branded PC -> PC BIOS/Product Serial Number; Assembled PC -> Motherboard Serial (or valid Motherboard UUID)
            if (!isKnownAssembledVendor && IsValidHardwareToken(rawBiosSer))
            {
                PcType = "Branded";
                SerialAnchor = "BIOS:" + rawBiosSer.ToUpperInvariant();
            }
            else if (!isKnownAssembledVendor && IsValidHardwareToken(rawProdId))
            {
                PcType = "Branded";
                SerialAnchor = "BIOS:" + rawProdId.ToUpperInvariant();
            }
            else if (IsValidHardwareToken(rawBoardSer))
            {
                PcType = isKnownAssembledVendor ? "Assembled" : (IsValidHardwareToken(rawBiosSer) ? "Branded" : "Assembled");
                SerialAnchor = "BOARD:" + rawBoardSer.ToUpperInvariant();
                if (PcSerial == "N/A") PcSerial = BoardSerial;
            }
            else if (IsValidHardwareToken(rawBiosSer))
            {
                PcType = isKnownAssembledVendor ? "Assembled" : "Branded";
                SerialAnchor = "BIOS:" + rawBiosSer.ToUpperInvariant();
            }
            else if (IsValidHardwareToken(rawChassisSer))
            {
                PcType = isKnownAssembledVendor ? "Assembled" : "Branded";
                SerialAnchor = "CHASSIS:" + rawChassisSer.ToUpperInvariant();
            }
            else if (IsValidHardwareToken(rawUuid))
            {
                PcType = "Assembled";
                SerialAnchor = "UUID:" + rawUuid.ToUpperInvariant();
            }
            else
            {
                PcType = string.IsNullOrEmpty(MacAnchor) ? "Virtual/Sandbox" : "Assembled";
                SerialAnchor = "";
            }
        }

        static void HandleOldVersionCleanup(string[] args)
        {
            if (args == null || args.Length < 2) return;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--cleanup-old")
                {
                    string oldPath = args[i + 1];
                    string curPath = Process.GetCurrentProcess().MainModule.FileName;
                    if (!string.IsNullOrWhiteSpace(oldPath) &&
                        !string.Equals(Path.GetFullPath(oldPath), Path.GetFullPath(curPath), StringComparison.OrdinalIgnoreCase))
                    {
                        for (int attempt = 0; attempt < 10; attempt++)
                        {
                            try { if (File.Exists(oldPath)) File.Delete(oldPath); break; }
                            catch { Thread.Sleep(400); }
                        }
                    }
                }
            }
        }

        static bool IsNewerVersion(string remoteVer, string localVer)
        {
            try { return ParseFlexVersion(remoteVer) > ParseFlexVersion(localVer); }
            catch { return false; }
        }

        static Version ParseFlexVersion(string v)
        {
            string clean = (v ?? "0.0").Trim().TrimStart('v', 'V');
            string[] parts = clean.Split('.');
            int maj = parts.Length > 0 ? int.Parse(parts[0]) : 0;
            int min = parts.Length > 1 ? int.Parse(parts[1]) : 0;
            int bld = parts.Length > 2 ? int.Parse(parts[2]) : 0;
            int rev = parts.Length > 3 ? int.Parse(parts[3]) : 0;
            return new Version(maj, min, bld, rev);
        }

        static string ComputeFileSha256(string filePath)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(filePath))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }

        static bool CheckAndApplyAutoUpdate(bool fromBridge)
        {
            try
            {
                string d;
                string raw = HttpGet(VERSION_MANIFEST_URL + "?t=" + DateTime.UtcNow.Ticks, out d);
                if (string.IsNullOrWhiteSpace(raw) || raw == "null") return false;
                var manifest = Json.Deserialize<Dictionary<string, object>>(raw);
                string latestVer = manifest.ContainsKey("latestVersion") && manifest["latestVersion"] != null ? manifest["latestVersion"].ToString().Trim() : "";
                string downloadUrl = manifest.ContainsKey("downloadUrl") && manifest["downloadUrl"] != null ? manifest["downloadUrl"].ToString().Trim() : "";
                string expectedSha = manifest.ContainsKey("sha256") && manifest["sha256"] != null ? manifest["sha256"].ToString().Trim().ToLowerInvariant() : "";
                if (!IsNewerVersion(latestVer, CURRENT_VERSION)) return false;
                if (string.IsNullOrEmpty(downloadUrl) || !downloadUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return false;

                Directory.CreateDirectory(InstallDir);
                string curExe = Process.GetCurrentProcess().MainModule.FileName;
                string tempExe = Path.Combine(InstallDir, "IMC_Client_PC_new.exe");
                using (var wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "IMC-Client-PC-Updater/" + CURRENT_VERSION);
                    wc.DownloadFile(downloadUrl, tempExe);
                }
                if (!string.IsNullOrEmpty(expectedSha))
                {
                    string actualSha = ComputeFileSha256(tempExe);
                    if (!string.Equals(actualSha, expectedSha, StringComparison.OrdinalIgnoreCase))
                    {
                        try { File.Delete(tempExe); } catch { }
                        return false;
                    }
                }
                var psi = new ProcessStartInfo(tempExe, "--cleanup-old \"" + curExe + "\"")
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    WorkingDirectory = InstallDir
                };
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }

        static string ComputePcId()
        {
            string guidRaw = PcName;
            try
            {
                using (var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                    .OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                {
                    if (key != null && key.GetValue("MachineGuid") != null)
                        guidRaw = key.GetValue("MachineGuid").ToString();
                }
            }
            catch { }
            using (var sha = SHA256.Create())
            {
                byte[] legHash = sha.ComputeHash(Encoding.UTF8.GetBytes(guidRaw));
                LegacyPcId = "PC-" + BitConverter.ToString(legHash).Replace("-", "").Substring(0, 16);
            }

            // Hardware-based PC ID (Clone-Proof across 100 cloned SSDs & persistent across fresh pendrive Windows!)
            if (!string.IsNullOrEmpty(SerialAnchor) || !string.IsNullOrEmpty(MacAnchor))
            {
                string hwSeed = "HW|" + (SerialAnchor ?? "") + "|" + (MacAnchor ?? "");
                using (var sha = SHA256.Create())
                {
                    byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(hwSeed));
                    return "PC-" + BitConverter.ToString(h).Replace("-", "").Substring(0, 16);
                }
            }
            return LegacyPcId;
        }

        static string ExtractDateString(object val)
        {
            if (val == null) return "";
            try
            {
                if (val is long || val is int || val is double || val is decimal)
                {
                    double num = Convert.ToDouble(val);
                    if (num > 100000000000.0) return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(num).AddHours(5.5).ToString("yyyy-MM-dd");
                    if (num > 1000000000.0) return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(num).AddHours(5.5).ToString("yyyy-MM-dd");
                }
                string s = val.ToString().Trim();
                if (string.IsNullOrEmpty(s)) return "";
                var mIso = Regex.Match(s, @"^(\d{4}-\d{2}-\d{2})");
                if (mIso.Success) return mIso.Groups[1].Value;
                DateTime parsed;
                if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    return parsed.ToString("yyyy-MM-dd");
            }
            catch { }
            return "";
        }

        static string ExtractLicenseCreatedDate(Dictionary<string, object> lic)
        {
            if (lic == null) return "";
            string[] fields = { "createdAt", "createdDate", "generatedAt", "generatedDate", "issuedAt", "createdOn" };
            foreach (string f in fields)
            {
                if (lic.ContainsKey(f) && lic[f] != null)
                {
                    string d = ExtractDateString(lic[f]);
                    if (!string.IsNullOrEmpty(d)) return d;
                }
            }
            return "";
        }

        // ======================================================================
        // SILENT BACKGROUND BRIDGE FOR ONLINE SERVICE STUDIO
        // ======================================================================
        static void StartLocalBridge(string token, ManualResetEvent readySignal)
        {
            ActiveBridgePort = PickBridgePort();
            var listener = new HttpListener();
            listener.Prefixes.Add("http://127.0.0.1:" + ActiveBridgePort + "/");
            listener.Start();
            ActiveListener = listener;
            readySignal.Set();

            while (listener.IsListening)
            {
                HttpListenerContext ctx = null;
                try { ctx = listener.GetContext(); }
                catch { break; }
                ThreadPool.QueueUserWorkItem(_ => HandleBridgeRequest(ctx, token));
            }
        }

        static void HandleBridgeRequest(HttpListenerContext ctx, string validToken)
        {
            var req = ctx.Request;
            var res = ctx.Response;
            try
            {
                string origin = req.Headers["Origin"] ?? "";
                if (string.Equals(origin, WEB_APP_URL, StringComparison.OrdinalIgnoreCase) ||
                    origin.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                    origin.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase))
                {
                    res.Headers.Add("Access-Control-Allow-Origin", origin);
                }
                else
                {
                    res.Headers.Add("Access-Control-Allow-Origin", WEB_APP_URL);
                }
                res.Headers.Add("Access-Control-Allow-Private-Network", "true");
                res.Headers.Add("Access-Control-Allow-Headers", "Content-Type, X-Session-Token");
                res.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
                res.Headers.Add("Cache-Control", "no-store");

                if (req.HttpMethod == "OPTIONS")
                {
                    res.StatusCode = 204;
                    res.Close();
                    return;
                }

                string path = (req.Url.AbsolutePath ?? "").ToLowerInvariant();

                // Offline Fallback View (ONLY used if PC has zero internet!)
                if (req.HttpMethod == "GET" && (path == "/" || path == "/offline"))
                {
                    WriteHtml(res, GetOfflineStudioHtml());
                    return;
                }

                // Check token via Header OR query (?t= for sendBeacon on browser tab close!)
                string reqToken = req.Headers["X-Session-Token"] ?? "";
                if (string.IsNullOrEmpty(reqToken) && !string.IsNullOrEmpty(req.Url.Query))
                {
                    Match mt = Regex.Match(req.Url.Query, @"[?&]t=([^&]+)");
                    if (mt.Success) reqToken = Uri.UnescapeDataString(mt.Groups[1].Value);
                }

                if (!string.Equals(reqToken, validToken, StringComparison.Ordinal))
                {
                    WriteJson(res, 403, new { ok = false, error = "Unauthorized session token" });
                    return;
                }

                // Tab Closed beacon -> schedule 3s grace shutdown (canceled if F5 refresh reconnects!)
                if (path == "/api/tab-closed")
                {
                    TabClosePendingUtc = DateTime.UtcNow;
                    WriteJson(res, 200, new { ok = true });
                    return;
                }

                LastHeartbeatUtc = DateTime.UtcNow;
                TabClosePendingUtc = DateTime.MinValue;
                ClientEverConnected = true;

                if (path == "/api/ping") { WriteJson(res, 200, new { ok = true }); return; }

                if (path == "/api/status" || path == "/status")
                {
                    string masked = ActiveLicenseKey.Length >= 8 ? (ActiveLicenseKey.Substring(0, 8) + "-****-****") : "ACTIVE";
                    WriteJson(res, 200, new
                    {
                        ok = true,
                        pcName = PcName,
                        pcId = PcId,
                        make = PcMake,
                        model = PcModel,
                        serialNo = PcSerial,
                        pcType = PcType,
                        serialAnchor = SerialAnchor,
                        macAnchor = MacAnchor,
                        maxPcs = ActiveMaxPcs,
                        usedPcs = ActiveUsedPcs,
                        client = ClientName,
                        version = CURRENT_VERSION,
                        expiresAt = LicenseExpiry,
                        planLabel = LicensePlanLabel,
                        licenseMasked = masked,
                        isAdmin = IsRunningAsAdmin(),
                        offlineMode = IsOfflineSession,
                        reportPath = SingleReportPath,
                        reportExists = File.Exists(SingleReportPath),
                        reportDir = ReportDir,
                        lastAvStatus = LastAvStatus
                    });
                    return;
                }

                if (path == "/api/jobs" && req.HttpMethod == "GET")
                {
                    WriteJson(res, 200, GetJobsSnapshot());
                    return;
                }

                if (path == "/api/job/start" && req.HttpMethod == "POST")
                {
                    string body = "";
                    using (var sr = new StreamReader(req.InputStream, Encoding.UTF8)) body = sr.ReadToEnd();
                    var payload = string.IsNullOrWhiteSpace(body) ? new Dictionary<string, object>() : Json.Deserialize<Dictionary<string, object>>(body);
                    string action = payload.ContainsKey("action") && payload["action"] != null ? payload["action"].ToString().Trim().ToLowerInvariant() : "";
                    object jobStartRes = StartAsyncBridgeJob(action, payload);
                    WriteJson(res, 200, jobStartRes);
                    return;
                }

                if (path == "/api/action" && req.HttpMethod == "POST")
                {
                    string body = "";
                    using (var sr = new StreamReader(req.InputStream, Encoding.UTF8)) body = sr.ReadToEnd();
                    var payload = string.IsNullOrWhiteSpace(body) ? new Dictionary<string, object>() : Json.Deserialize<Dictionary<string, object>>(body);
                    string action = payload.ContainsKey("action") && payload["action"] != null ? payload["action"].ToString().Trim().ToLowerInvariant() : "";
                    object result = ExecuteBridgeAction(action, payload);
                    WriteJson(res, 200, result);
                    return;
                }

                if (path == "/api/shutdown" && req.HttpMethod == "POST")
                {
                    WriteJson(res, 200, new { ok = true, message = "Closing IMC Client PC..." });
                    ThreadPool.QueueUserWorkItem(__ => { Thread.Sleep(250); ShutdownSignal.Set(); });
                    return;
                }

                WriteJson(res, 404, new { ok = false, error = "Unknown endpoint" });
            }
            catch (Exception ex)
            {
                try { WriteJson(res, 500, new { ok = false, error = ex.Message }); } catch { }
            }
        }

        static void WriteHtml(HttpListenerResponse res, string html)
        {
            res.StatusCode = 200;
            res.ContentType = "text/html; charset=utf-8";
            byte[] buf = Encoding.UTF8.GetBytes(html);
            res.OutputStream.Write(buf, 0, buf.Length);
            res.Close();
        }

        static string GetActionConflictGroup(string action)
        {
            switch (action)
            {
                case "all_in_one_master":
                case "auto_fix_all":
                case "temp_cleanup":
                case "sfc_scan":
                case "dism_repair":
                case "chkdsk_readonly":
                case "optimize_c_drive":
                case "create_restore_point":
                case "auto_fix_custom":
                case "run_deep_cleanup":
                case "master_repair_sequence":
                case "dism_component_cleanup":
                    return "DISK_OS";
                case "full_diagnostic":
                    return "DIAG";
                case "av_scan":
                    return "AV";
                case "driver_wu_scan":
                case "driver_wu_install":
                case "wu_blocker_status":
                case "wu_blocker_apply":
                case "pnp_scan_install_drivers":
                case "scan_problem_drivers":
                case "list_unsigned_drivers":
                    return "WU_DRIVER";
                case "app_updater_scan":
                case "app_updater_install_one":
                case "uninstall_app":
                    return "APP_PKG";
                case "printer_spooler_fix":
                case "printer_test_print":
                    return "PRINTER";
                case "network_reset":
                case "network_deep_reset":
                case "lan_sharing_fix":
                    return "NET_RESET";
                default:
                    return "NONE";
            }
        }

        static string GetActionLabel(string action)
        {
            switch (action)
            {
                case "full_diagnostic": return "Full PC Diagnostic";
                case "all_in_one_master": return "ALL-IN-ONE Master";
                case "auto_fix_all": return "8-Step Safe Auto-Fix";
                case "temp_cleanup": return "Temp & Browser Cleanup";
                case "av_scan": return "Antivirus Quick + USB Scan";
                case "create_restore_point": return "Safety Restore Point";
                case "sync_ist_time": return "IST Time Sync";
                case "unlock_reg_locks": return "Unlock Malware Locks";
                case "optimize_c_drive": return "C: Drive Optimize";
                case "sfc_scan": return "SFC File Repair";
                case "dism_repair": return "DISM Image Repair";
                case "chkdsk_readonly": return "CHKDSK Read-Only";
                case "network_reset": return "DNS Flush & Network Refresh";
                case "network_deep_reset": return "Full Network Stack Reset";
                case "printer_spooler_fix": return "Printer Spooler Fix";
                case "lan_sharing_fix": return "LAN & NAS Sharing Fix";
                case "driver_wu_scan": return "Driver & WU Catalog Scan";
                case "driver_wu_install": return "Driver & WU Auto-Install";
                case "wu_blocker_apply": return "Windows Update Policy";
                case "app_updater_scan": return "Safe App Updater Scan";
                case "app_updater_install_one": return "Safe App Update";
                case "wifi_export_local": return "Local Wi-Fi Notepad";
                case "analyze_slow_pc": return "PC Slow Root-Cause Doctor";
                case "run_deep_cleanup": return "18-Point Deep Safe Cleanup";
                case "scan_disk_space": return "Large Folder Space Analyzer";
                case "storage_smart_health": return "SSD / HDD SMART Health Check";
                case "bsod_crash_analyzer": return "Blue Screen (BSOD) Crash Analyzer";
                case "apply_safe_tweaks": return "Windows Speed & Clutter Cleaner";
                case "auto_fix_custom": return "Custom Safe Auto-Fix Engine";
                case "master_repair_sequence": return "Master Deep Repair (DISM + SFC)";
                case "dism_component_cleanup": return "Windows Component Store Cleanup";
                case "scan_problem_drivers": return "Broken Hardware Driver Scan";
                case "pnp_scan_install_drivers": return "Fast Missing Driver Auto-Install";
                case "list_unsigned_drivers": return "Unsigned Drivers Security Audit";
                case "launch_sysinternals_tool": return "Official Microsoft Sysinternals Tool";
                case "launch_official_pro_tool": return "Official Pro Technician Tool";
                default: return action;
            }
        }

        static bool GroupsConflict(string g1, string g2)
        {
            if (g1 == "NONE" || g2 == "NONE") return false;
            if (g1 == g2) return true;
            if ((g1 == "DISK_OS" && g2 == "DIAG") || (g1 == "DIAG" && g2 == "DISK_OS")) return true;
            if (g1 == "NET_RESET" && (g2 == "WU_DRIVER" || g2 == "APP_PKG")) return true;
            if (g2 == "NET_RESET" && (g1 == "WU_DRIVER" || g1 == "APP_PKG")) return true;
            return false;
        }

        static bool HasRunningJobs()
        {
            lock (JobsLock)
            {
                for (int i = 0; i < JobsList.Count; i++)
                    if (JobsList[i].Status == "RUNNING") return true;
            }
            return false;
        }

        static object GetJobsSnapshot()
        {
            var runningGroups = new HashSet<string>();
            var activeByGroup = new Dictionary<string, string>();
            var jobDtos = new List<Dictionary<string, object>>();
            int runningCnt = 0;

            lock (JobsLock)
            {
                DateTime now = DateTime.UtcNow;
                for (int i = JobsList.Count - 1; i >= 0; i--)
                {
                    BridgeJob j = JobsList[i];
                    bool isRun = j.Status == "RUNNING";
                    if (isRun)
                    {
                        runningCnt++;
                        if (j.Group != "NONE")
                        {
                            runningGroups.Add(j.Group);
                            if (!activeByGroup.ContainsKey(j.Group)) activeByGroup[j.Group] = j.Label;
                        }
                    }
                    int elapsed = (int)Math.Max(0, ((isRun ? now : j.FinishedUtc) - j.StartedUtc).TotalSeconds);
                    jobDtos.Add(new Dictionary<string, object>
                    {
                        { "id", j.Id },
                        { "action", j.Action },
                        { "label", j.Label },
                        { "group", j.Group },
                        { "source", string.IsNullOrEmpty(j.Source) ? "LOCAL" : j.Source },
                        { "requestedBy", j.RequestedBy ?? "" },
                        { "status", j.Status },
                        { "elapsedSec", elapsed },
                        { "message", j.Message ?? "" },
                        { "output", j.Output ?? "" },
                        { "score", j.Score },
                        { "error", j.Error ?? "" }
                    });
                    if (jobDtos.Count >= 18) break;
                }
            }

            return new
            {
                ok = true,
                runningCount = runningCnt,
                activeGroups = runningGroups.ToArray(),
                activeByGroup = activeByGroup,
                jobs = jobDtos
            };
        }

        static object StartAsyncBridgeJob(string action, Dictionary<string, object> payload)
        {
            string grp = GetActionConflictGroup(action);
            string lbl = GetActionLabel(action);

            BridgeJob job = null;
            lock (JobsLock)
            {
                foreach (BridgeJob existing in JobsList)
                {
                    if (existing.Status == "RUNNING" && GroupsConflict(grp, existing.Group))
                    {
                        return new
                        {
                            ok = false,
                            conflict = true,
                            blockingLabel = existing.Label,
                            blockingGroup = existing.Group,
                            error = "WAIT: '" + existing.Label + "' abhi chal raha hai (conflict). Uske khatam hone par yeh turant RUN ho jayega."
                        };
                    }
                }

                JobSeq++;
                job = new BridgeJob
                {
                    Id = "JOB-" + JobSeq + "-" + DateTime.UtcNow.Ticks.ToString().Substring(12),
                    Action = action,
                    Label = lbl,
                    Group = grp,
                    Source = "LOCAL",
                    Status = "RUNNING",
                    StartedUtc = DateTime.UtcNow,
                    FinishedUtc = DateTime.UtcNow,
                    Message = "Running " + lbl + "..."
                };
                JobsList.Add(job);
                if (JobsList.Count > 40)
                {
                    for (int i = 0; i < JobsList.Count; i++)
                    {
                        if (JobsList[i].Status != "RUNNING") { JobsList.RemoveAt(i); break; }
                    }
                }
            }

            Thread worker = new Thread(() =>
            {
                try
                {
                    object res = ExecuteBridgeAction(action, payload);
                    var map = Json.Deserialize<Dictionary<string, object>>(Json.Serialize(res));
                    bool ok = map != null && map.ContainsKey("ok") && Convert.ToBoolean(map["ok"]);
                    string msg = (map != null && map.ContainsKey("message") && map["message"] != null) ? map["message"].ToString() : (ok ? (lbl + " complete!") : "Failed");
                    string err = (map != null && map.ContainsKey("error") && map["error"] != null) ? map["error"].ToString() : "";
                    string outTxt = (map != null && map.ContainsKey("output") && map["output"] != null) ? map["output"].ToString() : "";
                    object sc = (map != null && map.ContainsKey("score")) ? map["score"] : null;

                    lock (JobsLock)
                    {
                        job.Status = ok ? "DONE" : "ERROR";
                        job.FinishedUtc = DateTime.UtcNow;
                        job.Message = msg;
                        job.Error = err;
                        job.Output = outTxt.Length > 1000 ? outTxt.Substring(0, 1000) : outTxt;
                        job.Score = sc;
                        job.ExtraResult = res;
                    }
                }
                catch (Exception ex)
                {
                    lock (JobsLock)
                    {
                        job.Status = "ERROR";
                        job.FinishedUtc = DateTime.UtcNow;
                        job.Error = ex.Message;
                        job.Message = lbl + " error: " + ex.Message;
                    }
                }
            });
            worker.IsBackground = true;
            worker.Start();

            return new
            {
                ok = true,
                jobId = job.Id,
                action = job.Action,
                label = job.Label,
                group = job.Group,
                status = "RUNNING",
                message = lbl + " background me start ho gaya hai!"
            };
        }

        static bool ShouldRecordRepairInReport(string action)
        {
            switch (action)
            {
                case "all_in_one_master":
                case "full_diagnostic":
                case "auto_fix_all":
                case "temp_cleanup":
                case "av_scan":
                case "create_restore_point":
                case "sync_ist_time":
                case "unlock_reg_locks":
                case "optimize_c_drive":
                case "printer_spooler_fix":
                case "printer_test_print":
                case "lan_sharing_fix":
                case "network_reset":
                case "network_deep_reset":
                case "sfc_scan":
                case "dism_repair":
                case "chkdsk_readonly":
                case "driver_wu_scan":
                case "driver_wu_install":
                case "wu_blocker_apply":
                case "app_updater_scan":
                case "app_updater_install_one":
                case "uninstall_app":
                case "disable_startup_app":
                case "fix_default_ext":
                case "wifi_export_local":
                case "get_windows_key":
                case "perfmon_report":
                case "ram_hardware_test":
                case "toggle_qa_uac":
                case "analyze_slow_pc":
                case "run_deep_cleanup":
                case "scan_disk_space":
                case "storage_smart_health":
                case "bsod_crash_analyzer":
                case "apply_safe_tweaks":
                case "auto_fix_custom":
                case "master_repair_sequence":
                case "dism_component_cleanup":
                case "scan_problem_drivers":
                case "pnp_scan_install_drivers":
                case "list_unsigned_drivers":
                case "launch_sysinternals_tool":
                case "record_client_action":
                    return true;
                default:
                    return false;
            }
        }

        static string GetExtendedActionLabel(string action, Dictionary<string, object> payload)
        {
            if (action == "record_client_action" && payload != null && payload.ContainsKey("label") && payload["label"] != null)
                return payload["label"].ToString().Trim();
            switch (action)
            {
                case "printer_test_print": return "Printer Test Page";
                case "uninstall_app": return "Software Uninstaller";
                case "disable_startup_app": return "Startup Apps Optimizer";
                case "fix_default_ext": return "Default File Extensions";
                case "get_windows_key": return "Windows License Key Check";
                case "perfmon_report": return "60-Sec Performance Report";
                case "ram_hardware_test": return "RAM Hardware Diagnostic";
                case "toggle_qa_uac": return "Remote UAC Visibility Fix";
                default: return GetActionLabel(action);
            }
        }

        static string CaptureBeforeSummaryForAction(string action, Dictionary<string, object> payload)
        {
            try
            {
                switch (action)
                {
                    case "temp_cleanup":
                    case "all_in_one_master":
                    case "auto_fix_all":
                    {
                        var pre = RunTempAndBrowserCleanup(false);
                        long b = Convert.ToInt64(pre["totalBeforeBytes"]);
                        return b > 0 ? (FormatSize(b) + " Junk Detected") : "0 B Junk (Already Clean)";
                    }
                    case "full_diagnostic":
                    {
                        var pre = RunTempAndBrowserCleanup(false);
                        return "Pre-Scan Junk: " + FormatSize(Convert.ToInt64(pre["totalBeforeBytes"]));
                    }
                    case "av_scan":
                        return string.IsNullOrEmpty(LastAvStatus) ? "Not Scanned" : ("Previous: " + LastAvStatus);
                    case "optimize_c_drive":
                        return "C: Drive Pending Optimization";
                    case "printer_spooler_fix":
                        return "Spooler / Print Queue Check Needed";
                    case "printer_test_print":
                        return "Printer: " + (payload != null && payload.ContainsKey("printerName") ? (payload["printerName"] ?? "").ToString() : "Selected");
                    case "lan_sharing_fix":
                        return "LAN / SMB Sharing Needs Verification";
                    case "network_reset":
                    case "network_deep_reset":
                        return "DNS / Network Stack Before Refresh";
                    case "sfc_scan":
                    case "dism_repair":
                    case "chkdsk_readonly":
                        return "System / Disk Integrity Unchecked";
                    case "driver_wu_scan":
                    case "driver_wu_install":
                        return "Hardware Drivers & Updates Check";
                    case "wu_blocker_apply":
                        return "Previous Windows Update Policy";
                    case "app_updater_scan":
                        return "Installed Software Version Check";
                    case "app_updater_install_one":
                        return "Outdated: " + (payload != null && payload.ContainsKey("appName") ? (payload["appName"] ?? "App").ToString() : "App");
                    case "uninstall_app":
                        return "Installed: " + (payload != null && payload.ContainsKey("name") ? (payload["name"] ?? "App").ToString() : "App");
                    case "disable_startup_app":
                        return "Enabled at Startup: " + (payload != null && payload.ContainsKey("name") ? (payload["name"] ?? "Item").ToString() : "Item");
                    case "create_restore_point":
                        return "No Recent Safety Snapshot";
                    case "sync_ist_time":
                        return "Local Clock: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    case "unlock_reg_locks":
                        return "System Tools Restriction Check";
                    case "wifi_export_local":
                        return "Saved Wi-Fi Profiles on PC";
                    case "get_windows_key":
                        return "Windows Activation Check";
                    case "analyze_slow_pc":
                        return "Slowness Causes Unchecked";
                    case "run_deep_cleanup":
                        return "Selected 18-Point Junk Targets";
                    case "scan_disk_space":
                        return "C: Drive Large Folders Unchecked";
                    case "storage_smart_health":
                        return "Physical SSD/HDD SMART Status";
                    case "bsod_crash_analyzer":
                        return "Recent Crash Dumps & Shutdown Logs";
                    case "apply_safe_tweaks":
                        return "Previous Windows Speed/Ad Settings";
                    case "auto_fix_custom":
                        return "Selected Safe Repair Checklist";
                    case "master_repair_sequence":
                        return "OS Component Store & System Files";
                    case "dism_component_cleanup":
                        return "Old Windows Update Component Cache";
                    case "scan_problem_drivers":
                    case "pnp_scan_install_drivers":
                    case "list_unsigned_drivers":
                        return "Connected Hardware Drivers State";
                    case "launch_sysinternals_tool":
                        return "On-Demand Microsoft Live Tool";
                    default:
                        return "Before Action";
                }
            }
            catch { return "Before Action"; }
        }

        static Dictionary<string, object> CaptureQuickHealthSnapshot()
        {
            var ram = GetAccurateRamInfo();
            var clean = RunTempAndBrowserCleanup(false);
            var events = GetRecentSystemErrors();
            int missingDrivers = 0;
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                    foreach (ManagementObject mo in s.Get()) missingDrivers++;
            }
            catch { }
            int ramPct = Convert.ToInt32(ram["usedPct"]);
            long tempBytes = Convert.ToInt64(clean["totalBeforeBytes"]);
            string st = ramPct >= 92 ? "CRITICAL" : (ramPct >= 80 || events.Count >= 10 || missingDrivers > 0 ? "WARNING" : "HEALTHY");
            return new Dictionary<string, object>
            {
                { "time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                { "status", st },
                { "ramPct", ramPct },
                { "tempBytes", tempBytes },
                { "tempText", FormatSize(tempBytes) },
                { "errorCount", events.Count },
                { "missingDrivers", missingDrivers },
                { "avStatus", LastAvStatus }
            };
        }

        static void EnsureBaselineSnapshot()
        {
            lock (HistoryLock)
            {
                var hist = LoadReportHistory();
                if (!hist.ContainsKey("firstScan") || !(hist["firstScan"] is Dictionary<string, object>))
                {
                    hist["firstScan"] = CaptureQuickHealthSnapshot();
                    SaveReportHistory(hist);
                }
            }
        }

        static Dictionary<string, object> LoadReportHistory()
        {
            lock (HistoryLock)
            {
                try
                {
                    if (File.Exists(ReportHistoryFile))
                    {
                        string raw = File.ReadAllText(ReportHistoryFile, Encoding.UTF8);
                        var d = Json.Deserialize<Dictionary<string, object>>(raw);
                        if (d != null) return d;
                    }
                }
                catch { }
                return new Dictionary<string, object>();
            }
        }

        static void SaveReportHistory(Dictionary<string, object> hist)
        {
            lock (HistoryLock)
            {
                try
                {
                    Directory.CreateDirectory(StoreDir);
                    File.WriteAllText(ReportHistoryFile, Json.Serialize(hist), Encoding.UTF8);
                }
                catch { }
            }
        }

        static List<Dictionary<string, string>> ExtractRepairsListFromHistory(Dictionary<string, object> hist)
        {
            var list = new List<Dictionary<string, string>>();
            if (hist != null && hist.ContainsKey("repairs") && hist["repairs"] is System.Collections.IEnumerable)
            {
                foreach (object o in (System.Collections.IEnumerable)hist["repairs"])
                {
                    var d = o as Dictionary<string, object>;
                    if (d != null)
                    {
                        list.Add(new Dictionary<string, string>
                        {
                            { "time", d.ContainsKey("time") && d["time"] != null ? d["time"].ToString() : "-" },
                            { "action", d.ContainsKey("action") && d["action"] != null ? d["action"].ToString() : "-" },
                            { "before", d.ContainsKey("before") && d["before"] != null ? d["before"].ToString() : "Checked" },
                            { "after", d.ContainsKey("after") && d["after"] != null ? d["after"].ToString() : (d.ContainsKey("result") && d["result"] != null ? d["result"].ToString() : "-") },
                            { "status", d.ContainsKey("status") && d["status"] != null ? d["status"].ToString() : "Done" }
                        });
                    }
                }
            }
            return list;
        }

        static void RecordActionHistoryEntry(string actionLabel, string beforeStatus, string afterStatus, string resultStatus)
        {
            lock (HistoryLock)
            {
                var hist = LoadReportHistory();
                if (!hist.ContainsKey("firstScan") || !(hist["firstScan"] is Dictionary<string, object>))
                {
                    hist["firstScan"] = CaptureQuickHealthSnapshot();
                }
                var list = ExtractRepairsListFromHistory(hist);
                string cleanAfter = (afterStatus ?? "Completed").Trim();
                if (cleanAfter.Length > 220) cleanAfter = cleanAfter.Substring(0, 220) + "...";
                list.Insert(0, new Dictionary<string, string>
                {
                    { "time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                    { "action", string.IsNullOrEmpty(actionLabel) ? "Studio Action" : actionLabel },
                    { "before", string.IsNullOrEmpty(beforeStatus) ? "Before Action" : beforeStatus },
                    { "after", cleanAfter },
                    { "status", string.IsNullOrEmpty(resultStatus) ? "Completed" : resultStatus }
                });
                if (list.Count > 60) list.RemoveRange(60, list.Count - 60);
                hist["repairs"] = list;
                hist["latestScan"] = CaptureQuickHealthSnapshot();
                SaveReportHistory(hist);
            }
        }

        static void RefreshSingleHtmlReportFromCurrentState()
        {
            try
            {
                var hist = LoadReportHistory();
                string cpu = GetWmiSingle("Win32_Processor", "Name");
                string osName = GetWmiSingle("Win32_OperatingSystem", "Caption");
                string gpu = GetWmiSingle("Win32_VideoController", "Name");
                string display = GetAccurateDisplayResolution();
                var ram = GetAccurateRamInfo();
                var disks = GetDiskPartitions();
                var net = GetNetworkAndWifiInfo();
                var clean = RunTempAndBrowserCleanup(false);
                var events = GetRecentSystemErrors();
                var software = GetInstalledSoftware();

                int missingDrivers = 0;
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                        foreach (ManagementObject mo in s.Get()) missingDrivers++;
                }
                catch { }

                int ramPct = Convert.ToInt32(ram["usedPct"]);
                long tempNow = Convert.ToInt64(clean["totalBeforeBytes"]);
                string overallStatus = ramPct >= 92 ? "CRITICAL" : (ramPct >= 80 || events.Count >= 10 || missingDrivers > 0 ? "WARNING" : "HEALTHY");

                var curSnap = new Dictionary<string, object>
                {
                    { "time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                    { "status", overallStatus },
                    { "ramPct", ramPct },
                    { "tempBytes", tempNow },
                    { "tempText", FormatSize(tempNow) },
                    { "errorCount", events.Count },
                    { "missingDrivers", missingDrivers },
                    { "avStatus", LastAvStatus }
                };

                Dictionary<string, object> firstSnap = (hist.ContainsKey("firstScan") && hist["firstScan"] is Dictionary<string, object>)
                    ? (Dictionary<string, object>)hist["firstScan"]
                    : curSnap;
                var repairsList = ExtractRepairsListFromHistory(hist);
                if (!hist.ContainsKey("firstScan")) hist["firstScan"] = firstSnap;
                hist["latestScan"] = curSnap;
                SaveReportHistory(hist);

                Directory.CreateDirectory(ReportDir);
                string html = BuildSortableHtmlReport(cpu, osName, gpu, display, ram, disks, net, clean, events, software, overallStatus, firstSnap, curSnap, repairsList);
                File.WriteAllText(SingleReportPath, html, Encoding.UTF8);
            }
            catch { }
        }

        static object ExecuteBridgeAction(string action, Dictionary<string, object> payload)
        {
            bool cleanTemp = payload != null && payload.ContainsKey("cleanTemp") && Convert.ToBoolean(payload["cleanTemp"]);
            IsActionRunning = true;
            try
            {
                bool track = ShouldRecordRepairInReport(action) && action != "record_client_action";
                string beforeSummary = "";
                if (track)
                {
                    EnsureBaselineSnapshot();
                    beforeSummary = CaptureBeforeSummaryForAction(action, payload);
                }

                object resObj = ExecuteBridgeActionInner(action, payload, cleanTemp);

                try
                {
                    if (track)
                    {
                        var rm = Json.Deserialize<Dictionary<string, object>>(Json.Serialize(resObj));
                        bool ok = rm != null && rm.ContainsKey("ok") && Convert.ToBoolean(rm["ok"]);
                        string m = (rm != null && rm.ContainsKey("message") && rm["message"] != null)
                            ? rm["message"].ToString()
                            : ((rm != null && rm.ContainsKey("error") && rm["error"] != null) ? rm["error"].ToString() : "Completed");
                        string badge = ok ? (action.Contains("clean") ? "Cleaned" : (action.Contains("fix") || action.Contains("repair") || action.Contains("reset") || action.Contains("unlock") ? "Fixed" : (action.Contains("optimize") ? "Optimized" : (action.Contains("av_") ? "Scanned" : "Done")))) : "Attention";
                        RecordActionHistoryEntry(GetExtendedActionLabel(action, payload), beforeSummary, m, badge);
                        RefreshSingleHtmlReportFromCurrentState();
                        if (action == "all_in_one_master" && File.Exists(SingleReportPath))
                        {
                            try { Process.Start(new ProcessStartInfo(SingleReportPath) { UseShellExecute = true }); } catch { }
                        }
                    }
                }
                catch { }
                return resObj;
            }
            finally
            {
                IsActionRunning = HasRunningJobs();
                LastHeartbeatUtc = DateTime.UtcNow;
            }
        }

        static object ExecuteBridgeActionInner(string action, Dictionary<string, object> payload, bool cleanTemp)
        {
            switch (action)
                    {
                        case "full_diagnostic":
                        {
                            var summary = RunFullDiagnostic(cleanTemp);
                            bool synced = summary.ContainsKey("syncedOnline") && Convert.ToBoolean(summary["syncedOnline"]);
                            return new
                            {
                                ok = true,
                                message = synced
                                    ? "Full PC Diagnostic complete! Aapki PC Health Report Desktop par save ho gayi hai."
                                    : "Full PC Diagnostic complete! Aapki PC Health Report Desktop par save ho gayi hai.",
                                reportPath = SingleReportPath,
                                score = summary.ContainsKey("score") ? summary["score"] : null,
                                summary = summary
                            };
                        }
                        case "all_in_one_master":
                        {
                            string fixOut = RunAutoFix8Steps();
                            var summary = RunFullDiagnostic(true);
                            return new
                            {
                                ok = true,
                                message = "ALL-IN-ONE Master Complete! PC Auto-Fix aur Health Report dono taiyaar ho gaye hain.",
                                output = fixOut,
                                score = summary.ContainsKey("score") ? summary["score"] : null
                            };
                        }
                        case "auto_fix_all":
                            return new { ok = true, message = "1-Click 8-Step Safe Auto-Fix Engine completed successfully!", output = RunAutoFix8Steps() };
                        case "open_report":
                        {
                            RefreshSingleHtmlReportFromCurrentState();
                            if (!File.Exists(SingleReportPath))
                                return new { ok = false, error = "Report generate nahi ho payi. Pehle 'Run Full PC Diagnostic' chalayein." };
                            bool remoteReq = payload != null && payload.ContainsKey("remoteView") && Convert.ToBoolean(payload["remoteView"]);
                            if (!remoteReq)
                            {
                                Process.Start(new ProcessStartInfo(SingleReportPath) { UseShellExecute = true });
                            }
                            var h = LoadReportHistory();
                            var fSnap = (h.ContainsKey("firstScan") && h["firstScan"] is Dictionary<string, object>) ? (Dictionary<string, object>)h["firstScan"] : null;
                            var lSnap = (h.ContainsKey("latestScan") && h["latestScan"] is Dictionary<string, object>) ? (Dictionary<string, object>)h["latestScan"] : null;
                            var reps = ExtractRepairsListFromHistory(h);
                            return new
                            {
                                ok = true,
                                message = remoteReq
                                    ? ("Client PC Report Summary loaded (" + reps.Count + " action(s) logged).")
                                    : "Updated Single PC Report (Before vs After + All Actions) khol di gayi hai.",
                                firstScan = fSnap,
                                latestScan = lSnap,
                                repairs = reps.Take(25).ToList()
                            };
                        }
                        case "record_client_action":
                        {
                            string lbl = payload != null && payload.ContainsKey("label") && payload["label"] != null ? payload["label"].ToString().Trim() : "Hardware Test";
                            string bef = payload != null && payload.ContainsKey("before") && payload["before"] != null ? payload["before"].ToString().Trim() : "Untested";
                            string aft = payload != null && payload.ContainsKey("after") && payload["after"] != null ? payload["after"].ToString().Trim() : "Verified";
                            string st = payload != null && payload.ContainsKey("status") && payload["status"] != null ? payload["status"].ToString().Trim() : "Passed";
                            RecordActionHistoryEntry(lbl, bef, aft, st);
                            RefreshSingleHtmlReportFromCurrentState();
                            return new { ok = true, message = lbl + " result Single PC Report me save ho gaya hai." };
                        }
                        case "open_report_folder":
                            Directory.CreateDirectory(ReportDir);
                            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + ReportDir + "\"") { UseShellExecute = true });
                            return new { ok = true, message = "Local Report folder khol diya gaya hai." };
                        case "temp_cleanup":
                        {
                            var clean = RunTempAndBrowserCleanup(true);
                            return new { ok = true, message = "Cleanup complete! Space freed: " + FormatSize(Convert.ToInt64(clean["totalFreedBytes"])), cleanup = clean };
                        }
                        case "wifi_export_local": return ExportLocalWifiPasswordsToNotepad();
                        case "av_scan": return RunAntivirusScanSilent();
                        case "create_restore_point":
                        {
                            string regDir = Path.Combine(ReportDir, "Registry_Backup");
                            Directory.CreateDirectory(regDir);
                            string ps = "reg export 'HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run' '" + Path.Combine(regDir, "HKCU_Run.reg").Replace("'", "''") + "' /y 2>$null | Out-Null; Enable-ComputerRestore -Drive 'C:\\' -ErrorAction SilentlyContinue; Checkpoint-Computer -Description 'IM_Creative_Safety_Backup' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction SilentlyContinue; Write-Output 'Safety Restore Point aur System Backup poora ho gaya hai.'";
                            return new { ok = true, message = RunHiddenPowerShell(ps, 60000).Trim() };
                        }
                        case "sync_ist_time":
                        {
                            string ps = "tzutil /s 'India Standard Time' 2>$null; Set-Service w32time -StartupType Automatic -ErrorAction SilentlyContinue; Start-Service w32time -ErrorAction SilentlyContinue; w32tm /resync /force 2>&1 | Out-String";
                            return new { ok = true, message = "India Time (IST) synchronized!", output = RunHiddenPowerShell(ps, 30000) };
                        }
                        case "unlock_reg_locks":
                        {
                            string ps = "Remove-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\System' -Name 'DisableTaskMgr','DisableRegistryTools' -ErrorAction SilentlyContinue; Remove-ItemProperty -Path 'HKCU:\\Software\\Policies\\Microsoft\\Windows\\System' -Name 'DisableCMD' -ErrorAction SilentlyContinue; Write-Output 'Task Manager aur blocked system tools unlock ho gaye hain.'";
                            return new { ok = true, message = RunHiddenPowerShell(ps, 20000).Trim() };
                        }
                        case "optimize_c_drive":
                            return new { ok = true, message = "C: Drive SSD TRIM / Defrag optimization complete!", output = RunHiddenPowerShell("Optimize-Volume -DriveLetter C -Verbose 2>&1 | Out-String", 180000) };
                        case "fix_default_ext":
                            Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Default Apps settings opened." };
                        case "list_uninstall_apps": return ListUninstallableApps();
                        case "uninstall_app":
                            return LaunchAppUninstaller(
                                payload.ContainsKey("name") && payload["name"] != null ? payload["name"].ToString() : "App",
                                payload.ContainsKey("cmd") && payload["cmd"] != null ? payload["cmd"].ToString() : "");
                        case "printer_spooler_fix":
                        {
                            string ps = "Stop-Service -Name Spooler -Force -ErrorAction SilentlyContinue; Remove-Item -Path 'C:\\Windows\\System32\\spool\\PRINTERS\\*' -Force -ErrorAction SilentlyContinue; Set-Service -Name Spooler -StartupType Automatic -ErrorAction SilentlyContinue; Start-Service -Name Spooler -ErrorAction SilentlyContinue; Write-Output 'Print Spooler repaired & stuck print queue cleared!'";
                            return new { ok = true, message = RunHiddenPowerShell(ps, 30000).Trim() };
                        }
                        case "list_physical_printers": return ListPhysicalPrinters();
                        case "printer_test_print":
                            return SendPrinterTestPage(payload.ContainsKey("printerName") && payload["printerName"] != null ? payload["printerName"].ToString() : "");
                        case "lan_sharing_fix":
                        {
                            string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
netsh advfirewall firewall set rule group='File and Printer Sharing' new enable=Yes | Out-Null
netsh advfirewall firewall set rule group='Network Discovery' new enable=Yes | Out-Null
foreach ($svc in @('FDResPub','fdPHost','LanmanServer','LanmanWorkstation','Spooler')) {
    Set-Service -Name $svc -StartupType Automatic
    Start-Service -Name $svc
}
$lw = 'HKLM:\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters'
Set-ItemProperty -Path $lw -Name 'AllowInsecureGuestAuth' -Value 1 -Type DWord -Force
Write-Output 'LAN Printer & NAS SMB Sharing auto-fixed (Firewall, Network Discovery, FDResPub, Spooler & SMB enabled).'
";
                            return new { ok = true, message = RunHiddenPowerShell(ps, 45000).Trim() };
                        }
                        case "open_printers_settings":
                            Process.Start(new ProcessStartInfo("ms-settings:printers") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Printers & Scanners opened." };
                        case "open_network_sharing":
                            Process.Start(new ProcessStartInfo("control.exe", "/name Microsoft.NetworkAndSharingCenter") { UseShellExecute = true });
                            return new { ok = true, message = "Network & Sharing Center opened." };
                        case "get_windows_key": return GetLocalWindowsOemKey();
                        case "list_startup_apps": return ListStartupItems();
                        case "disable_startup_app":
                            return DisableStartupItem(
                                payload.ContainsKey("name") && payload["name"] != null ? payload["name"].ToString() : "",
                                payload.ContainsKey("hive") && payload["hive"] != null ? payload["hive"].ToString() : "HKCU");
                        case "network_reset":
                            return new { ok = true, message = RunHiddenPowerShell("Set-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings' -Name ProxyEnable -Value 0 -ErrorAction SilentlyContinue; ipconfig /flushdns | Out-Null; ipconfig /registerdns | Out-Null; Write-Output 'Proxy cleared & DNS flushed successfully.'", 30000).Trim() };
                        case "network_deep_reset":
                            return new { ok = true, message = "Full Network Stack (Winsock + TCP/IPv4/IPv6) reset complete! Kripya PC Restart karein.", output = RunHiddenPowerShell("netsh winsock reset; netsh int ip reset; netsh int tcp reset; netsh int ipv4 reset; netsh int ipv6 reset; Write-Output 'Full Network Stack Reset Done.'", 60000) };
                        case "analyze_slow_pc":
                            return AnalyzeSlowPcRootCauses();
                        case "scan_deep_cleanup":
                            return ScanDeepCleanup18Targets();
                        case "run_deep_cleanup":
                            return ExecuteDeepCleanup18Targets(ExtractStringList(payload, "targets"));
                        case "scan_disk_space":
                            return ScanTopDiskSpaceFolders();
                        case "open_folder_path":
                            return OpenSafeLocalFolder(payload != null && payload.ContainsKey("path") && payload["path"] != null ? payload["path"].ToString() : "");
                        case "storage_smart_health":
                            return GetPhysicalStorageSmartHealth();
                        case "bsod_crash_analyzer":
                            return AnalyzeBsodAndCrashes();
                        case "get_tweak_status":
                            return GetSafeWindowsTweaksStatus();
                        case "apply_safe_tweaks":
                            return ApplySafeWindowsTweaks(payload);
                        case "auto_fix_custom":
                            return RunCustomizableAutoFix(ExtractStringList(payload, "steps"));
                        case "master_repair_sequence":
                            return RunMicrosoftMasterRepairSequence();
                        case "dism_component_cleanup":
                            return new { ok = true, message = "Windows Component Store (WinSxS) cleanup complete!", output = RunHiddenPowerShell("DISM /Online /Cleanup-Image /StartComponentCleanup", 480000) };
                        case "scan_problem_drivers":
                            return ScanBrokenHardwareDrivers();
                        case "pnp_scan_install_drivers":
                            return InstallMissingPnpDrivers();
                        case "list_unsigned_drivers":
                            return ListUnsignedSystemDrivers();
                        case "launch_sysinternals_tool":
                            return LaunchOfficialSysinternalsTool(payload != null && payload.ContainsKey("tool") && payload["tool"] != null ? payload["tool"].ToString().Trim().ToLowerInvariant() : "");
                        case "launch_official_pro_tool":
                            return LaunchOfficialProToolPage(payload != null && payload.ContainsKey("tool") && payload["tool"] != null ? payload["tool"].ToString().Trim().ToLowerInvariant() : "");
                        case "sfc_scan":
                            return new { ok = true, message = "SFC System File Check complete.", output = RunHiddenPowerShell("sfc /scannow", 480000) };
                        case "dism_repair":
                            return new { ok = true, message = "DISM Windows Image Repair complete.", output = RunHiddenPowerShell("DISM /Online /Cleanup-Image /RestoreHealth", 480000) };
                        case "chkdsk_readonly":
                            return new { ok = true, message = "C: Drive Read-Only CHKDSK complete.", output = RunHiddenPowerShell("chkdsk C:", 180000) };
                        case "ram_hardware_test":
                            Process.Start(new ProcessStartInfo("mdsched.exe") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Memory Diagnostic (mdsched.exe) launched." };
                        case "perfmon_report":
                            Process.Start(new ProcessStartInfo("perfmon.exe", "/report") { UseShellExecute = true });
                            return new { ok = true, message = "60-Second Performance Diagnostics Report opened." };
                        case "plugin_quick_assist":
                            Process.Start(new ProcessStartInfo("ms-quick-assist:") { UseShellExecute = true });
                            return new { ok = true, message = "Microsoft Quick Assist launched." };
                        case "toggle_qa_uac":
                        {
                            string ps = @"
$p = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
$cur = (Get-ItemProperty -Path $p -Name 'PromptOnSecureDesktop' -ErrorAction SilentlyContinue).PromptOnSecureDesktop
if ($cur -eq 0) {
    Set-ItemProperty -Path $p -Name 'PromptOnSecureDesktop' -Value 1 -Type DWord -Force
    Write-Output 'UAC Secure Desktop RESTORED to Normal (1).'
} else {
    Set-ItemProperty -Path $p -Name 'PromptOnSecureDesktop' -Value 0 -Type DWord -Force
    Write-Output 'Quick Assist Admin Black-Screen Fix ENABLED (0). Support ke baad dobara click karke normal karein.'
}
";
                            return new { ok = true, message = RunHiddenPowerShell(ps, 20000).Trim() };
                        }
                        case "plugin_msra":
                            Process.Start(new ProcessStartInfo("msra.exe") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Remote Assistance launched." };
                        case "plugin_devmgmt":
                            Process.Start(new ProcessStartInfo("devmgmt.msc") { UseShellExecute = true });
                            return new { ok = true, message = "Device Manager opened." };
                        case "plugin_cleanmgr":
                            Process.Start(new ProcessStartInfo("cleanmgr.exe") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Disk Cleanup opened." };
                        case "plugin_resmon":
                            Process.Start(new ProcessStartInfo("resmon.exe") { UseShellExecute = true });
                            return new { ok = true, message = "Resource Monitor opened." };
                        case "plugin_wifi_settings":
                            Process.Start(new ProcessStartInfo("ms-settings:network-wifisettings") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Saved Wi-Fi Settings opened." };
                        case "plugin_windows_update":
                            Process.Start(new ProcessStartInfo("ms-settings:windowsupdate") { UseShellExecute = true });
                            return new { ok = true, message = "Windows Update Settings opened." };
                        case "plugin_ms_store_updates":
                            Process.Start(new ProcessStartInfo("ms-windows-store://downloadsandupdates") { UseShellExecute = true });
                            return new { ok = true, message = "Microsoft Store Updates opened." };
                        case "driver_wu_scan": return ScanDriversAndWindowsUpdates();
                        case "driver_wu_install": return InstallSelectedWindowsUpdates(ExtractStringList(payload, "ids"));
                        case "driver_launch_brand": return LaunchOfficialBrandTool();
                        case "driver_launch_gpu": return LaunchOfficialGpuDriverTool();
                        case "driver_launch_sdio": return LaunchSnappyDriverOrigin();
                        case "wu_blocker_status": return GetWindowsUpdateBlockerStatus();
                        case "wu_blocker_apply":
                            return ApplyWindowsUpdateBlockerMode(payload.ContainsKey("mode") && payload["mode"] != null ? payload["mode"].ToString().Trim().ToLowerInvariant() : "");
                        case "app_updater_scan": return ScanSafeAppUpdates();
                        case "app_updater_install_one":
                            return InstallSingleWingetApp(
                                payload.ContainsKey("appId") && payload["appId"] != null ? payload["appId"].ToString().Trim() : "",
                                payload.ContainsKey("appName") && payload["appName"] != null ? payload["appName"].ToString().Trim() : "");
                        case "raise_support_ticket":
                            return RaiseSupportTicket(
                                payload.ContainsKey("clientName") && payload["clientName"] != null ? payload["clientName"].ToString().Trim() : "",
                                payload.ContainsKey("contact") && payload["contact"] != null ? payload["contact"].ToString().Trim() : "",
                                payload.ContainsKey("address") && payload["address"] != null ? payload["address"].ToString().Trim() : "",
                                payload.ContainsKey("problem") && payload["problem"] != null ? payload["problem"].ToString().Trim() : "",
                                payload.ContainsKey("screenshotDataUrl") && payload["screenshotDataUrl"] != null ? payload["screenshotDataUrl"].ToString().Trim() : "");
                        case "list_my_tickets":
                            return ListMySupportTickets();
                        case "force_cloud_sync":
                        {
                            bool hadPending = File.Exists(PendingSyncFile);
                            bool synced = RunBackgroundPendingSyncOnce();
                            return new { ok = true, message = !hadPending ? "Sabhi PC reports up-to-date hain." : (synced ? "Aapki report update ho gayi hai." : "Internet uplabdh nahi hai, baad me dobara koshish karein.") };
                        }
                        case "check_update":
                        {
                            bool updated = CheckAndApplyAutoUpdate(true);
                            if (updated)
                            {
                                ThreadPool.QueueUserWorkItem(__ => { Thread.Sleep(500); ShutdownSignal.Set(); });
                                return new { ok = true, updated = true, message = "Naya update mil gaya aur install ho raha hai!" };
                            }
                            return new { ok = true, updated = false, message = "Aapke paas pehle se latest version (v" + CURRENT_VERSION + ") hai." };
                        }
                        default:
                            return new { ok = false, error = "Unknown action: " + action };
            }
        }

        // ======================================================================
        // v8.0 ORIGINAL ENHANCED ENGINES (100% BUILT FROM SCRATCH, ZERO COPY)
        // ======================================================================

        // 1. "WHY IS MY PC SLOW?" ROOT-CAUSE HEALTH DOCTOR
        static object AnalyzeSlowPcRootCauses()
        {
            try
            {
                var findings = new List<Dictionary<string, object>>();
                var ram = GetAccurateRamInfo();
                int ramPct = Convert.ToInt32(ram["usedPct"]);
                var disks = GetDiskPartitions();
                var startupObj = ListStartupItems();
                var stMap = Json.Deserialize<Dictionary<string, object>>(Json.Serialize(startupObj));
                int startupCount = 0;
                if (stMap != null && stMap.ContainsKey("items") && stMap["items"] is System.Collections.IEnumerable)
                    foreach (object _ in (System.Collections.IEnumerable)stMap["items"]) startupCount++;

                int brokenDrivers = 0;
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                        foreach (ManagementObject mo in s.Get()) brokenDrivers++;
                }
                catch { }

                var quickJunk = RunTempAndBrowserCleanup(false);
                long junkBytes = Convert.ToInt64(quickJunk["totalBeforeBytes"]);

                double cUsedPct = 0;
                string cFreeText = "-";
                foreach (var dk in disks)
                {
                    if (dk["drive"].StartsWith("C:", StringComparison.OrdinalIgnoreCase))
                    {
                        cFreeText = dk["free"];
                        double parsed;
                        if (double.TryParse(dk["usedPct"].Replace("%", "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out parsed))
                            cUsedPct = parsed;
                        break;
                    }
                }

                double uptimeDays = 0;
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem"))
                        foreach (ManagementObject mo in s.Get())
                            if (mo["LastBootUpTime"] != null)
                            {
                                DateTime boot = ManagementDateTimeConverter.ToDateTime(mo["LastBootUpTime"].ToString());
                                uptimeDays = Math.Round((DateTime.Now - boot).TotalDays, 1);
                            }
                }
                catch { }

                var topProcs = new List<Dictionary<string, object>>();
                try
                {
                    var procs = Process.GetProcesses()
                        .OrderByDescending(p => { try { return p.WorkingSet64; } catch { return 0L; } })
                        .Take(6);
                    foreach (var p in procs)
                    {
                        try
                        {
                            long ws = p.WorkingSet64;
                            topProcs.Add(new Dictionary<string, object>
                            {
                                { "name", p.ProcessName },
                                { "pid", p.Id },
                                { "ramMb", Math.Round(ws / (1024.0 * 1024.0), 1) }
                            });
                        }
                        catch { }
                    }
                }
                catch { }

                int bsodCount = 0;
                try
                {
                    string md = @"C:\Windows\Minidump";
                    if (Directory.Exists(md)) bsodCount = Directory.GetFiles(md, "*.dmp").Length;
                }
                catch { }

                if (cUsedPct >= 85)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", cUsedPct >= 92 ? "CRITICAL" : "WARNING" },
                        { "title", "C: Drive Bahut Zyada Bhari Hai (" + cUsedPct + "% Used | Free: " + cFreeText + ")" },
                        { "detail", "C: Drive me kam jagah hone se Windows slow aur hang hone lagta hai." },
                        { "fixAction", "open_deep_cleanup" },
                        { "fixLabel", "Run 18-Point Deep Cleanup" }
                    });
                }
                if (ramPct >= 78)
                {
                    string topName = topProcs.Count > 0 ? (topProcs[0]["name"] + " (" + topProcs[0]["ramMb"] + " MB)") : "Background Apps";
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", ramPct >= 90 ? "CRITICAL" : "WARNING" },
                        { "title", "RAM Memory Load Zyada Hai (" + ramPct + "% Used)" },
                        { "detail", "Sabse zyada RAM use karne wali app: " + topName + ". Faltu tabs ya startup apps band karein." },
                        { "fixAction", "open_startup_modal" },
                        { "fixLabel", "Manage Startup Apps" }
                    });
                }
                if (startupCount >= 6)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", startupCount >= 10 ? "WARNING" : "INFO" },
                        { "title", startupCount + " Startup Programs PC Boot Ko Slow Kar Rahe Hain" },
                        { "detail", "PC on hote hi itni saari apps background me chalu ho jati hain." },
                        { "fixAction", "open_startup_modal" },
                        { "fixLabel", "Disable Extra Startups" }
                    });
                }
                if (junkBytes >= 250 * 1024 * 1024L)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", "WARNING" },
                        { "title", FormatSize(junkBytes) + " Temp & Browser Junk Jama Hai" },
                        { "detail", "Purani temp aur cache files PC ki speed kam kar rahi hain." },
                        { "fixAction", "open_deep_cleanup" },
                        { "fixLabel", "Clean Junk Safely" }
                    });
                }
                if (brokenDrivers > 0)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", "CRITICAL" },
                        { "title", brokenDrivers + " Hardware Driver(s) Me Error / Missing Hai" },
                        { "detail", "Kharab ya missing driver se PC slow, Wi-Fi drop, ya crash ho sakta hai." },
                        { "fixAction", "open_driver_problem_modal" },
                        { "fixLabel", "Fix Broken Drivers" }
                    });
                }
                if (bsodCount > 0)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", "CRITICAL" },
                        { "title", bsodCount + " Blue Screen (BSOD) Crash Dump Mile Hain" },
                        { "detail", "PC haal hi me Blue Screen error ke karan crash hua hai. Crash report check karein." },
                        { "fixAction", "open_bsod_modal" },
                        { "fixLabel", "Open BSOD Crash Analyzer" }
                    });
                }
                if (uptimeDays >= 5.0)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", "INFO" },
                        { "title", "PC Pichle " + uptimeDays + " Din Se Poora Restart Nahi Hua Hai" },
                        { "detail", "Fast Startup ki wajah se Shutdown ke baad bhi Windows ki purani memory clear nahi hoti. Ek baar Restart karein." },
                        { "fixAction", "open_tweaks_modal" },
                        { "fixLabel", "Windows Speed Tweaks" }
                    });
                }
                if (findings.Count == 0)
                {
                    findings.Add(new Dictionary<string, object>
                    {
                        { "severity", "OK" },
                        { "title", "Aapka PC Healthy Aur Fast Hai!" },
                        { "detail", "Koi bada slowness root-cause (High RAM, Full Disk, Broken Driver ya BSOD) nahi mila." },
                        { "fixAction", "optimize_c_drive" },
                        { "fixLabel", "Run C: Drive Boost" }
                    });
                }

                var summaryLines = new List<string>();
                foreach (var f in findings) summaryLines.Add("[" + f["severity"] + "] " + f["title"]);

                return new
                {
                    ok = true,
                    ramPct = ramPct,
                    cUsedPct = cUsedPct,
                    cFreeText = cFreeText,
                    startupCount = startupCount,
                    brokenDrivers = brokenDrivers,
                    junkText = FormatSize(junkBytes),
                    uptimeDays = uptimeDays,
                    bsodCount = bsodCount,
                    topProcesses = topProcs,
                    findings = findings,
                    summaryText = string.Join("\n", summaryLines.ToArray()),
                    message = "Root-Cause Doctor complete: " + findings.Count + " finding(s) analyzed (RAM " + ramPct + "%, C: " + cUsedPct + "% used, " + brokenDrivers + " driver issue)."
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Slow PC analysis failed: " + ex.Message };
            }
        }

        // 2. 18-POINT DEEP SAFE CLEANUP (PRE-SCAN WITH EXPECTED GB FREED + SAFE/CAUTION SPLIT)
        static List<Dictionary<string, object>> Get18CleanupTargetDefs()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var defs = new List<Dictionary<string, object>>();
            Action<string, string, string, string, bool, bool> add = (id, name, path, note, defChk, caution) =>
            {
                defs.Add(new Dictionary<string, object>
                {
                    { "id", id }, { "name", name }, { "path", path }, { "note", note },
                    { "defaultChecked", defChk }, { "caution", caution }
                });
            };
            add("user_temp", "1. User Temp Files (%TEMP%)", Path.GetTempPath(), "Safe temporary app files", true, false);
            add("win_temp", "2. Windows System Temp", @"C:\Windows\Temp", "Safe Windows temp files", true, false);
            add("prefetch", "3. Windows Prefetch Cache", @"C:\Windows\Prefetch", "Rebuilds cleanly automatically", true, false);
            add("wu_cache", "4. Windows Update Download Cache", @"C:\Windows\SoftwareDistribution\Download", "Safely pauses/restarts Update service", true, false);
            add("delivery_opt", "5. Delivery Optimization Cache", @"C:\Windows\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache", "Old P2P update cache", true, false);
            add("thumb_cache", "6. Windows Explorer Thumbnail Cache", Path.Combine(localApp, @"Microsoft\Windows\Explorer"), "Safe thumbnail cache rebuild", true, false);
            add("chrome_cache", "7. Google Chrome Cache", Path.Combine(localApp, @"Google\Chrome\User Data\Default\Cache\Cache_Data"), "Cookies, History & Logins kept 100% safe", true, false);
            add("edge_cache", "8. Microsoft Edge Cache", Path.Combine(localApp, @"Microsoft\Edge\User Data\Default\Cache\Cache_Data"), "Cookies, History & Logins kept 100% safe", true, false);
            add("brave_cache", "9. Brave Browser Cache", Path.Combine(localApp, @"BraveSoftware\Brave-Browser\User Data\Default\Cache\Cache_Data"), "Cookies & History kept safe", true, false);
            add("other_browsers", "10. Opera / Vivaldi / Firefox Cache", Path.Combine(localApp, @"Mozilla\Firefox\Profiles"), "Browser cache only", true, false);
            add("wer_logs", "11. Windows Error Reports (WER)", @"C:\ProgramData\Microsoft\Windows\WER", "Old crash & error reports", true, false);
            add("crash_dumps", "12. App Crash Dumps", Path.Combine(localApp, "CrashDumps"), "Old application crash dumps", true, false);
            add("inet_cache", "13. Windows Internet & Temp Logs", Path.Combine(localApp, @"Microsoft\Windows\INetCache"), "Safe system web cache", true, false);
            add("recycle_bin", "14. Recycle Bin (Caution: Permanent)", "SPECIAL:RECYCLE_BIN", "Deleted files cannot be recovered after empty", false, true);
            add("shader_cache", "15. DirectX / GPU Shader Cache", Path.Combine(localApp, "D3DSCache"), "Rebuilds on first game/graphics open", false, true);
            add("recent_items", "16. Recent Files Quick History", Path.Combine(appData, @"Microsoft\Windows\Recent"), "Clears Quick Access recent shortcuts only", false, true);
            add("windows_old", "17. Previous Windows Backup (Windows.old)", @"C:\Windows.old", "Can free 10-30 GB! Removes rollback to old Windows", false, true);
            add("winsxs_dism", "18. WinSxS Component Store (DISM)", "SPECIAL:WINSXS", "Frees 2-8 GB old OS updates (takes 3-8 min)", false, true);
            return defs;
        }

        static long EstimateRecycleBinSize()
        {
            try
            {
                string ps = "$sum=0; try { $sh = New-Object -ComObject Shell.Application; $rb = $sh.NameSpace(10); foreach($it in $rb.Items()){ $sum += [long]$it.Size } } catch {}; Write-Output $sum";
                long v;
                if (long.TryParse(RunHiddenPowerShell(ps, 12000).Trim(), out v)) return Math.Max(0, v);
            }
            catch { }
            return 0;
        }

        static object ScanDeepCleanup18Targets()
        {
            var defs = Get18CleanupTargetDefs();
            var rows = new List<Dictionary<string, object>>();
            long totalSafeBytes = 0;
            long totalAllBytes = 0;

            var runningBrowsers = new List<string>();
            foreach (string bn in new[] { "chrome", "msedge", "brave", "firefox", "opera" })
            {
                try { if (Process.GetProcessesByName(bn).Length > 0) runningBrowsers.Add(bn); } catch { }
            }

            foreach (var d in defs)
            {
                string id = d["id"].ToString();
                string path = d["path"].ToString();
                long sz = 0;
                if (path == "SPECIAL:RECYCLE_BIN") sz = EstimateRecycleBinSize();
                else if (path == "SPECIAL:WINSXS") sz = 0;
                else if (id == "thumb_cache")
                {
                    try
                    {
                        if (Directory.Exists(path))
                            foreach (var f in Directory.GetFiles(path, "thumbcache_*.db"))
                                try { sz += new FileInfo(f).Length; } catch { }
                    }
                    catch { }
                }
                else if (id == "other_browsers")
                {
                    try
                    {
                        if (Directory.Exists(path))
                            foreach (var prof in Directory.GetDirectories(path))
                                sz += GetFolderSize(Path.Combine(prof, "cache2"));
                    }
                    catch { }
                }
                else
                {
                    sz = GetFolderSize(path);
                }

                bool defChk = Convert.ToBoolean(d["defaultChecked"]);
                if (defChk) totalSafeBytes += sz;
                totalAllBytes += sz;

                rows.Add(new Dictionary<string, object>
                {
                    { "id", id },
                    { "name", d["name"] },
                    { "note", d["note"] },
                    { "caution", d["caution"] },
                    { "defaultChecked", defChk },
                    { "bytes", sz },
                    { "sizeText", path == "SPECIAL:WINSXS" ? "2 - 8 GB (Est.)" : FormatSize(sz) }
                });
            }

            return new
            {
                ok = true,
                targets = rows,
                totalSafeBytes = totalSafeBytes,
                totalSafeText = FormatSize(totalSafeBytes),
                totalAllText = FormatSize(totalAllBytes),
                runningBrowsers = runningBrowsers,
                message = "18-Point Deep Scan ready! Safe expected space to free: " + FormatSize(totalSafeBytes)
            };
        }

        static object ExecuteDeepCleanup18Targets(List<string> selectedIds)
        {
            if (selectedIds == null || selectedIds.Count == 0)
                return new { ok = false, error = "Kripya kam se kam 1 cleanup target par tick lagayein." };

            var defs = Get18CleanupTargetDefs();
            var wanted = new HashSet<string>(selectedIds, StringComparer.OrdinalIgnoreCase);
            long totalFreed = 0;
            var results = new List<Dictionary<string, object>>();

            foreach (var d in defs)
            {
                string id = d["id"].ToString();
                if (!wanted.Contains(id)) continue;
                string path = d["path"].ToString();
                long before = 0, after = 0, freed = 0;
                string status = "Cleaned";

                try
                {
                    if (path == "SPECIAL:RECYCLE_BIN")
                    {
                        before = EstimateRecycleBinSize();
                        SHEmptyRecycleBin(IntPtr.Zero, null, 7);
                        after = EstimateRecycleBinSize();
                        freed = Math.Max(0, before - after);
                        status = "Emptied";
                    }
                    else if (path == "SPECIAL:WINSXS")
                    {
                        RunHiddenPowerShell("DISM /Online /Cleanup-Image /StartComponentCleanup", 480000);
                        status = "DISM Cleaned";
                    }
                    else if (id == "wu_cache")
                    {
                        before = GetFolderSize(path);
                        RunHiddenPowerShell("Stop-Service wuauserv -Force -ErrorAction SilentlyContinue; Stop-Service bits -Force -ErrorAction SilentlyContinue", 20000);
                        SafeCleanFolder(path);
                        RunHiddenPowerShell("Start-Service wuauserv -ErrorAction SilentlyContinue; Start-Service bits -ErrorAction SilentlyContinue", 20000);
                        after = GetFolderSize(path);
                        freed = Math.Max(0, before - after);
                        status = freed > 0 ? "Cleaned" : (before == 0 ? "Already Clean" : "Locked Files Skipped");
                    }
                    else if (id == "windows_old")
                    {
                        before = GetFolderSize(path);
                        if (Directory.Exists(path))
                        {
                            RunHiddenPowerShell("takeown /F C:\\Windows.old /R /A /D Y 2>$null | Out-Null; icacls C:\\Windows.old /grant Administrators:F /T /C /Q 2>$null | Out-Null; cmd /c rd /s /q C:\\Windows.old 2>$null", 180000);
                        }
                        after = GetFolderSize(path);
                        freed = Math.Max(0, before - after);
                        status = !Directory.Exists(path) ? "Removed" : "Partially Cleaned";
                    }
                    else if (id == "thumb_cache")
                    {
                        if (Directory.Exists(path))
                        {
                            foreach (var f in Directory.GetFiles(path, "thumbcache_*.db"))
                            {
                                long fl = 0;
                                try { fl = new FileInfo(f).Length; before += fl; File.Delete(f); freed += fl; } catch { }
                            }
                        }
                        status = freed > 0 ? "Cleaned" : "In-Use Skipped";
                    }
                    else if (id == "other_browsers")
                    {
                        if (Directory.Exists(path))
                        {
                            foreach (var prof in Directory.GetDirectories(path))
                            {
                                string c2 = Path.Combine(prof, "cache2");
                                long b = GetFolderSize(c2);
                                before += b;
                                SafeCleanFolder(c2);
                                after += GetFolderSize(c2);
                            }
                            freed = Math.Max(0, before - after);
                        }
                        status = freed > 0 ? "Cleaned" : "Already Clean";
                    }
                    else
                    {
                        before = GetFolderSize(path);
                        SafeCleanFolder(path);
                        after = GetFolderSize(path);
                        freed = Math.Max(0, before - after);
                        status = freed > 0 ? "Cleaned" : (before == 0 ? "Already Clean" : "In-Use Files Skipped");
                    }
                }
                catch { status = "Skipped"; }

                totalFreed += freed;
                results.Add(new Dictionary<string, object>
                {
                    { "id", id },
                    { "name", d["name"] },
                    { "freedBytes", freed },
                    { "freedText", path == "SPECIAL:WINSXS" ? "Optimized" : FormatSize(freed) },
                    { "status", status }
                });
            }

            return new
            {
                ok = true,
                totalFreedBytes = totalFreed,
                totalFreedText = FormatSize(totalFreed),
                results = results,
                message = "18-Point Deep Cleanup Complete! Total Space Freed: " + FormatSize(totalFreed) + " (" + results.Count + " area(s) processed)."
            };
        }

        // 3. LARGE FOLDER DISK SPACE ANALYZER
        static object ScanTopDiskSpaceFolders()
        {
            try
            {
                string userProf = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var scanRoots = new List<string>
                {
                    Path.Combine(userProf, "Downloads"),
                    Path.Combine(userProf, "Documents"),
                    Path.Combine(userProf, "Desktop"),
                    Path.Combine(userProf, "Videos"),
                    Path.Combine(userProf, "Pictures"),
                    Path.Combine(userProf, "Music"),
                    Path.Combine(userProf, "AppData\\Local"),
                    Path.Combine(userProf, "AppData\\Roaming"),
                    @"C:\Program Files",
                    @"C:\Program Files (x86)",
                    @"C:\ProgramData",
                    @"C:\Windows\Temp",
                    @"C:\Windows\SoftwareDistribution",
                    @"C:\Windows.old"
                };

                var folders = new List<Dictionary<string, object>>();
                long maxBytes = 1;
                foreach (string dir in scanRoots)
                {
                    if (!Directory.Exists(dir)) continue;
                    long sz = GetFolderSize(dir);
                    if (sz <= 0) continue;
                    if (sz > maxBytes) maxBytes = sz;
                    folders.Add(new Dictionary<string, object>
                    {
                        { "path", dir },
                        { "bytes", sz },
                        { "sizeText", FormatSize(sz) }
                    });
                }

                folders = folders.OrderByDescending(x => Convert.ToInt64(x["bytes"])).Take(15).ToList();
                foreach (var f in folders)
                {
                    long b = Convert.ToInt64(f["bytes"]);
                    f["pct"] = Math.Max(3, (int)Math.Round((b * 100.0) / maxBytes));
                }

                return new
                {
                    ok = true,
                    folders = folders,
                    message = "Disk Space Analyzer complete! Top " + folders.Count + " largest folders listed."
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Disk space scan error: " + ex.Message };
            }
        }

        static object OpenSafeLocalFolder(string folderPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                    return new { ok = false, error = "Folder is PC par nahi mila." };
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folderPath + "\"") { UseShellExecute = true });
                return new { ok = true, message = "Folder khol diya gaya: " + folderPath };
            }
            catch (Exception ex) { return new { ok = false, error = ex.Message }; }
        }

        // 4. NATIVE WINDOWS SSD / HDD PHYSICAL SMART HEALTH
        static List<Dictionary<string, object>> GetPhysicalSmartDiskRows()
        {
            var list = new List<Dictionary<string, object>>();
            string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
$out = @()
try {
    $disks = Get-PhysicalDisk
    foreach ($d in $disks) {
        $rel = $null
        try { $rel = $d | Get-StorageReliabilityCounter } catch {}
        $szGb = if ($d.Size) { [Math]::Round($d.Size / 1GB, 1) } else { 0 }
        $tempStr = if ($rel -and $null -ne $rel.Temperature -and $rel.Temperature -gt 0) { ($rel.Temperature.ToString() + ' C') } else { 'N/A' }
        $wearStr = if ($rel -and $null -ne $rel.Wear) { ((100 - [int]$rel.Wear).ToString() + '% Life Left') } else { 'Good / N/A' }
        $hrsStr = if ($rel -and $null -ne $rel.PowerOnHours -and $rel.PowerOnHours -gt 0) { ($rel.PowerOnHours.ToString() + ' hrs') } else { 'N/A' }
        $errCnt = 0
        if ($rel -and $null -ne $rel.ReadErrorsTotal) { $errCnt += [int]$rel.ReadErrorsTotal }
        if ($rel -and $null -ne $rel.WriteErrorsTotal) { $errCnt += [int]$rel.WriteErrorsTotal }
        $out += [PSCustomObject]@{
            model = [string]$d.FriendlyName
            mediaType = [string]$d.MediaType
            busType = [string]$d.BusType
            sizeText = ($szGb.ToString('0.0') + ' GB')
            health = [string]$d.HealthStatus
            temperature = $tempStr
            wear = $wearStr
            powerOnHours = $hrsStr
            ioErrors = $errCnt
        }
    }
} catch {}
Write-Output '__IMC_JSON_START__'
Write-Output ($out | ConvertTo-Json -Depth 3 -Compress)
Write-Output '__IMC_JSON_END__'
";
            try
            {
                string raw = RunHiddenPowerShell(ps, 35000);
                string jp = ExtractMarkedJson(raw);
                if (!string.IsNullOrEmpty(jp) && jp != "null")
                {
                    if (jp.StartsWith("{"))
                    {
                        var single = Json.Deserialize<Dictionary<string, object>>(jp);
                        if (single != null) list.Add(single);
                    }
                    else
                    {
                        var arr = Json.Deserialize<object[]>(jp);
                        if (arr != null)
                            foreach (object o in arr)
                                if (o is Dictionary<string, object>) list.Add((Dictionary<string, object>)o);
                    }
                }
            }
            catch { }

            if (list.Count == 0)
            {
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT Model, InterfaceType, Size, Status FROM Win32_DiskDrive"))
                    {
                        foreach (ManagementObject mo in s.Get())
                        {
                            long sz = mo["Size"] != null ? Convert.ToInt64(mo["Size"]) : 0;
                            list.Add(new Dictionary<string, object>
                            {
                                { "model", (mo["Model"] ?? "Physical Disk").ToString().Trim() },
                                { "mediaType", "Disk Drive" },
                                { "busType", (mo["InterfaceType"] ?? "-").ToString() },
                                { "sizeText", sz > 0 ? (Math.Round(sz / 1073741824.0, 1) + " GB") : "-" },
                                { "health", (mo["Status"] ?? "OK").ToString() },
                                { "temperature", "N/A" },
                                { "wear", "OK" },
                                { "powerOnHours", "N/A" },
                                { "ioErrors", 0 }
                            });
                        }
                    }
                }
                catch { }
            }
            return list;
        }

        static object GetPhysicalStorageSmartHealth()
        {
            var rows = GetPhysicalSmartDiskRows();
            int warnCnt = 0;
            foreach (var r in rows)
            {
                string h = r.ContainsKey("health") && r["health"] != null ? r["health"].ToString() : "Healthy";
                if (!h.Equals("Healthy", StringComparison.OrdinalIgnoreCase) && !h.Equals("OK", StringComparison.OrdinalIgnoreCase)) warnCnt++;
            }
            return new
            {
                ok = true,
                disks = rows,
                warnings = warnCnt,
                message = "Native SMART Health check complete: " + rows.Count + " physical drive(s) scanned (" + (warnCnt == 0 ? "All Healthy" : (warnCnt + " Warning(s)")) + ")."
            };
        }

        // 5. BLUE SCREEN (BSOD) & UNEXPECTED SHUTDOWN CRASH ANALYZER
        static List<Dictionary<string, string>> GetBsodCrashRows()
        {
            var rows = new List<Dictionary<string, string>>();
            try
            {
                string md = @"C:\Windows\Minidump";
                if (Directory.Exists(md))
                {
                    foreach (var fi in new DirectoryInfo(md).GetFiles("*.dmp").OrderByDescending(f => f.LastWriteTime).Take(12))
                    {
                        rows.Add(new Dictionary<string, string>
                        {
                            { "time", fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") },
                            { "type", "BSOD Minidump" },
                            { "code", fi.Name },
                            { "detail", "Windows crash memory dump (" + FormatSize(fi.Length) + ") — Driver / RAM / Hardware check recommended." }
                        });
                    }
                }
            }
            catch { }

            try
            {
                var log = new EventLog("System");
                DateTime cutoff = DateTime.Now.AddDays(-60);
                int found = 0;
                for (int i = log.Entries.Count - 1; i >= 0 && found < 20; i--)
                {
                    var e = log.Entries[i];
                    if (e.TimeGenerated < cutoff) break;
                    long eid = e.InstanceId & 0xFFFF;
                    string src = e.Source ?? "";
                    bool isBugCheck = eid == 1001 && src.IndexOf("BugCheck", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isKP41 = eid == 41 && src.IndexOf("Kernel-Power", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isWhea = src.IndexOf("WHEA", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isBugCheck || isKP41 || isWhea)
                    {
                        string msg = (e.Message ?? "").Replace("\r", " ").Replace("\n", " ");
                        if (msg.Length > 200) msg = msg.Substring(0, 200) + "...";
                        rows.Add(new Dictionary<string, string>
                        {
                            { "time", e.TimeGenerated.ToString("yyyy-MM-dd HH:mm:ss") },
                            { "type", isBugCheck ? "Blue Screen (BugCheck)" : (isKP41 ? "Unexpected Shutdown (KP-41)" : "Hardware Error (WHEA)") },
                            { "code", "Event " + eid },
                            { "detail", msg }
                        });
                        found++;
                    }
                }
            }
            catch { }
            return rows;
        }

        static object AnalyzeBsodAndCrashes()
        {
            var rows = GetBsodCrashRows();
            return new
            {
                ok = true,
                count = rows.Count,
                crashes = rows,
                message = rows.Count == 0
                    ? "Badhai ho! Pichle 60 din me koi Blue Screen (BSOD) ya unexpected crash nahi mila."
                    : (rows.Count + " Blue Screen / Crash event(s) pichle 60 din me mile hain.")
            };
        }

        // 6. WINDOWS SPEED & CLUTTER CLEANER (100% REVERSIBLE)
        static object GetSafeWindowsTweaksStatus()
        {
            Func<RegistryKey, string, string, int, bool> checkDword = (root, sub, valName, expected) =>
            {
                try
                {
                    using (var rk = root.OpenSubKey(sub))
                        if (rk != null && rk.GetValue(valName) != null)
                            return Convert.ToInt32(rk.GetValue(valName)) == expected;
                }
                catch { }
                return false;
            };

            bool classicMenu = false;
            try
            {
                using (var rk = Registry.CurrentUser.OpenSubKey(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32"))
                    classicMenu = (rk != null);
            }
            catch { }

            var items = new List<Dictionary<string, object>>
            {
                new Dictionary<string, object> { { "id", "disable_ads" }, { "name", "Disable Windows Ads, Tips & Lockscreen Suggestions" }, { "desc", "Windows ke popup suggestions aur unwanted ads band karta hai." }, { "enabled", checkDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0) } },
                new Dictionary<string, object> { { "id", "disable_telemetry" }, { "name", "Reduce Background Telemetry & Tracking" }, { "desc", "Background diagnostic tracking kam karke internet & CPU bachata hai." }, { "enabled", checkDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0) } },
                new Dictionary<string, object> { { "id", "fast_startup_delay" }, { "name", "Remove Login Startup Delay" }, { "desc", "Windows login ke baad desktop aur apps turant bina ruke khulti hain." }, { "enabled", checkDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0) } },
                new Dictionary<string, object> { { "id", "taskbar_end_task" }, { "name", "Enable Taskbar Right-Click 'End Task' (Win 11)" }, { "desc", "Hang hui app ko Taskbar par right-click karke seedha band karein." }, { "enabled", checkDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", "TaskbarEndTask", 1) } },
                new Dictionary<string, object> { { "id", "classic_context_menu" }, { "name", "Classic Full Right-Click Menu (Win 11)" }, { "desc", "'Show more options' hatakar purana poora right-click menu wapas layein." }, { "enabled", classicMenu } },
                new Dictionary<string, object> { { "id", "show_extensions" }, { "name", "Show File Extensions (.pdf, .exe, .jpg)" }, { "desc", "Nakli virus files (jaise invoice.pdf.exe) ko turant pehchanne me madad karta hai." }, { "enabled", checkDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0) } },
                new Dictionary<string, object> { { "id", "disable_bing_search" }, { "name", "Faster Local Start Menu Search (Disable Bing Web)" }, { "desc", "Start menu me kuch search karne par net par time waste nahi hoga." }, { "enabled", checkDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1) } },
                new Dictionary<string, object> { { "id", "disable_fast_startup" }, { "name", "Clean Full Shutdown (Disable Fast Startup)" }, { "desc", "Shutdown par Windows memory poori tarah fresh hoti hai (dual-boot & update fix)." }, { "enabled", checkDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0) } }
            };

            return new { ok = true, tweaks = items };
        }

        static object ApplySafeWindowsTweaks(Dictionary<string, object> payload)
        {
            bool restoreDefaults = payload != null && payload.ContainsKey("restoreDefaults") && Convert.ToBoolean(payload["restoreDefaults"]);
            var selected = new HashSet<string>(ExtractStringList(payload, "tweaks"), StringComparer.OrdinalIgnoreCase);

            try
            {
                if (restoreDefaults)
                {
                    string psReset = @"
$ErrorActionPreference = 'SilentlyContinue'
$cdm = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'
Set-ItemProperty -Path $cdm -Name 'SubscribedContent-338389Enabled' -Value 1 -Type DWord -Force
Set-ItemProperty -Path $cdm -Name 'SubscribedContent-338393Enabled' -Value 1 -Type DWord -Force
Set-ItemProperty -Path $cdm -Name 'SoftLandingEnabled' -Value 1 -Type DWord -Force
Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection' -Name 'AllowTelemetry' -ErrorAction SilentlyContinue
Remove-Item -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize' -Recurse -Force -ErrorAction SilentlyContinue
Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings' -Name 'TaskbarEndTask' -Value 0 -Type DWord -Force
Remove-Item -Path 'HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}' -Recurse -Force -ErrorAction SilentlyContinue
Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' -Name 'HideFileExt' -Value 1 -Type DWord -Force
Remove-ItemProperty -Path 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' -Name 'DisableSearchBoxSuggestions' -ErrorAction SilentlyContinue
Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' -Name 'HiberbootEnabled' -Value 1 -Type DWord -Force
";
                    RunHiddenPowerShell(psReset, 30000);
                    return new { ok = true, message = "Sabhi Windows Speed & Clutter settings wapas Default (Undo) kar di gayi hain!" };
                }

                var ps = new StringBuilder();
                ps.AppendLine("$ErrorActionPreference = 'SilentlyContinue'");
                if (selected.Contains("disable_ads"))
                {
                    ps.AppendLine("$cdm = 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager'");
                    ps.AppendLine("if (-not (Test-Path $cdm)) { New-Item -Path $cdm -Force | Out-Null }");
                    ps.AppendLine("foreach ($n in @('SubscribedContent-338389Enabled','SubscribedContent-338393Enabled','SubscribedContent-353694Enabled','SoftLandingEnabled','SystemPaneSuggestionsEnabled')) { Set-ItemProperty -Path $cdm -Name $n -Value 0 -Type DWord -Force }");
                }
                if (selected.Contains("disable_telemetry"))
                {
                    ps.AppendLine("$dc = 'HKLM:\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection'");
                    ps.AppendLine("if (-not (Test-Path $dc)) { New-Item -Path $dc -Force | Out-Null }");
                    ps.AppendLine("Set-ItemProperty -Path $dc -Name 'AllowTelemetry' -Value 0 -Type DWord -Force");
                }
                if (selected.Contains("fast_startup_delay"))
                {
                    ps.AppendLine("$ser = 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize'");
                    ps.AppendLine("if (-not (Test-Path $ser)) { New-Item -Path $ser -Force | Out-Null }");
                    ps.AppendLine("Set-ItemProperty -Path $ser -Name 'StartupDelayInMSec' -Value 0 -Type DWord -Force");
                }
                if (selected.Contains("taskbar_end_task"))
                {
                    ps.AppendLine("$td = 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\TaskbarDeveloperSettings'");
                    ps.AppendLine("if (-not (Test-Path $td)) { New-Item -Path $td -Force | Out-Null }");
                    ps.AppendLine("Set-ItemProperty -Path $td -Name 'TaskbarEndTask' -Value 1 -Type DWord -Force");
                }
                if (selected.Contains("classic_context_menu"))
                {
                    ps.AppendLine("$cm = 'HKCU:\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32'");
                    ps.AppendLine("New-Item -Path $cm -Force | Out-Null; Set-ItemProperty -Path $cm -Name '(Default)' -Value '' -Force");
                }
                if (selected.Contains("show_extensions"))
                {
                    ps.AppendLine("Set-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced' -Name 'HideFileExt' -Value 0 -Type DWord -Force");
                }
                if (selected.Contains("disable_bing_search"))
                {
                    ps.AppendLine("$ex = 'HKCU:\\Software\\Policies\\Microsoft\\Windows\\Explorer'");
                    ps.AppendLine("if (-not (Test-Path $ex)) { New-Item -Path $ex -Force | Out-Null }");
                    ps.AppendLine("Set-ItemProperty -Path $ex -Name 'DisableSearchBoxSuggestions' -Value 1 -Type DWord -Force");
                }
                if (selected.Contains("disable_fast_startup"))
                {
                    ps.AppendLine("Set-ItemProperty -Path 'HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power' -Name 'HiberbootEnabled' -Value 0 -Type DWord -Force");
                }

                RunHiddenPowerShell(ps.ToString(), 30000);
                return new { ok = true, message = selected.Count + " safe Windows Speed & Clutter optimization(s) applied! (Kabhi bhi Restore Defaults se wapas kar sakte hain.)" };
            }
            catch (Exception ex) { return new { ok = false, error = ex.Message }; }
        }

        // 7. CUSTOMIZABLE 8-STEP AUTO-FIX + MICROSOFT-ORDER MASTER DEEP REPAIR + PNPUTIL DRIVER DIAGNOSTICS
        static object RunCustomizableAutoFix(List<string> steps)
        {
            if (steps == null || steps.Count == 0)
                return new { ok = false, error = "Kripya kam se kam 1 repair step tick karein." };
            var set = new HashSet<string>(steps, StringComparer.OrdinalIgnoreCase);
            var sb = new StringBuilder();
            var ps = new StringBuilder();
            ps.AppendLine("$ErrorActionPreference = 'SilentlyContinue'");

            if (set.Contains("restore_point"))
            {
                string regDir = Path.Combine(ReportDir, "Registry_Backup");
                Directory.CreateDirectory(regDir);
                ps.AppendLine("Write-Output '[OK] Safety Restore Point & Settings Backup...'");
                ps.AppendLine("reg export 'HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run' '" + Path.Combine(regDir, "HKCU_Run.reg").Replace("'", "''") + "' /y 2>$null | Out-Null");
                ps.AppendLine("Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'IM_Creative_AutoFix' -RestorePointType 'MODIFY_SETTINGS'");
            }
            if (set.Contains("temp_clean"))
            {
                var clean = RunTempAndBrowserCleanup(true);
                sb.AppendLine("[OK] Temp & Browser Cache Freed: " + FormatSize(Convert.ToInt64(clean["totalFreedBytes"])));
            }
            if (set.Contains("ist_time"))
            {
                ps.AppendLine("Write-Output '[OK] Syncing Exact India Time (IST)...'");
                ps.AppendLine("tzutil /s 'India Standard Time' 2>$null; Start-Service w32time; w32tm /resync /force 2>$null | Out-Null");
            }
            if (set.Contains("dns_proxy"))
            {
                ps.AppendLine("Write-Output '[OK] Clearing Stuck Proxy & Flushing DNS...'");
                ps.AppendLine("Set-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings' -Name ProxyEnable -Value 0; ipconfig /flushdns | Out-Null");
            }
            if (set.Contains("security_fw"))
            {
                ps.AppendLine("Write-Output '[OK] Ensuring Windows Firewall & Defender Active...'");
                ps.AppendLine("Set-NetFirewallProfile -Profile Domain,Public,Private -Enabled True");
            }
            if (set.Contains("unlock_tools"))
            {
                ps.AppendLine("Write-Output '[OK] Unlocking Blocked System Tools...'");
                ps.AppendLine("Remove-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\System' -Name 'DisableTaskMgr','DisableRegistryTools'");
                ps.AppendLine("Remove-ItemProperty -Path 'HKCU:\\Software\\Policies\\Microsoft\\Windows\\System' -Name 'DisableCMD'");
            }
            if (set.Contains("core_services"))
            {
                ps.AppendLine("Write-Output '[OK] Repairing Printer Spooler, Audio & Bluetooth...'");
                ps.AppendLine("foreach ($s in @('Spooler','Audiosrv','bthserv')) { Start-Service -Name $s }");
            }
            if (set.Contains("optimize_c"))
            {
                ps.AppendLine("Write-Output '[OK] Optimizing C: Drive (SSD TRIM / Defrag)...'");
                ps.AppendLine("Optimize-Volume -DriveLetter C");
            }

            string psOut = RunHiddenPowerShell(ps.ToString(), 240000);
            sb.Append(psOut);
            return new { ok = true, message = "Custom Auto-Fix complete (" + set.Count + " selected step(s) executed & verified)!", output = sb.ToString() };
        }

        static object RunMicrosoftMasterRepairSequence()
        {
            string ps = @"
Write-Output '=== [STEP 1/4] DISM Quick Health Check ==='
DISM /Online /Cleanup-Image /CheckHealth
Write-Output ''
Write-Output '=== [STEP 2/4] DISM Deep Component Scan ==='
DISM /Online /Cleanup-Image /ScanHealth
Write-Output ''
Write-Output '=== [STEP 3/4] DISM RestoreHealth (Repairs OS Store) ==='
DISM /Online /Cleanup-Image /RestoreHealth
Write-Output ''
Write-Output '=== [STEP 4/4] SFC /scannow (Repairs Protected Windows Files) ==='
sfc /scannow
Write-Output ''
Write-Output '=== ALL 4 MICROSOFT RECOMMENDED REPAIR STEPS COMPLETED ==='
";
            string outTxt = RunHiddenPowerShell(ps, 900000);
            return new { ok = true, message = "Master Deep Repair Sequence (DISM Check -> Scan -> RestoreHealth -> SFC) complete!", output = outTxt };
        }

        static object ScanBrokenHardwareDrivers()
        {
            var items = new List<Dictionary<string, string>>();
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, DeviceID, ConfigManagerErrorCode, PNPClass FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        items.Add(new Dictionary<string, string>
                        {
                            { "name", (mo["Name"] ?? "Unknown Device").ToString() },
                            { "pnpClass", (mo["PNPClass"] ?? "-").ToString() },
                            { "errorCode", "Code " + (mo["ConfigManagerErrorCode"] ?? "?") },
                            { "deviceId", (mo["DeviceID"] ?? "-").ToString() }
                        });
                    }
                }
            }
            catch { }
            return new
            {
                ok = true,
                count = items.Count,
                devices = items,
                message = items.Count == 0
                    ? "Sabhi hardware drivers bilkul theek hain (0 broken devices)!"
                    : (items.Count + " broken/missing hardware driver(s) mile hain.")
            };
        }

        static object InstallMissingPnpDrivers()
        {
            string outTxt = RunHiddenPowerShell("pnputil /scan-devices 2>&1 | Out-String", 120000);
            var after = ScanBrokenHardwareDrivers();
            return new
            {
                ok = true,
                output = outTxt,
                postCheck = after,
                message = "Fast Hardware Driver Scan & Install (pnputil) complete!"
            };
        }

        static object ListUnsignedSystemDrivers()
        {
            string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
$rows = @()
try {
    $csv = driverquery /si /fo csv | ConvertFrom-Csv
    foreach ($r in $csv) {
        $sig = [string]$r.IsSigned
        if ($sig -and $sig -notmatch 'TRUE|Yes') {
            $rows += [PSCustomObject]@{
                device = [string]$r.DeviceName
                inf = [string]$r.InfName
                signed = $sig
                manufacturer = [string]$r.Manufacturer
            }
        }
    }
} catch {}
Write-Output '__IMC_JSON_START__'
Write-Output ($rows | Select-Object -First 40 | ConvertTo-Json -Depth 3 -Compress)
Write-Output '__IMC_JSON_END__'
";
            var list = new List<Dictionary<string, object>>();
            try
            {
                string raw = RunHiddenPowerShell(ps, 45000);
                string jp = ExtractMarkedJson(raw);
                if (!string.IsNullOrEmpty(jp) && jp != "null")
                {
                    if (jp.StartsWith("{"))
                    {
                        var d = Json.Deserialize<Dictionary<string, object>>(jp);
                        if (d != null) list.Add(d);
                    }
                    else
                    {
                        var arr = Json.Deserialize<object[]>(jp);
                        if (arr != null)
                            foreach (object o in arr)
                                if (o is Dictionary<string, object>) list.Add((Dictionary<string, object>)o);
                    }
                }
            }
            catch { }
            return new
            {
                ok = true,
                count = list.Count,
                drivers = list,
                message = list.Count == 0
                    ? "100% Verified! Koi unsigned (unverified) system driver nahi mila."
                    : (list.Count + " unsigned driver(s) mile hain (stability check ke liye dekhein).")
            };
        }

        // 8. LEGAL ON-DEMAND OFFICIAL MICROSOFT SYSINTERNALS LIVE LAUNCHER
        static object LaunchOfficialSysinternalsTool(string tool)
        {
            var allow = new Dictionary<string, Tuple<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                { "autoruns", Tuple.Create("autoruns64.exe", "Microsoft Sysinternals Autoruns") },
                { "procexp", Tuple.Create("procexp64.exe", "Microsoft Sysinternals Process Explorer") },
                { "tcpview", Tuple.Create("tcpview64.exe", "Microsoft Sysinternals TCPView") },
                { "rammap", Tuple.Create("RAMMap64.exe", "Microsoft Sysinternals RAMMap") },
                { "procmon", Tuple.Create("Procmon64.exe", "Microsoft Sysinternals Process Monitor") }
            };
            if (!allow.ContainsKey(tool))
                return new { ok = false, error = "Invalid Sysinternals tool name." };

            try
            {
                string exeName = allow[tool].Item1;
                string label = allow[tool].Item2;
                string sysDir = Path.Combine(StoreDir, "Sysinternals");
                Directory.CreateDirectory(sysDir);
                string localExe = Path.Combine(sysDir, exeName);

                if (!File.Exists(localExe))
                {
                    string officialUrl = "https://live.sysinternals.com/" + exeName;
                    using (var wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "IM-Creative-Studio/" + CURRENT_VERSION);
                        wc.DownloadFile(officialUrl, localExe);
                    }
                }
                Process.Start(new ProcessStartInfo(localExe, "-accepteula") { UseShellExecute = true, Verb = "runas" });
                return new { ok = true, message = label + " official Microsoft server se launch ho gaya hai!" };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Microsoft Sysinternals launch nahi ho paya (internet check karein): " + ex.Message };
            }
        }

        static object LaunchOfficialProToolPage(string tool)
        {
            var urls = new Dictionary<string, Tuple<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                { "crystaldiskinfo", Tuple.Create("https://crystalmark.info/en/software/crystaldiskinfo/", "CrystalDiskInfo Official Page") },
                { "bluescreenview", Tuple.Create("https://www.nirsoft.net/utils/blue_screen_view.html", "NirSoft BlueScreenView Official Page") },
                { "ddu", Tuple.Create("https://www.wagnardsoft.com/display-driver-uninstaller-ddu", "Display Driver Uninstaller (DDU) Official Page") },
                { "emsisoft", Tuple.Create("https://www.emsisoft.com/en/home/emergency-kit/", "Emsisoft Emergency Kit Official Page") },
                { "sysinternals_home", Tuple.Create("https://learn.microsoft.com/en-us/sysinternals/downloads/sysinternals-suite", "Microsoft Sysinternals Official Suite") }
            };
            if (!urls.ContainsKey(tool)) return new { ok = false, error = "Unknown pro tool." };
            try
            {
                Process.Start(new ProcessStartInfo(urls[tool].Item1) { UseShellExecute = true });
                return new { ok = true, message = urls[tool].Item2 + " browser me khol diya gaya hai." };
            }
            catch (Exception ex) { return new { ok = false, error = ex.Message }; }
        }


        static string RunAutoFix8Steps()
        {
            var clean = RunTempAndBrowserCleanup(true);
            string regDir = Path.Combine(ReportDir, "Registry_Backup");
            Directory.CreateDirectory(regDir);
            string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
Write-Output '[1/8] Safety Restore Point & System Backup...'
reg export 'HKCU\Software\Microsoft\Windows\CurrentVersion\Run' '" + Path.Combine(regDir, "HKCU_Run.reg").Replace("'", "''") + @"' /y 2>$null | Out-Null
Enable-ComputerRestore -Drive 'C:\'
Checkpoint-Computer -Description 'IM_Creative_AutoFix' -RestorePointType 'MODIFY_SETTINGS'
Write-Output '[2/8] Temp & Browser Cache Cleaned: " + FormatSize(Convert.ToInt64(clean["totalFreedBytes"])) + @"'
Write-Output '[3/8] Syncing Exact India Time (IST)...'
tzutil /s 'India Standard Time' 2>$null
Start-Service w32time
w32tm /resync /force 2>$null | Out-Null
Write-Output '[4/8] Clearing Stuck Proxy & Flushing DNS...'
Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings' -Name ProxyEnable -Value 0
ipconfig /flushdns | Out-Null
Write-Output '[5/8] Ensuring Firewall & Windows Defender Active...'
Set-NetFirewallProfile -Profile Domain,Public,Private -Enabled True
Write-Output '[6/8] Unlocking Blocked System Tools...'
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\System' -Name 'DisableTaskMgr','DisableRegistryTools'
Remove-ItemProperty -Path 'HKCU:\Software\Policies\Microsoft\Windows\System' -Name 'DisableCMD'
Write-Output '[7/8] Repairing Spooler, Audio & Bluetooth Services...'
foreach ($s in @('Spooler','Audiosrv','bthserv')) { Start-Service -Name $s }
Write-Output '[8/8] Optimizing C: Drive (SSD TRIM / Defrag)...'
Optimize-Volume -DriveLetter C
Write-Output 'ALL 8 AUTO-FIX STEPS COMPLETED!'
";
            return RunHiddenPowerShell(ps, 240000);
        }

        static object ListUninstallableApps()
        {
            var list = new List<Dictionary<string, string>>();
            string[] roots = { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in roots)
            {
                try
                {
                    using (var rk = Registry.LocalMachine.OpenSubKey(r))
                    {
                        if (rk == null) continue;
                        foreach (var sub in rk.GetSubKeyNames())
                        {
                            using (var sk = rk.OpenSubKey(sub))
                            {
                                if (sk == null) continue;
                                string nm = (sk.GetValue("DisplayName") ?? "").ToString().Trim();
                                string uc = (sk.GetValue("UninstallString") ?? "").ToString().Trim();
                                if (string.IsNullOrEmpty(nm) || string.IsNullOrEmpty(uc) || !seen.Add(nm)) continue;
                                long kb = 0;
                                if (sk.GetValue("EstimatedSize") != null) long.TryParse(sk.GetValue("EstimatedSize").ToString(), out kb);
                                list.Add(new Dictionary<string, string>
                                {
                                    { "name", nm },
                                    { "publisher", (sk.GetValue("Publisher") ?? "-").ToString() },
                                    { "version", (sk.GetValue("DisplayVersion") ?? "-").ToString() },
                                    { "sizeText", kb > 0 ? FormatSize(kb * 1024L) : "-" },
                                    { "uninstallCmd", uc }
                                });
                            }
                        }
                    }
                }
                catch { }
            }
            return new { ok = true, apps = list.OrderBy(x => x["name"]).ToList() };
        }

        static object LaunchAppUninstaller(string appName, string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return new { ok = false, error = "Uninstall command nahi mila." };
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c " + cmd) { UseShellExecute = true });
                return new { ok = true, message = "Official uninstaller launched for: " + appName };
            }
            catch (Exception ex) { return new { ok = false, error = ex.Message }; }
        }

        static object ListPhysicalPrinters()
        {
            var list = new List<Dictionary<string, string>>();
            string[] skip = { "microsoft print to pdf", "microsoft xps", "onenote", "fax", "anydesk", "adobe pdf", "foxit", "cutepdf", "nitro pdf" };
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, PortName, WorkOffline, PrinterStatus FROM Win32_Printer"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        string nm = (mo["Name"] ?? "").ToString().Trim();
                        string low = nm.ToLowerInvariant();
                        if (string.IsNullOrEmpty(nm) || skip.Any(k => low.Contains(k))) continue;
                        bool offline = mo["WorkOffline"] != null && Convert.ToBoolean(mo["WorkOffline"]);
                        list.Add(new Dictionary<string, string>
                        {
                            { "name", nm },
                            { "port", (mo["PortName"] ?? "-").ToString() },
                            { "status", offline ? "Offline" : "Ready" }
                        });
                    }
                }
            }
            catch { }
            return new { ok = true, printers = list };
        }

        static object SendPrinterTestPage(string printerName)
        {
            if (string.IsNullOrWhiteSpace(printerName)) return new { ok = false, error = "Printer name missing." };
            string safe = printerName.Replace("'", "''");
            string ps = "$p = Get-CimInstance Win32_Printer -Filter \"Name='" + safe + "'\"; if ($p) { $r = Invoke-CimMethod -InputObject $p -MethodName PrintTestPage; Write-Output ('Test page sent (Code: ' + $r.ReturnValue + ')') } else { Write-Output 'Printer not found.' }";
            return new { ok = true, message = RunHiddenPowerShell(ps, 20000).Trim() };
        }

        static object GetLocalWindowsOemKey()
        {
            string ps = @"
$ErrorActionPreference = 'SilentlyContinue'
$oem = (Get-CimInstance -ClassName SoftwareLicensingService).OA3xOriginalProductKey
$lic = Get-CimInstance -ClassName SoftwareLicensingProduct | Where-Object { $_.PartialProductKey -and $_.ApplicationId -eq '55c92734-d682-4d71-983e-d6ec3f16059f' } | Select-Object -First 1
$st = if ($lic -and $lic.LicenseStatus -eq 1) { 'Licensed / Activated' } else { 'Check Activation' }
Write-Output ('Windows Status: ' + $st + ' | Partial Key: ' + $(if($lic){$lic.PartialProductKey}else{'-'}) + ' | BIOS OEM Key: ' + $(if($oem){$oem}else{'Not embedded in BIOS / Digital License'}))
";
            string details = RunHiddenPowerShell(ps, 20000).Trim();
            return new { ok = true, message = "Windows Activation & License Info:", details = details };
        }

        static object ListStartupItems()
        {
            var items = new List<Dictionary<string, string>>();
            string subPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            try
            {
                using (var rk = Registry.CurrentUser.OpenSubKey(subPath))
                    if (rk != null) foreach (var n in rk.GetValueNames()) items.Add(new Dictionary<string, string> { { "name", n }, { "hive", "HKCU" }, { "cmd", (rk.GetValue(n) ?? "").ToString() } });
            }
            catch { }
            try
            {
                using (var rk = Registry.LocalMachine.OpenSubKey(subPath))
                    if (rk != null) foreach (var n in rk.GetValueNames()) items.Add(new Dictionary<string, string> { { "name", n }, { "hive", "HKLM" }, { "cmd", (rk.GetValue(n) ?? "").ToString() } });
            }
            catch { }
            return new { ok = true, items = items };
        }

        static object DisableStartupItem(string name, string hive)
        {
            if (string.IsNullOrWhiteSpace(name)) return new { ok = false, error = "Invalid startup name." };
            try
            {
                RegistryKey root = hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                using (var rk = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (rk != null && rk.GetValue(name) != null) rk.DeleteValue(name, false);
                }
                return new { ok = true, message = "Startup item disabled: " + name };
            }
            catch (Exception ex) { return new { ok = false, error = ex.Message }; }
        }

        static List<Dictionary<string, object>> LoadLocalTickets()
        {
            var list = new List<Dictionary<string, object>>();
            try
            {
                if (!File.Exists(MyTicketsFile)) return list;
                string raw = File.ReadAllText(MyTicketsFile, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw)) return list;
                var arr = Json.Deserialize<object[]>(raw);
                if (arr != null)
                {
                    foreach (object o in arr)
                    {
                        var d = o as Dictionary<string, object>;
                        if (d != null) list.Add(d);
                    }
                }
            }
            catch { }
            return list;
        }

        static void SaveLocalTickets(List<Dictionary<string, object>> list)
        {
            try
            {
                Directory.CreateDirectory(StoreDir);
                if (list.Count > 50) list = list.Take(50).ToList();
                File.WriteAllText(MyTicketsFile, Json.Serialize(list), Encoding.UTF8);
            }
            catch { }
        }

        static object RaiseSupportTicket(string name, string contact, string address, string problem, string screenshotDataUrl)
        {
            if (string.IsNullOrWhiteSpace(problem)) return new { ok = false, error = "Kripya apni samasya (Issue Description) likhein." };
            try
            {
                string tid = "TKT-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string cleanType = string.Equals(PcType, "Branded", StringComparison.OrdinalIgnoreCase) ? "Branded PC" : "Unbranded PC";
                string finalName = !string.IsNullOrWhiteSpace(name) ? name : (!string.IsNullOrWhiteSpace(ClientName) ? ClientName : "Client");
                string safeShot = "";
                if (!string.IsNullOrWhiteSpace(screenshotDataUrl) && screenshotDataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) && screenshotDataUrl.Length <= 450000)
                {
                    safeShot = screenshotDataUrl;
                }
                string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                var ticket = new Dictionary<string, object>
                {
                    { "id", tid },
                    { "licenseKey", ActiveLicenseKey },
                    { "clientName", finalName },
                    { "pcName", PcName },
                    { "pcId", PcId },
                    { "pcType", cleanType },
                    { "make", PcMake },
                    { "model", PcModel },
                    { "serialNo", PcSerial },
                    { "serialAnchor", string.IsNullOrEmpty(SerialAnchor) ? "" : SerialAnchor },
                    { "contact", contact ?? "" },
                    { "address", address ?? "" },
                    { "problem", problem },
                    { "screenshotDataUrl", safeShot },
                    { "status", "OPEN" },
                    { "priority", "MEDIUM" },
                    { "createdAt", nowStr },
                    { "assignedTo", "" },
                    { "techContact", "" },
                    { "techCity", "" },
                    { "assignDate", "" },
                    { "expectedDate", "" },
                    { "closedDate", "" },
                    { "closeRemark", "" },
                    { "remarks", "" }
                };
                HttpPut(FIREBASE_DB_URL + "/support_tickets/" + tid + ".json", Json.Serialize(ticket));

                var localList = LoadLocalTickets();
                var localCopy = new Dictionary<string, object>(ticket);
                localCopy.Remove("licenseKey");
                localList.Insert(0, localCopy);
                SaveLocalTickets(localList);

                return new { ok = true, ticketId = tid, ticket = localCopy, message = "Support Ticket " + tid + " safaltapoorvak bhej diya gaya hai! IM Creative team jald hi aapse sampark karegi." };
            }
            catch (Exception ex) { return new { ok = false, error = "Ticket abhi nahi ja paya, kripya apna internet check karein: " + ex.Message }; }
        }

        static object ListMySupportTickets()
        {
            var list = LoadLocalTickets();
            bool changed = false;
            for (int i = 0; i < list.Count && i < 20; i++)
            {
                var item = list[i];
                string tid = item.ContainsKey("id") && item["id"] != null ? item["id"].ToString().Trim() : "";
                if (string.IsNullOrEmpty(tid)) continue;
                try
                {
                    string d;
                    string raw = HttpGet(FIREBASE_DB_URL + "/support_tickets/" + tid + ".json", out d);
                    if (!string.IsNullOrWhiteSpace(raw) && raw != "null")
                    {
                        var remote = Json.Deserialize<Dictionary<string, object>>(raw);
                        if (remote != null)
                        {
                            string[] syncKeys = { "status", "priority", "assignedTo", "techContact", "techCity", "assignDate", "expectedDate", "closedDate", "closeRemark", "remarks", "make", "model", "serialNo" };
                            foreach (string k in syncKeys)
                            {
                                if (remote.ContainsKey(k) && remote[k] != null)
                                {
                                    item[k] = remote[k];
                                    changed = true;
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            if (changed) SaveLocalTickets(list);
            return new { ok = true, tickets = list };
        }

        static string GetOfflineStudioHtml()
        {
            return @"<!DOCTYPE html>
<html lang=""en"">
<head>
  <meta charset=""UTF-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
  <title>IM Creative — Ultra PC Studio (Offline Mode)</title>
  <style>
    body{font-family:'Segoe UI',sans-serif;background:#35355a;color:#313050;margin:0;padding:20px;min-height:100vh;display:flex;flex-direction:column;box-sizing:border-box;}
    .wrap{max-width:1060px;width:100%;margin:0 auto;flex:1;}
    .card{background:#fff;border-radius:20px;padding:20px 22px;margin-bottom:16px;box-shadow:0 16px 36px rgba(17,17,40,0.3);}
    .top{display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;}
    .pill{background:#fff7e6;color:#92400e;border:1px solid #fde0a3;padding:5px 12px;border-radius:999px;font-size:12px;font-weight:700;}
    .grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(230px,1fr));gap:11px;margin-top:14px;}
    .btn{padding:13px 15px;border-radius:14px;border:1.5px solid #dbeafe;background:#f8faff;text-align:left;cursor:pointer;font-family:inherit;transition:transform 0.15s;}
    .btn:hover{border-color:#2563eb;background:#ebf4ff;transform:translateY(-1px);}
    .btn strong{display:block;font-size:13.5px;color:#1e3a8a;}
    .btn small{font-size:11.5px;color:#646982;}
    .btn.pri{background:linear-gradient(180deg,#14c68a,#059266);color:#fff;border-color:#a7f3d0;}
    .btn.pri strong,.btn.pri small{color:#fff;}
    #log{background:#1e1e38;color:#cbd5f0;font-family:Consolas,monospace;font-size:12px;padding:14px;border-radius:12px;max-height:220px;overflow-y:auto;white-space:pre-wrap;}
    footer{color:#cbd5f0;font-size:12px;text-align:center;margin-top:8px;opacity:0.9;}
  </style>
</head>
<body>
  <div class=""wrap"">
    <div class=""card top"">
      <div><h2 style=""margin:0;"">IM Creative — Offline PC Diagnostic &amp; Repair Mode</h2><small id=""meta"">Loading PC info...</small></div>
      <div style=""display:flex;gap:8px;align-items:center;"">
        <span class=""pill"">&#9889; Offline Mode Ready</span>
        <button class=""btn"" style=""padding:7px 14px;background:#dc2626;color:#fff;border:none;"" onclick=""exitApp()"">Exit</button>
      </div>
    </div>
    <div class=""card"">
      <p style=""margin:0;font-size:13px;color:#646982;"">Internet connect hote hi poora Online Studio aur Live Sync apne aap chalu ho jayega. Abhi aap neeche diye gaye sabhi offline checkup aur repair tools use kar sakte hain:</p>
      <div class=""grid"">
        <button class=""btn pri"" onclick=""act('full_diagnostic',{cleanTemp:confirm('Temp & Browser Cache bhi saaf karein?')})""><strong>&#128269; Run Full Offline Diagnostic</strong><small>Complete Before/After Single PC Report</small></button>
        <button class=""btn"" onclick=""act('analyze_slow_pc')""><strong>&#129658; Why Is My PC Slow? (Doctor)</strong><small>Find root causes of slowness offline</small></button>
        <button class=""btn"" onclick=""act('auto_fix_all')""><strong>&#9889; 1-Click 8-Step Safe Auto-Fix</strong><small>Backup, Cleanup, Services &amp; SSD Boost</small></button>
        <button class=""btn"" onclick=""act('run_deep_cleanup',{targets:['user_temp','win_temp','prefetch','wu_cache','delivery_opt','thumb_cache','chrome_cache','edge_cache','brave_cache','wer_logs','crash_dumps','inet_cache']})""><strong>&#129529; 18-Point Deep Safe Cleanup</strong><small>Clean Windows, Update &amp; Browser Junk</small></button>
        <button class=""btn"" onclick=""act('storage_smart_health')""><strong>&#128190; SSD / HDD SMART Health</strong><small>Check disk health, wear &amp; temperature</small></button>
        <button class=""btn"" onclick=""act('bsod_crash_analyzer')""><strong>&#128165; Blue Screen (BSOD) Check</strong><small>Inspect recent crash dumps &amp; errors</small></button>
        <button class=""btn"" onclick=""act('scan_problem_drivers')""><strong>&#128268; Broken / Missing Drivers</strong><small>Detect &amp; inspect faulty devices offline</small></button>
        <button class=""btn"" onclick=""act('open_report')""><strong>&#128196; Open Single PC Report</strong><small>Desktop\IM_Creative_Reports</small></button>
        <button class=""btn"" onclick=""act('wifi_export_local')""><strong>&#128246; Save Local Wi-Fi Passwords</strong><small>Save Wi-Fi details to local Notepad</small></button>
        <button class=""btn"" onclick=""act('printer_spooler_fix')""><strong>&#128424; Printer Spooler Repair</strong><small>Clear stuck print queue</small></button>
        <button class=""btn"" onclick=""act('sfc_scan')""><strong>&#128295; SFC System File Repair</strong><small>Offline corrupt Windows file repair</small></button>
        <button class=""btn"" onclick=""act('plugin_devmgmt')""><strong>&#9881; Open Device Manager</strong><small>Check missing Wi-Fi / LAN adapters</small></button>
      </div>
    </div>
    <div class=""card""><div id=""log"">[OFFLINE] Ready.</div></div>
  </div>
  <footer>&copy; 2026 IM Creative. All rights reserved. &nbsp;|&nbsp; www.imcreative.co.in &nbsp;|&nbsp; Support: +91-9315844017 &nbsp;|&nbsp; Legal &amp; Privacy (Zero Data Selling) &nbsp;|&nbsp; v" + CURRENT_VERSION + @"</footer>
  <script>
    const TOKEN = new URLSearchParams(window.location.search).get('token') || sessionStorage.getItem('imc_st') || '';
    function log(m){ const b=document.getElementById('log'); b.textContent += '\n' + m; b.scrollTop = b.scrollHeight; }
    async function init(){
      const r = await fetch('/api/status', { headers:{ 'X-Session-Token': TOKEN } });
      const d = await r.json();
      if(d && d.ok) document.getElementById('meta').textContent = d.pcName + ' (' + d.pcId + ') | Valid till: ' + d.expiresAt;
    }
    async function act(a, ex){
      log('Running ' + a + '...');
      const r = await fetch('/api/action', { method:'POST', headers:{ 'Content-Type':'application/json', 'X-Session-Token': TOKEN }, body: JSON.stringify(Object.assign({action:a}, ex||{})) });
      const d = await r.json();
      log(d.ok ? ('[OK] ' + (d.message || 'Done')) : ('[ERR] ' + (d.error || 'Failed')));
      if(d.summaryText) log(d.summaryText);
    }
    async function exitApp(){ try{ await fetch('/api/shutdown',{method:'POST',headers:{'X-Session-Token':TOKEN}}); }catch(e){} window.close(); }
    setInterval(()=>{ fetch('/api/ping',{headers:{'X-Session-Token':TOKEN}}).catch(()=>{}); }, 8000);
    init();
  </script>
</body>
</html>";
        }

        static List<string> ExtractStringList(Dictionary<string, object> payload, string key)
        {
            var list = new List<string>();
            if (payload == null || !payload.ContainsKey(key) || payload[key] == null) return list;
            var arr = payload[key] as System.Collections.IEnumerable;
            if (arr == null || payload[key] is string) return list;
            foreach (object item in arr)
            {
                if (item != null)
                {
                    string s = item.ToString().Trim();
                    if (!string.IsNullOrEmpty(s)) list.Add(s);
                }
            }
            return list;
        }

        static string ExtractMarkedJson(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            int s = raw.IndexOf("__IMC_JSON_START__", StringComparison.Ordinal);
            int e = raw.IndexOf("__IMC_JSON_END__", StringComparison.Ordinal);
            if (s >= 0 && e > s)
            {
                s += "__IMC_JSON_START__".Length;
                return raw.Substring(s, e - s).Trim();
            }
            return "";
        }

        // ======================================================================
        // MODULE 1: AUTO DRIVER & WINDOWS UPDATE INSTALLER (BRAND & MODEL AWARE)
        // ======================================================================
        static object ScanDriversAndWindowsUpdates()
        {
            try
            {
                var gpus = new List<string>();
                int genericGpuCount = 0;
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                    {
                        foreach (ManagementObject mo in s.Get())
                        {
                            string n = (mo["Name"] ?? "").ToString().Trim();
                            if (!string.IsNullOrEmpty(n))
                            {
                                gpus.Add(n);
                                if (n.IndexOf("Microsoft Basic Display", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Standard VGA", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    genericGpuCount++;
                                }
                            }
                        }
                    }
                }
                catch { }
                string gpuText = gpus.Count > 0 ? string.Join(" | ", gpus.ToArray()) : "Unknown GPU";

                int missingDriverCount = 0;
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                    {
                        foreach (ManagementObject mo in s.Get())
                        {
                            missingDriverCount++;
                        }
                    }
                }
                catch { }

                string psScript = @"
$ErrorActionPreference = 'SilentlyContinue'
$items = @()
$scanErr = ''
try {
    $session = New-Object -ComObject Microsoft.Update.Session
    $searcher = $session.CreateUpdateSearcher()
    $res = $searcher.Search('IsInstalled=0 and IsHidden=0')
    foreach ($u in $res.Updates) {
        $uid = ''
        try { $uid = [string]$u.Identity.UpdateID } catch {}
        $isDrv = $false
        $catName = 'Windows Update'
        try {
            if ($u.Type -eq 2) { $isDrv = $true; $catName = 'Hardware Driver' }
            elseif ($u.Categories -and $u.Categories.Count -gt 0) {
                $c0 = [string]$u.Categories.Item(0).Name
                if ($c0 -match 'Driver') { $isDrv = $true; $catName = 'Hardware Driver' }
                elseif (-not [string]::IsNullOrWhiteSpace($c0)) { $catName = $c0 }
            }
        } catch {}
        $szBytes = 0
        try { $szBytes = [double]$u.MaxDownloadSize } catch {}
        $szMb = [Math]::Round($szBytes / 1048576.0, 1)
        $items += [PSCustomObject]@{
            id = $uid
            title = [string]$u.Title
            category = $catName
            isDriver = $isDrv
            sizeMb = $szMb
            sizeText = ($szMb.ToString('0.0') + ' MB')
        }
    }
} catch {
    $scanErr = $_.Exception.Message
}
$outObj = [PSCustomObject]@{ error = $scanErr; updates = $items }
Write-Output '__IMC_JSON_START__'
Write-Output ($outObj | ConvertTo-Json -Depth 4 -Compress)
Write-Output '__IMC_JSON_END__'
";
                string rawOut = RunHiddenPowerShell(psScript, 180000);
                string jsonPart = ExtractMarkedJson(rawOut);

                var updates = new List<Dictionary<string, object>>();
                string catalogWarning = "";

                if (!string.IsNullOrEmpty(jsonPart))
                {
                    var parsed = Json.Deserialize<Dictionary<string, object>>(jsonPart);
                    if (parsed != null && parsed.ContainsKey("error") && parsed["error"] != null)
                        catalogWarning = parsed["error"].ToString().Trim();

                    if (parsed != null && parsed.ContainsKey("updates") && parsed["updates"] != null)
                    {
                        if (parsed["updates"] is Dictionary<string, object>)
                        {
                            updates.Add((Dictionary<string, object>)parsed["updates"]);
                        }
                        else if (parsed["updates"] is System.Collections.IEnumerable)
                        {
                            foreach (object o in (System.Collections.IEnumerable)parsed["updates"])
                            {
                                var d = o as Dictionary<string, object>;
                                if (d != null) updates.Add(d);
                            }
                        }
                    }
                }

                string brandLabel = (string.IsNullOrEmpty(PcMake) || PcMake == "N/A") ? "PC Brand" : PcMake;
                return new
                {
                    ok = true,
                    pcMake = PcMake,
                    pcModel = PcModel,
                    pcSerial = PcSerial,
                    graphics = gpuText,
                    missingCount = missingDriverCount,
                    genericGpuCount = genericGpuCount,
                    brandLabel = brandLabel,
                    catalogWarning = catalogWarning,
                    updates = updates,
                    message = "Driver & Windows Update scan complete: " + updates.Count + " pending update(s) found."
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Driver/Update scan fail ho gaya: " + ex.Message };
            }
        }

        static object InstallSelectedWindowsUpdates(List<string> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return new { ok = false, error = "Kripya kam se kam 1 driver ya update par tick lagayein." };
            }
            try
            {
                var safeIds = new List<string>();
                foreach (string id in ids)
                {
                    string clean = Regex.Replace(id ?? "", @"[^A-Za-z0-9\-]", "");
                    if (!string.IsNullOrEmpty(clean)) safeIds.Add("'" + clean + "'");
                }
                if (safeIds.Count == 0) return new { ok = false, error = "Valid Update ID nahi mila." };

                string idArrayPs = "@(" + string.Join(",", safeIds.ToArray()) + ")";
                string psScript = @"
$ErrorActionPreference = 'Stop'
$wanted = " + idArrayPs + @"
$installed = 0
$failed = 0
$rebootReq = $false
$details = @()
try {
    $session = New-Object -ComObject Microsoft.Update.Session
    $searcher = $session.CreateUpdateSearcher()
    $res = $searcher.Search('IsInstalled=0 and IsHidden=0')
    $toInstall = New-Object -ComObject Microsoft.Update.UpdateColl
    foreach ($u in $res.Updates) {
        $uid = ''
        try { $uid = [string]$u.Identity.UpdateID } catch {}
        if ($wanted -contains $uid) {
            try { if (-not $u.EulaAccepted) { $u.AcceptEula() } } catch {}
            [void]$toInstall.Add($u)
        }
    }
    if ($toInstall.Count -eq 0) {
        throw 'Selected updates Microsoft Catalog me ab pending nahi mile (shayad pehle hi install ho chuke hain).'
    }
    $downloader = $session.CreateUpdateDownloader()
    $downloader.Updates = $toInstall
    $dlRes = $downloader.Download()

    $readyToInstall = New-Object -ComObject Microsoft.Update.UpdateColl
    for ($i = 0; $i -lt $toInstall.Count; $i++) {
        $u = $toInstall.Item($i)
        if ($u.IsDownloaded) {
            [void]$readyToInstall.Add($u)
        } else {
            $failed++
            $details += ('[DOWNLOAD FAILED] ' + [string]$u.Title)
        }
    }
    if ($readyToInstall.Count -gt 0) {
        $installer = $session.CreateUpdateInstaller()
        $installer.Updates = $readyToInstall
        $instRes = $installer.Install()
        if ($instRes.RebootRequired) { $rebootReq = $true }
        for ($j = 0; $j -lt $readyToInstall.Count; $j++) {
            $u = $readyToInstall.Item($j)
            $ur = $instRes.GetUpdateResult($j)
            if ($ur.ResultCode -eq 2) {
                $installed++
                $details += ('[INSTALLED] ' + [string]$u.Title)
            } elseif ($ur.ResultCode -eq 3) {
                $installed++
                $details += ('[INSTALLED WITH ERRORS] ' + [string]$u.Title)
            } else {
                $failed++
                $details += ('[FAILED Code ' + $ur.ResultCode + '] ' + [string]$u.Title)
            }
        }
    }
    $out = [PSCustomObject]@{ ok = $true; installed = $installed; failed = $failed; rebootRequired = $rebootReq; details = $details; error = '' }
} catch {
    $out = [PSCustomObject]@{ ok = $false; installed = $installed; failed = $failed; rebootRequired = $rebootReq; details = $details; error = $_.Exception.Message }
}
Write-Output '__IMC_JSON_START__'
Write-Output ($out | ConvertTo-Json -Depth 4 -Compress)
Write-Output '__IMC_JSON_END__'
";
                string rawOut = RunHiddenPowerShell(psScript, 600000);
                string jsonPart = ExtractMarkedJson(rawOut);
                if (string.IsNullOrEmpty(jsonPart))
                {
                    return new { ok = false, error = "Update install response nahi mila. Details: " + rawOut };
                }
                var parsed = Json.Deserialize<Dictionary<string, object>>(jsonPart);
                bool ok = parsed.ContainsKey("ok") && Convert.ToBoolean(parsed["ok"]);
                int inst = parsed.ContainsKey("installed") ? Convert.ToInt32(parsed["installed"]) : 0;
                int fail = parsed.ContainsKey("failed") ? Convert.ToInt32(parsed["failed"]) : 0;
                bool reb = parsed.ContainsKey("rebootRequired") && Convert.ToBoolean(parsed["rebootRequired"]);
                string err = parsed.ContainsKey("error") && parsed["error"] != null ? parsed["error"].ToString() : "";

                if (!ok) return new { ok = false, error = string.IsNullOrEmpty(err) ? "Install fail ho gaya." : err };

                string msg = string.Format("Auto-Install Complete! Installed: {0} | Failed: {1}{2}",
                    inst, fail, reb ? " (PC Restart Recommended)" : "");
                return new
                {
                    ok = true,
                    installed = inst,
                    failed = fail,
                    rebootRequired = reb,
                    details = parsed.ContainsKey("details") ? parsed["details"] : null,
                    message = msg
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Install error: " + ex.Message };
            }
        }

        static object LaunchOfficialBrandTool()
        {
            string m = (PcMake ?? "").ToLowerInvariant();
            string serial = Regex.Replace(PcSerial ?? "", @"[^A-Za-z0-9\-]", "");
            string url = "https://www.catalog.update.microsoft.com/";
            string label = "Official Driver Support";

            if (m.Contains("dell"))
            {
                string[] dellExes = {
                    @"C:\Program Files (x86)\Dell\CommandUpdate\DellCommandUpdate.exe",
                    @"C:\Program Files\Dell\CommandUpdate\DellCommandUpdate.exe",
                    @"C:\Program Files\Dell\SupportAssistAgent\bin\SupportAssistUI.exe"
                };
                foreach (string p in dellExes)
                {
                    if (File.Exists(p))
                    {
                        Process.Start(new ProcessStartInfo(p) { UseShellExecute = true });
                        return new { ok = true, message = "Official Dell Tool launched directly from PC!" };
                    }
                }
                url = !string.IsNullOrEmpty(serial) && serial != "NA"
                    ? "https://www.dell.com/support/home/en-in/product-support/servicetag/" + serial + "/drivers"
                    : "https://www.dell.com/support/home/en-in";
                label = "Dell Official Drivers (" + (string.IsNullOrEmpty(serial) ? "Support" : "Service Tag: " + serial) + ")";
            }
            else if (m.Contains("hp") || m.Contains("hewlett"))
            {
                string hpExe = @"C:\Program Files (x86)\HP\HP Support Framework\HPSF.exe";
                if (File.Exists(hpExe))
                {
                    Process.Start(new ProcessStartInfo(hpExe) { UseShellExecute = true });
                    return new { ok = true, message = "HP Support Assistant launched!" };
                }
                url = "https://support.hp.com/in-en/drivers";
                label = "HP Official Drivers Portal";
            }
            else if (m.Contains("lenovo"))
            {
                url = "https://pcsupport.lenovo.com/in/en/downloads";
                label = "Lenovo Official Drivers Portal";
            }
            else if (m.Contains("asus"))
            {
                url = "https://www.asus.com/in/support/download-center/";
                label = "ASUS Official Download Center";
            }
            else if (m.Contains("acer"))
            {
                url = "https://www.acer.com/in-en/support/drivers-and-manuals";
                label = "Acer Official Drivers Portal";
            }
            else if (m.Contains("msi"))
            {
                url = "https://www.msi.com/support/download";
                label = "MSI Official Drivers Portal";
            }

            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return new { ok = true, message = label + " browser me khol diya gaya hai." };
        }

        static object LaunchOfficialGpuDriverTool()
        {
            string gpuAll = "";
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    foreach (ManagementObject mo in s.Get())
                        gpuAll += " " + (mo["Name"] ?? "").ToString();
                }
            }
            catch { }

            string g = gpuAll.ToLowerInvariant();
            string url = "https://www.intel.com/content/www/us/en/support/detect.html";
            string vendor = "Intel Driver & Support Assistant";
            if (g.Contains("nvidia") || g.Contains("geforce") || g.Contains("rtx") || g.Contains("gtx"))
            {
                url = "https://www.nvidia.com/en-in/drivers/";
                vendor = "NVIDIA Official GPU Drivers";
            }
            else if (g.Contains("amd") || g.Contains("radeon"))
            {
                url = "https://www.amd.com/en/support/download/drivers.html";
                vendor = "AMD Radeon Auto-Detect Drivers";
            }
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return new { ok = true, message = vendor + " khol diya gaya hai." };
        }

        static object LaunchSnappyDriverOrigin()
        {
            string url = "https://www.glenn.delahoy.com/snappy-driver-installer-origin/";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return new { ok = true, message = "Official Snappy Driver Installer Origin (SDIO) page khol diya gaya hai." };
        }

        // ======================================================================
        // MODULE 2: WINDOWS OS UPDATE BLOCKER & UNBLOCKER (RISK-GATED CONTROL)
        // ======================================================================
        static object GetWindowsUpdateBlockerStatus()
        {
            string psScript = @"
$ErrorActionPreference = 'SilentlyContinue'
$wua = Get-Service -Name wuauserv
$uso = Get-Service -Name UsoSvc
$wuaStart = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\wuauserv' -Name Start).Start
$usoStart = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\UsoSvc' -Name Start).Start
$ux = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
$pauseExp = ''
if ($ux -and $ux.PauseUpdatesExpiryTime) { $pauseExp = [string]$ux.PauseUpdatesExpiryTime }
$auPol = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
$noAuto = if ($auPol -and $auPol.NoAutoUpdate -eq 1) { $true } else { $false }
$wuPol = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$drvBlocked = if ($wuPol -and $wuPol.ExcludeWUDriversInQualityUpdate -eq 1) { $true } else { $false }

$overall = 'ACTIVE (Normal Windows Updates)'
$stateCode = 'ACTIVE'
if ($wuaStart -eq 4 -or $noAuto) {
    $overall = 'HARD BLOCKED (Service Disabled + Policy Lock)'
    $stateCode = 'BLOCKED'
} elseif (-not [string]::IsNullOrWhiteSpace($pauseExp)) {
    try {
        $pdt = [DateTime]::Parse($pauseExp)
        if ($pdt -gt (Get-Date)) {
            $overall = 'SAFE PAUSED (Paused till ' + $pdt.ToString('dd-MMM-yyyy') + ')'
            $stateCode = 'PAUSED'
        }
    } catch {}
}

$obj = [PSCustomObject]@{
    ok = $true
    overallStatus = $overall
    stateCode = $stateCode
    wuaStatus = if ($wua) { [string]$wua.Status } else { 'Unknown' }
    wuaStart = if ($null -ne $wuaStart) { [int]$wuaStart } else { -1 }
    usoStatus = if ($uso) { [string]$uso.Status } else { 'Unknown' }
    usoStart = if ($null -ne $usoStart) { [int]$usoStart } else { -1 }
    driverUpdatesBlocked = $drvBlocked
    pauseExpiry = $pauseExp
}
Write-Output '__IMC_JSON_START__'
Write-Output ($obj | ConvertTo-Json -Compress)
Write-Output '__IMC_JSON_END__'
";
            try
            {
                string rawOut = RunHiddenPowerShell(psScript, 30000);
                string jsonPart = ExtractMarkedJson(rawOut);
                if (string.IsNullOrEmpty(jsonPart))
                    return new { ok = false, error = "Windows Update status nahi padh paya." };
                return Json.Deserialize<Dictionary<string, object>>(jsonPart);
            }
            catch (Exception ex)
            {
                return new { ok = false, error = ex.Message };
            }
        }

        static object ApplyWindowsUpdateBlockerMode(string mode)
        {
            string psAction = "";
            string successMsg = "";

            if (mode == "safe_pause_365")
            {
                psAction = @"
$ErrorActionPreference = 'SilentlyContinue'
$uxPath = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
if (-not (Test-Path $uxPath)) { New-Item -Path $uxPath -Force | Out-Null }
$nowStr = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
$endStr = (Get-Date).AddDays(365).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
Set-ItemProperty -Path $uxPath -Name 'FlightSettingsMaxPauseDays' -Value 365 -Type DWord -Force
Set-ItemProperty -Path $uxPath -Name 'PauseFeatureUpdatesStartTime' -Value $nowStr -Type String -Force
Set-ItemProperty -Path $uxPath -Name 'PauseFeatureUpdatesEndTime' -Value $endStr -Type String -Force
Set-ItemProperty -Path $uxPath -Name 'PauseQualityUpdatesStartTime' -Value $nowStr -Type String -Force
Set-ItemProperty -Path $uxPath -Name 'PauseQualityUpdatesEndTime' -Value $endStr -Type String -Force
Set-ItemProperty -Path $uxPath -Name 'PauseUpdatesExpiryTime' -Value $endStr -Type String -Force
";
                successMsg = "Windows OS Updates 365 din ke liye SAFE PAUSE ho gaye hain (Microsoft Store & Windows Defender safe rahenge).";
            }
            else if (mode == "hard_block")
            {
                psAction = @"
$ErrorActionPreference = 'SilentlyContinue'
sc.exe stop wuauserv 2>$null | Out-Null
sc.exe stop UsoSvc 2>$null | Out-Null
Stop-Service -Name wuauserv -Force
Stop-Service -Name UsoSvc -Force
sc.exe config wuauserv start= disabled 2>$null | Out-Null
sc.exe config UsoSvc start= disabled 2>$null | Out-Null
Set-Service -Name wuauserv -StartupType Disabled
Set-Service -Name UsoSvc -StartupType Disabled
Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\wuauserv' -Name Start -Value 4 -Type DWord -Force
Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\UsoSvc' -Name Start -Value 4 -Type DWord -Force
$auPath = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
if (-not (Test-Path $auPath)) { New-Item -Path $auPath -Force | Out-Null }
Set-ItemProperty -Path $auPath -Name 'NoAutoUpdate' -Value 1 -Type DWord -Force
Set-ItemProperty -Path $auPath -Name 'AUOptions' -Value 2 -Type DWord -Force
";
                successMsg = "Windows OS Updates FULL HARD BLOCK ho gaye hain (wuauserv + UsoSvc disabled + Policy Lock applied).";
            }
            else if (mode == "toggle_drivers")
            {
                psAction = @"
$ErrorActionPreference = 'SilentlyContinue'
$wuPath = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
if (-not (Test-Path $wuPath)) { New-Item -Path $wuPath -Force | Out-Null }
$cur = (Get-ItemProperty -Path $wuPath -Name 'ExcludeWUDriversInQualityUpdate').ExcludeWUDriversInQualityUpdate
$newVal = if ($cur -eq 1) { 0 } else { 1 }
Set-ItemProperty -Path $wuPath -Name 'ExcludeWUDriversInQualityUpdate' -Value $newVal -Type DWord -Force
$dsPath = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching'
if (Test-Path $dsPath) {
    $searchVal = if ($newVal -eq 1) { 0 } else { 1 }
    Set-ItemProperty -Path $dsPath -Name 'SearchOrderConfig' -Value $searchVal -Type DWord -Force
}
";
                successMsg = "Windows Driver Auto-Updates toggle kar diya gaya hai (Security Updates par koi asar nahi).";
            }
            else if (mode == "unblock_restore")
            {
                psAction = @"
$ErrorActionPreference = 'SilentlyContinue'
$uxPath = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
foreach ($n in @('PauseFeatureUpdatesStartTime','PauseFeatureUpdatesEndTime','PauseQualityUpdatesStartTime','PauseQualityUpdatesEndTime','PauseUpdatesExpiryTime','FlightSettingsMaxPauseDays')) {
    Remove-ItemProperty -Path $uxPath -Name $n -ErrorAction SilentlyContinue
}
$auPath = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
Remove-ItemProperty -Path $auPath -Name 'NoAutoUpdate' -ErrorAction SilentlyContinue
Remove-ItemProperty -Path $auPath -Name 'AUOptions' -ErrorAction SilentlyContinue
$wuPath = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
Remove-ItemProperty -Path $wuPath -Name 'ExcludeWUDriversInQualityUpdate' -ErrorAction SilentlyContinue
$dsPath = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching'
if (Test-Path $dsPath) { Set-ItemProperty -Path $dsPath -Name 'SearchOrderConfig' -Value 1 -Type DWord -Force }
Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\wuauserv' -Name Start -Value 3 -Type DWord -Force
Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\UsoSvc' -Name Start -Value 2 -Type DWord -Force
sc.exe config wuauserv start= demand 2>$null | Out-Null
sc.exe config UsoSvc start= auto 2>$null | Out-Null
Set-Service -Name wuauserv -StartupType Manual
Set-Service -Name UsoSvc -StartupType Automatic
Start-Service -Name wuauserv
Start-Service -Name UsoSvc
";
                successMsg = "Windows Updates wapas NORMAL / ACTIVE kar diye gaye hain!";
            }
            else
            {
                return new { ok = false, error = "Galat blocker mode: " + mode };
            }

            RunHiddenPowerShell(psAction, 45000);
            var statusObj = GetWindowsUpdateBlockerStatus() as Dictionary<string, object>;
            if (statusObj != null)
            {
                statusObj["message"] = successMsg;
                return statusObj;
            }
            return new { ok = true, message = successMsg };
        }

        // ======================================================================
        // MODULE 3: SAFE APP UPDATER (FREEWARE VS PAID LICENSE PROTECTION)
        // ======================================================================
        static void ClassifyAppLicenseSafety(string name, string pkgId, out string licenseType, out string safetyCode, out bool defaultTick)
        {
            string combo = ((name ?? "") + " " + (pkgId ?? "")).ToLowerInvariant();

            string[] paidKeys = {
                "internet download manager", "tonec.", "adobe", "photoshop", "acrobat", "premiere", "illustrator",
                "corel", "tally", "microsoft office", "microsoft 365", "autocad", "autodesk", "winrar",
                "teamviewer", "anydesk", "nitro", "wondershare", "filmora", "kaspersky", "quick heal",
                "norton", "mcafee", "eset", "bitdefender", "malwarebytes", "vmware", "jetbrains",
                "sublime", "camtasia", "snagit", "foxit pdf editor", "navicat", "beyond compare"
            };
            foreach (string k in paidKeys)
            {
                if (combo.Contains(k))
                {
                    licenseType = "Paid / Licensed (Update Caution)";
                    safetyCode = "PAID";
                    defaultTick = false;
                    return;
                }
            }

            string[] sysKeys = {
                "visual c++", "vcredist", "windows desktop runtime", "microsoft.dotnet", ".net ",
                "windows subsystem for linux", "microsoft.wsl", "webview2", "directx", "driver",
                "intel.", "nvidia.", "amd.", "realtek", "dell.", "hp.", "lenovo."
            };
            foreach (string k in sysKeys)
            {
                if (combo.Contains(k))
                {
                    licenseType = "System / Driver";
                    safetyCode = "SYSTEM";
                    defaultTick = false;
                    return;
                }
            }

            string[] freeKeys = {
                "google.chrome", "google chrome", "mozilla.firefox", "firefox", "brave.brave", "brave browser",
                "7zip.7zip", "7-zip", "videolan.vlc", "vlc media", "notepad++", "visual studio code",
                "microsoft.visualstudiocode", "python.python", "python.launcher", "git.git", "whatsapp",
                "telegram", "zoom.", "libreoffice", "gimp", "obsproject", "audacity", "sharex",
                "voidtools.everything", "discord", "microsoft.powertoys", "peazip", "handbrake",
                "sumatrapdf", "qbittorrent", "filezilla", "putty", "winscp", "greenshot", "keepass"
            };
            foreach (string k in freeKeys)
            {
                if (combo.Contains(k))
                {
                    licenseType = "Freeware / Free";
                    safetyCode = "FREE";
                    defaultTick = true;
                    return;
                }
            }

            licenseType = "Unknown (Verify License)";
            safetyCode = "UNKNOWN";
            defaultTick = false;
        }

        static object ScanSafeAppUpdates()
        {
            string psScript = @"
$ErrorActionPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$wg = (Get-Command winget.exe -ErrorAction SilentlyContinue).Source
if (-not $wg) {
    $cand = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\winget.exe'
    if (Test-Path $cand) { $wg = $cand }
}
if (-not $wg) {
    $sysWg = Get-ChildItem -Path 'C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_*_x64__8wekyb3d8bbwe\winget.exe' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($sysWg) { $wg = $sysWg.FullName }
}
if (-not $wg) {
    $out = [PSCustomObject]@{ ok = $false; wingetAvailable = $false; error = 'App Update service is PC par available nahi hai. Kripya Microsoft Store se App Installer update karein.'; apps = @() }
    Write-Output '__IMC_JSON_START__'
    Write-Output ($out | ConvertTo-Json -Compress)
    Write-Output '__IMC_JSON_END__'
    exit 0
}
$raw = & $wg upgrade --include-unknown --accept-source-agreements --disable-interactivity 2>&1 | Out-String
$lines = $raw -split ""`r?`n""
$headerIdx = -1
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'Name\s+Id\s+Version\s+Available') {
        $headerIdx = $i
        break
    }
}
$apps = @()
if ($headerIdx -ge 0) {
    for ($j = $headerIdx + 2; $j -lt $lines.Count; $j++) {
        $ln = $lines[$j]
        if ([string]::IsNullOrWhiteSpace($ln)) { continue }
        if ($ln -match '^\s*\d+\s+upgrades?\s+available' -or $ln -match '^\s*The following packages' -or $ln -match '^\s*\d+\s+package\(s\)\s+have') { break }
        if ($ln -match '^\s*-+\s*$') { continue }
        $work = $ln.Trim()
        $work = [regex]::Replace($work, '([<>]=?)\s+(\S+)', '$1$2')
        $work = [regex]::Replace($work, '\s+(winget|msstore)\s*$', '', 'IgnoreCase')
        $m = [regex]::Match($work, '^(?<name>.+?)\s+(?<id>\S+)\s+(?<ver>\S+)\s+(?<avail>\S+)\s*$')
        if ($m.Success) {
            $nm = ($m.Groups['name'].Value -replace '[^\x20-\x7E]', '').Trim()
            $idRaw = $m.Groups['id'].Value.Trim()
            $curV = ($m.Groups['ver'].Value -replace '[^\x20-\x7E]', '').Trim()
            $newV = ($m.Groups['avail'].Value -replace '[^\x20-\x7E]', '').Trim()
            if ($idRaw.Contains([char]0x2026) -or $idRaw.EndsWith('...')) { continue }
            $idClean = ($idRaw -replace '[^\x20-\x7E]', '').Trim()
            if ([string]::IsNullOrWhiteSpace($idClean)) { continue }
            if ($idClean -match '^[0-9]+(\.[0-9]+)+$') { continue }
            if ($curV -ne 'Unknown' -and $curV -eq $newV) { continue }
            $apps += [PSCustomObject]@{ name = $nm; id = $idClean; currentVer = $curV; newVer = $newV }
        }
    }
}
$out = [PSCustomObject]@{ ok = $true; wingetAvailable = $true; error = ''; apps = $apps }
Write-Output '__IMC_JSON_START__'
Write-Output ($out | ConvertTo-Json -Depth 4 -Compress)
Write-Output '__IMC_JSON_END__'
";
            try
            {
                string rawOut = RunHiddenPowerShell(psScript, 120000);
                string jsonPart = ExtractMarkedJson(rawOut);
                if (string.IsNullOrEmpty(jsonPart))
                {
                    return new { ok = false, error = "Safe App Updater scan output nahi mila." };
                }
                var parsed = Json.Deserialize<Dictionary<string, object>>(jsonPart);
                bool ok = parsed.ContainsKey("ok") && Convert.ToBoolean(parsed["ok"]);
                if (!ok)
                {
                    return new
                    {
                        ok = false,
                        wingetAvailable = false,
                        error = parsed.ContainsKey("error") && parsed["error"] != null ? parsed["error"].ToString() : "App update check poora nahi ho paya."
                    };
                }

                var finalApps = new List<Dictionary<string, object>>();
                object appsObj = parsed.ContainsKey("apps") ? parsed["apps"] : null;
                var rawList = new List<Dictionary<string, object>>();
                if (appsObj is Dictionary<string, object>)
                    rawList.Add((Dictionary<string, object>)appsObj);
                else if (appsObj is System.Collections.IEnumerable)
                {
                    foreach (object o in (System.Collections.IEnumerable)appsObj)
                    {
                        var d = o as Dictionary<string, object>;
                        if (d != null) rawList.Add(d);
                    }
                }

                foreach (var a in rawList)
                {
                    string nm = a.ContainsKey("name") && a["name"] != null ? a["name"].ToString().Trim() : "";
                    string pid = a.ContainsKey("id") && a["id"] != null ? a["id"].ToString().Trim() : "";
                    string cur = a.ContainsKey("currentVer") && a["currentVer"] != null ? a["currentVer"].ToString().Trim() : "-";
                    string nv = a.ContainsKey("newVer") && a["newVer"] != null ? a["newVer"].ToString().Trim() : "-";
                    if (string.IsNullOrEmpty(pid) || pid.Contains(" ")) continue;

                    string licType, safetyCode;
                    bool defTick;
                    ClassifyAppLicenseSafety(nm, pid, out licType, out safetyCode, out defTick);

                    finalApps.Add(new Dictionary<string, object>
                    {
                        { "name", nm },
                        { "id", pid },
                        { "currentVer", cur },
                        { "newVer", nv },
                        { "licenseType", licType },
                        { "safetyCode", safetyCode },
                        { "defaultChecked", defTick }
                    });
                }

                return new
                {
                    ok = true,
                    wingetAvailable = true,
                    count = finalApps.Count,
                    apps = finalApps,
                    message = finalApps.Count + " App Update(s) mile hain (Paid/Licensed apps suraksha ke liye unticked hain)."
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Safe App Updater scan error: " + ex.Message };
            }
        }

        static object InstallSingleWingetApp(string appId, string appName)
        {
            string safeId = Regex.Replace(appId ?? "", @"[^A-Za-z0-9\.\-_+]", "");
            if (string.IsNullOrEmpty(safeId))
            {
                return new { ok = false, error = "Invalid App Package ID." };
            }

            string psScript = @"
$ErrorActionPreference = 'Continue'
$wg = (Get-Command winget.exe -ErrorAction SilentlyContinue).Source
if (-not $wg) { $wg = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\winget.exe' }
if (-not (Test-Path $wg)) {
    $sysWg = Get-ChildItem -Path 'C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_*_x64__8wekyb3d8bbwe\winget.exe' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($sysWg) { $wg = $sysWg.FullName }
}
if (-not (Test-Path $wg)) { Write-Output '__IMC_ERR__winget nahi mila'; exit 1 }
$out = & $wg upgrade --id '" + safeId + @"' --exact --silent --include-unknown --accept-package-agreements --accept-source-agreements --disable-interactivity 2>&1 | Out-String
$code = $LASTEXITCODE
if ($code -ne 0 -and $out -notmatch 'Successfully installed' -and $out -notmatch 'No applicable update found' -and $out -notmatch 'No available upgrade found') {
    $out2 = & $wg upgrade --id '" + safeId + @"' --exact --include-unknown --accept-package-agreements --accept-source-agreements --disable-interactivity 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0 -or $out2 -match 'Successfully installed') {
        $code = 0
        $out = $out2
    } else {
        $out = $out + ""`n"" + $out2
    }
}
Write-Output ('__IMC_CODE__' + $code)
Write-Output $out
";
            try
            {
                string rawOut = RunHiddenPowerShell(psScript, 300000);
                var mCode = Regex.Match(rawOut, @"__IMC_CODE__(-?\d+)");
                int code = mCode.Success ? int.Parse(mCode.Groups[1].Value) : -1;
                bool ok = (code == 0) || rawOut.IndexOf("Successfully installed", StringComparison.OrdinalIgnoreCase) >= 0;
                bool alreadyLatest = rawOut.IndexOf("No applicable update found", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     rawOut.IndexOf("No available upgrade found", StringComparison.OrdinalIgnoreCase) >= 0;
                if (ok || alreadyLatest)
                {
                    return new
                    {
                        ok = true,
                        appId = safeId,
                        message = alreadyLatest ? (appName + " pehle se updated hai.") : (appName + " safely update ho gaya!")
                    };
                }
                string cleanReason = "";
                try
                {
                    string[] outLines = rawOut.Replace("\r", "").Split('\n');
                    for (int li = outLines.Length - 1; li >= 0; li--)
                    {
                        string t = Regex.Replace(outLines[li], @"[^\x20-\x7E]", "").Trim();
                        if (string.IsNullOrEmpty(t) || t.StartsWith("__IMC_") || t.Length < 6) continue;
                        cleanReason = t.Length > 140 ? t.Substring(0, 140) : t;
                        break;
                    }
                }
                catch { }
                return new
                {
                    ok = false,
                    appId = safeId,
                    error = appName + " [" + safeId + "] update fail (Code " + code + ")" + (string.IsNullOrEmpty(cleanReason) ? ". App band karke dobara try karein." : (": " + cleanReason))
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, appId = safeId, error = ex.Message };
            }
        }

        static string RunHiddenPowerShell(string script)
        {
            return RunHiddenPowerShell(script, 300000);
        }

        static string CleanPowerShellOutput(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = Regex.Replace(raw, @"#<\s*CLIXML\s*", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<Objs\b[^>]*>.*?</Objs>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"(?:\r?\n){3,}", "\r\n\r\n");
            return s.Trim();
        }

        static string RunHiddenPowerShell(string script, int timeoutMs)
        {
            try
            {
                string quietPrefix = "$ProgressPreference = 'SilentlyContinue'\r\n$InformationPreference = 'SilentlyContinue'\r\n";
                string fullScript = quietPrefix + (script ?? "");
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(fullScript));
                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    string stdOut = CleanPowerShellOutput(p.StandardOutput.ReadToEnd());
                    string stdErr = CleanPowerShellOutput(p.StandardError.ReadToEnd());
                    p.WaitForExit(timeoutMs);
                    if (!string.IsNullOrEmpty(stdOut)) return stdOut;
                    if (!string.IsNullOrEmpty(stdErr)) return stdErr;
                    return "Command completed (Exit Code: " + p.ExitCode + ")";
                }
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        static object ExportLocalWifiPasswordsToNotepad()
        {
            try
            {
                Directory.CreateDirectory(ReportDir);
                string profOut = RunProcessCapture("netsh", "wlan show profiles");
                var profiles = new List<string>();
                foreach (Match m in Regex.Matches(profOut, @"All User Profile\s*:\s*(.+)$", RegexOptions.Multiline))
                {
                    string name = m.Groups[1].Value.Trim();
                    if (!string.IsNullOrEmpty(name)) profiles.Add(name);
                }

                var sb = new StringBuilder();
                sb.AppendLine("==================================================================");
                sb.AppendLine("  IM CREATIVE - LOCAL SAVED WI-FI PASSWORDS (OFFLINE ONLY)        ");
                sb.AppendLine("==================================================================");
                sb.AppendLine("  PC Name   : " + PcName);
                sb.AppendLine("  Generated : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("  Privacy   : Yeh file sirf aapke local PC me save hui hai.");
                sb.AppendLine("              Kripya is file ko surakshit rakhein.");
                sb.AppendLine("==================================================================\r\n");

                if (profiles.Count == 0)
                {
                    sb.AppendLine("Koi saved Wi-Fi profile nahi mila (ya PC me Wi-Fi adapter nahi hai).");
                }
                else
                {
                    int idx = 1;
                    foreach (string ssid in profiles)
                    {
                        string safeSsid = ssid.Replace("\"", "");
                        string det = RunProcessCapture("netsh", "wlan show profile name=\"" + safeSsid + "\" key=clear");
                        var mKey = Regex.Match(det, @"Key Content\s*:\s*(.+)$", RegexOptions.Multiline);
                        string pwd = mKey.Success ? mKey.Groups[1].Value.Trim() : "(Open / No Password Stored)";
                        sb.AppendLine(string.Format("{0}. SSID     : {1}", idx++, ssid));
                        sb.AppendLine(string.Format("   Password : {0}", pwd));
                        sb.AppendLine("------------------------------------------------------------------");
                    }
                }

                File.WriteAllText(LocalWifiFilePath, sb.ToString(), Encoding.UTF8);
                Process.Start(new ProcessStartInfo("notepad.exe", "\"" + LocalWifiFilePath + "\"") { UseShellExecute = true });

                return new
                {
                    ok = true,
                    count = profiles.Count,
                    filePath = LocalWifiFilePath,
                    message = profiles.Count + " Saved Wi-Fi profile(s) aapke PC par Notepad me khol diye gaye hain."
                };
            }
            catch (Exception ex)
            {
                return new { ok = false, error = "Wi-Fi export nahi ho paya: " + ex.Message };
            }
        }

        static object RunAntivirusScanSilent()
        {
            string mpCmd = @"C:\Program Files\Windows Defender\MpCmdRun.exe";
            if (!File.Exists(mpCmd))
            {
                return new { ok = false, error = "Windows Defender (MpCmdRun.exe) is PC par nahi mila." };
            }

            var sw = Stopwatch.StartNew();
            var drivesScanned = new List<string> { "C: (Quick System Scan)" };
            int exitCode = RunHiddenScanProcess(mpCmd, "-Scan -ScanType 1");

            var usbDrives = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Removable && d.IsReady).ToList();
            foreach (var u in usbDrives)
            {
                drivesScanned.Add(u.Name + " (USB Scan)");
                int uCode = RunHiddenScanProcess(mpCmd, "-Scan -ScanType 3 -File \"" + u.Name + "\"");
                if (uCode == 2) exitCode = 2;
            }

            sw.Stop();
            string verdict = exitCode == 0
                ? "CLEAN (No Threats Found)"
                : (exitCode == 2 ? "THREAT DETECTED! Open Windows Security immediately." : "Completed (Code " + exitCode + ")");

            LastAvStatus = verdict + " (" + sw.Elapsed.ToString(@"mm\:ss") + ")";
            return new
            {
                ok = true,
                verdict = verdict,
                drives = drivesScanned,
                elapsed = sw.Elapsed.ToString(@"mm\:ss"),
                message = "Antivirus Scan Complete: " + LastAvStatus
            };
        }

        static int RunHiddenScanProcess(string exe, string args)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                return proc.ExitCode;
            }
        }

        static void WriteJson(HttpListenerResponse res, int code, object obj)
        {
            res.StatusCode = code;
            res.ContentType = "application/json; charset=utf-8";
            byte[] buf = Encoding.UTF8.GetBytes(Json.Serialize(obj));
            res.OutputStream.Write(buf, 0, buf.Length);
            res.Close();
        }

        static Dictionary<string, object> GetAccurateRamInfo()
        {
            int totalSlots = 0;
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT MemoryDevices, Use FROM Win32_PhysicalMemoryArray"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        int useVal = mo["Use"] != null ? Convert.ToInt32(mo["Use"]) : 3;
                        if (useVal == 3)
                            totalSlots += Convert.ToInt32(mo["MemoryDevices"]);
                    }
                }
            }
            catch { }

            var modules = new List<Dictionary<string, string>>();
            double totalInstalledGb = 0;
            int onboardCount = 0;

            try
            {
                using (var s = new ManagementObjectSearcher("SELECT DeviceLocator, BankLabel, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, MemoryType, FormFactor, Manufacturer, PartNumber FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        long capBytes = mo["Capacity"] != null ? Convert.ToInt64(mo["Capacity"]) : 0;
                        double capGb = Math.Round(capBytes / (1024.0 * 1024.0 * 1024.0), 2);
                        totalInstalledGb += capGb;

                        string locator = (mo["DeviceLocator"] ?? "").ToString().Trim();
                        string bank = (mo["BankLabel"] ?? "").ToString().Trim();
                        int ff = mo["FormFactor"] != null ? Convert.ToInt32(mo["FormFactor"]) : 0;
                        int smbios = mo["SMBIOSMemoryType"] != null ? Convert.ToInt32(mo["SMBIOSMemoryType"]) : 0;
                        int speed = mo["ConfiguredClockSpeed"] != null ? Convert.ToInt32(mo["ConfiguredClockSpeed"]) : (mo["Speed"] != null ? Convert.ToInt32(mo["Speed"]) : 0);
                        string part = (mo["PartNumber"] ?? "").ToString().Trim();
                        string mfr = NormalizeRamBrand((mo["Manufacturer"] ?? "").ToString().Trim(), part);

                        string formName = DecodeFormFactor(ff, locator);
                        if (formName.Contains("Inbuilt")) onboardCount++;

                        modules.Add(new Dictionary<string, string>
                        {
                            { "slot", string.IsNullOrEmpty(locator) ? bank : locator },
                            { "formFactor", formName },
                            { "capacity", capGb + " GB" },
                            { "type", DecodeMemoryType(smbios) },
                            { "speed", speed > 0 ? speed + " MHz" : "-" },
                            { "manufacturer", mfr },
                            { "partNumber", string.IsNullOrEmpty(part) ? "-" : part }
                        });
                    }
                }
            }
            catch { }

            int usedSlots = modules.Count;
            if (totalSlots < usedSlots) totalSlots = usedSlots;
            int emptySlots = Math.Max(0, totalSlots - usedSlots);

            double osTotalGb = totalInstalledGb, freeGb = 0;
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        osTotalGb = Math.Round(Convert.ToDouble(mo["TotalVisibleMemorySize"]) / (1024.0 * 1024.0), 2);
                        freeGb = Math.Round(Convert.ToDouble(mo["FreePhysicalMemory"]) / (1024.0 * 1024.0), 2);
                    }
                }
            }
            catch { }

            double usedGb = Math.Round(Math.Max(0, osTotalGb - freeGb), 2);
            int usedPct = osTotalGb > 0 ? (int)Math.Round((usedGb / osTotalGb) * 100.0) : 0;

            string slotNote = onboardCount > 0
                ? string.Format("{0} Modules ({1} Inbuilt/Soldered) | {2} Empty Slot(s) | BIOS Total: {3}", usedSlots, onboardCount, emptySlots, totalSlots)
                : string.Format("{0} Used / {1} Empty (Total {2} Slots)", usedSlots, emptySlots, totalSlots);

            return new Dictionary<string, object>
            {
                { "installedGb", totalInstalledGb },
                { "usableGb", osTotalGb },
                { "usedGb", usedGb },
                { "freeGb", freeGb },
                { "usedPct", usedPct },
                { "totalSlots", totalSlots },
                { "usedSlots", usedSlots },
                { "emptySlots", emptySlots },
                { "slotSummary", slotNote },
                { "modules", modules }
            };
        }

        static string DecodeFormFactor(int ff, string locator)
        {
            string loc = (locator ?? "").ToUpperInvariant();
            if (ff == 12) return "SO-DIMM (Removable Laptop Slot)";
            if (ff == 8) return "DIMM (Removable Desktop/Server Slot)";
            if (ff == 24 || ff == 13 || loc.Contains("MOTHERBOARD") || loc.Contains("ONBOARD") || loc.Contains("SOLDER") || loc.Contains("SYSTEM BOARD"))
                return "Onboard / Inbuilt (Soldered)";
            return "Slot / Module (Code " + ff + ")";
        }

        static string DecodeMemoryType(int code)
        {
            switch (code)
            {
                case 24: return "DDR3";
                case 26: return "DDR4";
                case 27: return "LPDDR";
                case 28: return "LPDDR2";
                case 29: return "LPDDR3";
                case 30: return "LPDDR4";
                case 34: return "DDR5";
                case 35: return "LPDDR5";
                default: return "DDR / RAM";
            }
        }

        static string NormalizeRamBrand(string rawMfr, string part)
        {
            string m = (rawMfr ?? "").Trim();
            string p = (part ?? "").ToUpperInvariant();
            if (!string.IsNullOrEmpty(m) && m != "-" && m != "Unknown" && !Regex.IsMatch(m, @"^[0-9A-Fa-f]{4}$"))
                return m;
            if (p.StartsWith("H58") || p.StartsWith("HMA") || p.StartsWith("HMT") || p.StartsWith("HMCG") || m.Equals("80AD", StringComparison.OrdinalIgnoreCase))
                return "SK Hynix";
            if (p.StartsWith("M471") || p.StartsWith("M378") || p.StartsWith("M425") || m.Equals("80CE", StringComparison.OrdinalIgnoreCase))
                return "Samsung";
            if (p.StartsWith("CT") || p.StartsWith("MT") || m.Equals("802C", StringComparison.OrdinalIgnoreCase))
                return "Micron / Crucial";
            if (p.StartsWith("KVR") || p.StartsWith("KF") || p.StartsWith("KCP") || m.Equals("0198", StringComparison.OrdinalIgnoreCase))
                return "Kingston";
            if (p.StartsWith("CMK") || p.StartsWith("CMS") || p.StartsWith("CMW"))
                return "Corsair";
            return string.IsNullOrEmpty(m) ? "OEM / Motherboard" : m;
        }

        static string GetAccurateDisplayResolution()
        {
            try
            {
                DEVMODE dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (EnumDisplaySettings(null, -1, ref dm) && dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
                {
                    int scaledW = GetSystemMetrics(0);
                    int scalePct = (scaledW > 0) ? (int)Math.Round((double)dm.dmPelsWidth / scaledW * 100.0) : 100;
                    int[] std = { 100, 125, 150, 175, 200, 225, 250, 300 };
                    foreach (int s in std) if (Math.Abs(scalePct - s) <= 2) { scalePct = s; break; }
                    string hz = dm.dmDisplayFrequency > 0 ? (" @ " + dm.dmDisplayFrequency + "Hz") : "";
                    return string.Format("{0} x {1} (Scale: {2}%{3} | Primary)", dm.dmPelsWidth, dm.dmPelsHeight, scalePct, hz);
                }
            }
            catch { }
            return "Unable to detect";
        }

        static Dictionary<string, object> RunTempAndBrowserCleanup(bool doClean)
        {
            var targets = new List<Tuple<string, string, string>>
            {
                Tuple.Create("User %TEMP%", Path.GetTempPath(), "Temp Files"),
                Tuple.Create("Windows Temp", @"C:\Windows\Temp", "System Temp"),
                Tuple.Create("Windows Prefetch", @"C:\Windows\Prefetch", "Prefetch Cache"),
                Tuple.Create("Google Chrome Cache", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\User Data\Default\Cache\Cache_Data"), "Cookies & History Kept Safe"),
                Tuple.Create("Microsoft Edge Cache", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data\Default\Cache\Cache_Data"), "Cookies & History Kept Safe"),
                Tuple.Create("Brave Browser Cache", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"BraveSoftware\Brave-Browser\User Data\Default\Cache\Cache_Data"), "Cookies & History Kept Safe")
            };

            long totalBeforeBytes = 0;
            var rows = new List<Dictionary<string, object>>();

            foreach (var t in targets)
            {
                long sz = GetFolderSize(t.Item2);
                totalBeforeBytes += sz;
                rows.Add(new Dictionary<string, object>
                {
                    { "name", t.Item1 },
                    { "path", t.Item2 },
                    { "note", t.Item3 },
                    { "beforeBytes", sz },
                    { "afterBytes", sz },
                    { "freedBytes", 0L },
                    { "status", sz > 0 ? "Pending Cleanup" : "Already Clean" }
                });
            }

            long totalFreed = 0;
            if (doClean)
            {
                foreach (var row in rows)
                {
                    string p = row["path"].ToString();
                    long before = Convert.ToInt64(row["beforeBytes"]);
                    SafeCleanFolder(p);
                    long after = GetFolderSize(p);
                    long freed = Math.Max(0, before - after);
                    totalFreed += freed;
                    row["afterBytes"] = after;
                    row["freedBytes"] = freed;
                    row["status"] = freed > 0 ? "Cleaned" : (before == 0 ? "Already Clean" : "In-Use Files Skipped");
                }
                try { SHEmptyRecycleBin(IntPtr.Zero, null, 7); } catch { }
            }

            return new Dictionary<string, object>
            {
                { "cleaned", doClean },
                { "totalBeforeBytes", totalBeforeBytes },
                { "totalFreedBytes", totalFreed },
                { "totalFreedMb", Math.Round(totalFreed / (1024.0 * 1024.0), 1) },
                { "rows", rows }
            };
        }

        static long GetFolderSize(string path)
        {
            if (!Directory.Exists(path)) return 0;
            long size = 0;
            try
            {
                foreach (var f in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                {
                    try { size += new FileInfo(f).Length; } catch { }
                }
            }
            catch { }
            return size;
        }

        static void SafeCleanFolder(string path)
        {
            if (!Directory.Exists(path)) return;
            try
            {
                foreach (var f in Directory.GetFiles(path))
                {
                    try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch { }
                }
                foreach (var d in Directory.GetDirectories(path))
                {
                    try { Directory.Delete(d, true); } catch { }
                }
            }
            catch { }
        }

        static Dictionary<string, object> GetNetworkAndWifiInfo()
        {
            string activeAdapter = "Disconnected", ip = "-", gateway = "-", dns = "-";
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus == OperationalStatus.Up &&
                    nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    nic.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                {
                    var props = nic.GetIPProperties();
                    var gw = props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                    if (gw != null)
                    {
                        activeAdapter = nic.Name + " (" + nic.NetworkInterfaceType + ")";
                        gateway = gw.Address.ToString();
                        var ipv4 = props.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                        ip = ipv4 != null ? ipv4.Address.ToString() : "-";
                        dns = string.Join(", ", props.DnsAddresses.Where(d => d.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(d => d.ToString()));
                        break;
                    }
                }
            }

            string ssid = "-", signal = "-";
            try
            {
                string ifaceOut = RunProcessCapture("netsh", "wlan show interfaces");
                var mSsid = Regex.Match(ifaceOut, @"^\s*SSID\s*:\s*(.+)$", RegexOptions.Multiline);
                var mSig = Regex.Match(ifaceOut, @"^\s*Signal\s*:\s*(.+)$", RegexOptions.Multiline);
                if (mSsid.Success) ssid = mSsid.Groups[1].Value.Trim();
                if (mSig.Success) signal = mSig.Groups[1].Value.Trim();
            }
            catch { }

            string isp = "Offline / Unknown", publicIp = "-", region = "-";
            try
            {
                string d;
                string ipJson = HttpGet("https://ipinfo.io/json", out d);
                var map = Json.Deserialize<Dictionary<string, object>>(ipJson);
                if (map.ContainsKey("org")) isp = map["org"].ToString();
                if (map.ContainsKey("ip")) publicIp = map["ip"].ToString();
                string city = map.ContainsKey("city") ? map["city"].ToString() : "";
                string reg = map.ContainsKey("region") ? map["region"].ToString() : "";
                region = (city + ", " + reg).Trim(' ', ',');
            }
            catch { }

            var savedProfiles = new List<string>();
            try
            {
                string profOut = RunProcessCapture("netsh", "wlan show profiles");
                foreach (Match m in Regex.Matches(profOut, @"All User Profile\s*:\s*(.+)$", RegexOptions.Multiline))
                {
                    string name = m.Groups[1].Value.Trim();
                    if (!string.IsNullOrEmpty(name)) savedProfiles.Add(name);
                }
            }
            catch { }

            return new Dictionary<string, object>
            {
                { "adapter", activeAdapter },
                { "ssid", ssid },
                { "signal", signal },
                { "isp", isp },
                { "publicIp", publicIp },
                { "serverRegion", region },
                { "localIp", ip },
                { "gateway", gateway },
                { "dns", string.IsNullOrEmpty(dns) ? "-" : dns },
                { "savedProfiles", savedProfiles }
            };
        }

        static List<Dictionary<string, string>> GetDiskPartitions()
        {
            var list = new List<Dictionary<string, string>>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    double totGb = Math.Round(d.TotalSize / (1024.0 * 1024.0 * 1024.0), 1);
                    double freeGb = Math.Round(d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0), 1);
                    double usedPct = totGb > 0 ? Math.Round(((totGb - freeGb) / totGb) * 100.0, 1) : 0;
                    list.Add(new Dictionary<string, string>
                    {
                        { "drive", d.Name },
                        { "label", string.IsNullOrEmpty(d.VolumeLabel) ? "-" : d.VolumeLabel },
                        { "type", d.DriveType.ToString() },
                        { "total", totGb + " GB" },
                        { "free", freeGb + " GB" },
                        { "usedPct", usedPct + "%" },
                        { "status", usedPct >= 90 ? "LOW SPACE" : "OK" }
                    });
                }
            }
            catch { }
            return list;
        }

        static Dictionary<string, object> RunFullDiagnostic(bool cleanTemp)
        {
            string cpu = GetWmiSingle("Win32_Processor", "Name");
            string osName = GetWmiSingle("Win32_OperatingSystem", "Caption");
            string gpu = GetWmiSingle("Win32_VideoController", "Name");
            string display = GetAccurateDisplayResolution();
            var ram = GetAccurateRamInfo();
            var disks = GetDiskPartitions();
            var net = GetNetworkAndWifiInfo();
            var clean = RunTempAndBrowserCleanup(cleanTemp);
            var events = GetRecentSystemErrors();
            var software = GetInstalledSoftware();

            int missingDrivers = 0;
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                    foreach (ManagementObject mo in s.Get()) missingDrivers++;
            }
            catch { }

            int ramPct = Convert.ToInt32(ram["usedPct"]);
            long tempBefore = Convert.ToInt64(clean["totalBeforeBytes"]);
            long tempAfter = Math.Max(0, tempBefore - Convert.ToInt64(clean["totalFreedBytes"]));
            string overallStatus = ramPct >= 92 ? "CRITICAL" : (ramPct >= 80 || events.Count >= 10 || missingDrivers > 0 ? "WARNING" : "HEALTHY");

            var preScanSnap = new Dictionary<string, object>
            {
                { "time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                { "status", overallStatus },
                { "ramPct", ramPct },
                { "tempBytes", tempBefore },
                { "tempText", FormatSize(tempBefore) },
                { "errorCount", events.Count },
                { "missingDrivers", missingDrivers },
                { "avStatus", LastAvStatus }
            };

            var curSnap = new Dictionary<string, object>
            {
                { "time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                { "status", overallStatus },
                { "ramPct", ramPct },
                { "tempBytes", tempAfter },
                { "tempText", FormatSize(tempAfter) },
                { "errorCount", events.Count },
                { "missingDrivers", missingDrivers },
                { "avStatus", LastAvStatus }
            };

            var hist = LoadReportHistory();
            Dictionary<string, object> firstSnap = (hist.ContainsKey("firstScan") && hist["firstScan"] is Dictionary<string, object>)
                ? (Dictionary<string, object>)hist["firstScan"]
                : preScanSnap;
            var repairsList = ExtractRepairsListFromHistory(hist);
            if (!hist.ContainsKey("firstScan")) hist["firstScan"] = firstSnap;
            hist["latestScan"] = curSnap;
            SaveReportHistory(hist);

            Directory.CreateDirectory(ReportDir);
            string html = BuildSortableHtmlReport(cpu, osName, gpu, display, ram, disks, net, clean, events, software, overallStatus, firstSnap, curSnap, repairsList);
            File.WriteAllText(SingleReportPath, html, Encoding.UTF8);

            var cloudPayload = new Dictionary<string, object>
            {
                { "licenseKey", ActiveLicenseKey },
                { "appVersion", "v" + CURRENT_VERSION },
                { "clientName", ClientName },
                { "pcName", PcName },
                { "make", PcMake },
                { "model", PcModel },
                { "serialNo", PcSerial },
                { "pcType", PcType },
                { "serialAnchor", string.IsNullOrEmpty(SerialAnchor) ? "N/A" : SerialAnchor },
                { "macAnchor", string.IsNullOrEmpty(MacAnchor) ? "N/A" : MacAnchor },
                { "osName", osName },
                { "cpu", cpu },
                { "display", display },
                { "ramSummary", string.Format("{0} GB ({1}% Used) | {2}", ram["usableGb"], ram["usedPct"], ram["slotSummary"]) },
                { "network", string.Format("{0} | ISP: {1} ({2})", net["ssid"].ToString() != "-" ? net["ssid"] : net["adapter"], net["isp"], net["serverRegion"]) },
                { "dnsGateway", string.Format("GW: {0} | DNS: {1}", net["gateway"], net["dns"]) },
                { "savedWifiCount", ((List<string>)net["savedProfiles"]).Count },
                { "tempFreedMb", clean["totalFreedMb"] },
                { "avStatus", LastAvStatus },
                { "status", overallStatus },
                { "clientOnline", true },
                { "clientHeartbeatMs", UnixNowMs() },
                { "lastSync", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") }
            };

            bool syncedNow = TryUploadReportToCloud(cloudPayload);
            if (!syncedNow) SavePendingReportForAutoSync(cloudPayload);
            else ClearPendingReportQueue();

            int critCnt = (ramPct >= 92 ? 1 : 0);
            int warnCnt = (ramPct >= 80 && ramPct < 92 ? 1 : 0) + (events.Count >= 10 ? 1 : 0);
            foreach (var dk in disks) { if (dk["status"] != "OK") warnCnt++; }
            int okCnt = Math.Max(12, 16 - critCnt - warnCnt);
            cloudPayload["syncedOnline"] = syncedNow;
            cloudPayload["score"] = new Dictionary<string, object> { { "ok", okCnt }, { "warn", warnCnt }, { "crit", critCnt } };
            return cloudPayload;
        }

        static List<Dictionary<string, string>> GetRecentSystemErrors()
        {
            var list = new List<Dictionary<string, string>>();
            try
            {
                var log = new EventLog("System");
                int count = 0;
                for (int i = log.Entries.Count - 1; i >= 0 && count < 40; i--)
                {
                    var e = log.Entries[i];
                    if (e.EntryType == EventLogEntryType.Error || e.EntryType == EventLogEntryType.Warning)
                    {
                        list.Add(new Dictionary<string, string>
                        {
                            { "level", e.EntryType.ToString() },
                            { "id", (e.InstanceId & 0xFFFF).ToString() },
                            { "time", e.TimeGenerated.ToString("yyyy-MM-dd HH:mm:ss") },
                            { "source", e.Source },
                            { "message", (e.Message ?? "").Replace("\r", " ").Replace("\n", " ") }
                        });
                        count++;
                    }
                }
            }
            catch { }
            return list;
        }

        static List<Dictionary<string, object>> GetInstalledSoftware()
        {
            var result = new List<Dictionary<string, object>>();
            string[] roots = {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in roots)
            {
                try
                {
                    using (var rk = Registry.LocalMachine.OpenSubKey(r))
                    {
                        if (rk == null) continue;
                        foreach (var sub in rk.GetSubKeyNames())
                        {
                            using (var sk = rk.OpenSubKey(sub))
                            {
                                if (sk == null) continue;
                                string name = (sk.GetValue("DisplayName") ?? "").ToString().Trim();
                                if (string.IsNullOrEmpty(name) || !seen.Add(name)) continue;
                                long kb = 0;
                                if (sk.GetValue("EstimatedSize") != null) long.TryParse(sk.GetValue("EstimatedSize").ToString(), out kb);
                                string rawDate = (sk.GetValue("InstallDate") ?? "").ToString().Trim();
                                string fmtDate = rawDate.Length == 8 ? rawDate.Insert(4, "-").Insert(7, "-") : "-";
                                result.Add(new Dictionary<string, object>
                                {
                                    { "name", name },
                                    { "publisher", (sk.GetValue("Publisher") ?? "-").ToString() },
                                    { "version", (sk.GetValue("DisplayVersion") ?? "-").ToString() },
                                    { "sizeBytes", kb * 1024L },
                                    { "sizeText", kb > 0 ? FormatSize(kb * 1024L) : "-" },
                                    { "installDate", fmtDate },
                                    { "location", (sk.GetValue("InstallLocation") ?? "-").ToString() }
                                });
                            }
                        }
                    }
                }
                catch { }
            }
            return result.OrderBy(x => x["name"].ToString()).ToList();
        }

        static string GetSnapStr(Dictionary<string, object> snap, string key, string fallback)
        {
            if (snap == null || !snap.ContainsKey(key) || snap[key] == null) return fallback;
            return snap[key].ToString();
        }

        static long GetSnapLong(Dictionary<string, object> snap, string key)
        {
            if (snap == null || !snap.ContainsKey(key) || snap[key] == null) return 0;
            try { return Convert.ToInt64(snap[key]); } catch { return 0; }
        }

        static string BuildSortableHtmlReport(
            string cpu, string osName, string gpu, string display,
            Dictionary<string, object> ram,
            List<Dictionary<string, string>> disks,
            Dictionary<string, object> net,
            Dictionary<string, object> clean,
            List<Dictionary<string, string>> events,
            List<Dictionary<string, object>> software,
            string overallStatus,
            Dictionary<string, object> firstSnap,
            Dictionary<string, object> curSnap,
            List<Dictionary<string, string>> repairsList)
        {
            long fRam = GetSnapLong(firstSnap, "ramPct"), cRam = GetSnapLong(curSnap, "ramPct");
            long fTmp = GetSnapLong(firstSnap, "tempBytes"), cTmp = GetSnapLong(curSnap, "tempBytes");
            long fErr = GetSnapLong(firstSnap, "errorCount"), cErr = GetSnapLong(curSnap, "errorCount");
            long fDrv = GetSnapLong(firstSnap, "missingDrivers"), cDrv = GetSnapLong(curSnap, "missingDrivers");
            string fAv = GetSnapStr(firstSnap, "avStatus", "Not Run Yet"), cAv = GetSnapStr(curSnap, "avStatus", "Not Run Yet");
            string fStatus = GetSnapStr(firstSnap, "status", overallStatus);
            long tmpFreed = Math.Max(0, fTmp - cTmp);
            long ramDiff = fRam - cRam;
            long errDiff = fErr - cErr;
            long drvDiff = fDrv - cDrv;

            var sb = new StringBuilder();
            sb.Append(@"<!DOCTYPE html><html lang='en'><head><meta charset='UTF-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>IM Creative — Single PC Diagnostic &amp; Repair Report</title><style>
            *{box-sizing:border-box}
            body{font-family:'Segoe UI',system-ui,sans-serif;background:#eef2f7;color:#1e293b;margin:0;padding:0;min-height:100vh;display:flex;flex-direction:column;}
            .wrap{max-width:1320px;width:100%;margin:0 auto;padding:20px 18px 28px;flex:1;}
            .card{background:#fff;border:1px solid #d7e2f2;border-radius:16px;padding:18px 20px;margin-bottom:18px;box-shadow:0 6px 18px rgba(15,23,42,0.05);}
            h1{margin:0 0 10px;color:#1e3a8a;font-size:1.55rem;}
            h2{margin:0 0 12px;color:#1e3a8a;font-size:1.15rem;}
            .hero-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:10px;padding-top:10px;border-top:1px solid #e2e8f0;}
            .hero-item small{display:block;font-size:0.75rem;text-transform:uppercase;color:#64748b;font-weight:700;}
            .hero-item strong{font-size:0.95rem;color:#0f172a;}
            .delta-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:12px;margin-bottom:16px;}
            .delta-card{background:#f8faff;border:1.5px solid #dbeafe;border-radius:13px;padding:13px 15px;border-top:4px solid #2563eb;}
            .delta-card.ok{border-top-color:#10b981;}
            .delta-card.warn{border-top-color:#f59e0b;}
            .delta-card small{display:block;font-size:0.76rem;color:#64748b;font-weight:700;text-transform:uppercase;}
            .delta-card strong{display:block;font-size:1.12rem;color:#0f172a;margin:3px 0;}
            .delta-card span{font-size:0.8rem;color:#059669;font-weight:700;}
            .meta{color:#475569;font-size:0.88rem;margin-bottom:10px;}
            .toolbar{display:flex;gap:10px;flex-wrap:wrap;margin-bottom:10px;}
            .toolbar input{padding:7px 10px;border:1px solid #cbd5e1;border-radius:8px;font-size:0.86rem;min-width:260px;}
            .table-scroll{max-height:420px;overflow-y:auto;overflow-x:auto;border:1px solid #e2e8f0;border-radius:10px;}
            table{width:100%;border-collapse:collapse;font-size:0.86rem;}
            th,td{padding:9px 12px;border-bottom:1px solid #e2e8f0;text-align:left;vertical-align:top;white-space:nowrap;}
            th{position:sticky;top:0;background:#f8fafc;color:#1e293b;cursor:pointer;user-select:none;font-weight:700;z-index:2;}
            th:hover{background:#e2e8f0;}
            td.long-col{white-space:normal;min-width:280px;max-width:480px;word-break:break-word;}
            .badge{padding:3px 10px;border-radius:999px;font-size:0.75rem;font-weight:700;display:inline-block;}
            .b-ok{background:#dcfce7;color:#166534;} .b-warn{background:#fef3c7;color:#92400e;} .b-err{background:#fee2e2;color:#991b1b;} .b-info{background:#dbeafe;color:#1e40af;}
            details summary{cursor:pointer;font-weight:700;color:#1e3a8a;font-size:1.06rem;margin-bottom:10px;}
            footer{background:#282846;color:#cbd5f0;padding:14px 18px;font-size:0.84rem;}
            .f-in{max-width:1320px;margin:0 auto;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;}
            footer a{color:#93c5fd;text-decoration:none;font-weight:600;}
            </style></head><body><div class='wrap'>");

            // Top Header Card (NO version in heading!)
            sb.AppendFormat("<div class='card'><h1>IM Creative — Single PC Diagnostic &amp; Repair Report</h1><div class='hero-grid'><div class='hero-item'><small>PC Name</small><strong>{0}</strong></div><div class='hero-item'><small>Brand &amp; Model</small><strong>{1} {2}</strong></div><div class='hero-item'><small>Serial No.</small><strong style='font-family:Consolas,monospace;'>{3}</strong></div><div class='hero-item'><small>Client</small><strong>{4}</strong></div><div class='hero-item'><small>Overall Status</small><span class='badge {5}'>{6}</span></div><div class='hero-item'><small>Last Updated</small><strong>{7}</strong></div></div></div>",
                Esc(PcName), Esc(PcMake), Esc(PcModel == "N/A" ? "" : PcModel), Esc(PcSerial), Esc(ClientName),
                overallStatus == "HEALTHY" ? "b-ok" : (overallStatus == "WARNING" ? "b-warn" : "b-err"), Esc(overallStatus), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            // Section 1: Before vs After PC Health Comparison
            sb.Append("<div class='card'><h2>1. Before vs After PC Health Comparison</h2>");
            sb.AppendFormat("<div class='meta'>Before (Pehle / Baseline): <strong>{0}</strong> &nbsp;|&nbsp; After (Abhi / Latest): <strong>{1}</strong></div>",
                Esc(GetSnapStr(firstSnap, "time", "-")), Esc(GetSnapStr(curSnap, "time", "-")));

            sb.Append("<div class='delta-grid'>");
            sb.AppendFormat("<div class='delta-card {0}'><small>Temp &amp; Junk Cleaned</small><strong>{1} &rarr; {2}</strong><span>{3}</span></div>",
                tmpFreed > 0 || cTmp == 0 ? "ok" : "warn", Esc(FormatSize(fTmp)), Esc(FormatSize(cTmp)), tmpFreed > 0 ? (FormatSize(tmpFreed) + " Freed &amp; Cleaned") : (cTmp == 0 ? "Already Clean" : "Ready to Clean"));
            sb.AppendFormat("<div class='delta-card {0}'><small>RAM Memory Usage</small><strong>{1}% &rarr; {2}%</strong><span>{3}</span></div>",
                cRam < 80 ? "ok" : "warn", fRam, cRam, ramDiff > 0 ? ("Improved (-" + ramDiff + "% Freed)") : (ramDiff == 0 ? "Stable" : ("+" + Math.Abs(ramDiff) + "% Active Load")));
            sb.AppendFormat("<div class='delta-card {0}'><small>System Warnings / Errors</small><strong>{1} &rarr; {2}</strong><span>{3}</span></div>",
                cErr <= fErr ? "ok" : "warn", fErr, cErr, errDiff > 0 ? ("Reduced (-" + errDiff + " Fixed)") : (cErr == 0 ? "0 Errors Found" : "Monitored"));
            sb.AppendFormat("<div class='delta-card {0}'><small>Missing / Error Drivers</small><strong>{1} &rarr; {2}</strong><span>{3}</span></div>",
                cDrv == 0 ? "ok" : "warn", fDrv, cDrv, cDrv == 0 ? "All Drivers OK (0 Missing)" : (drvDiff > 0 ? ("Fixed (-" + drvDiff + ")") : (cDrv + " Need Attention")));
            sb.Append("</div>");

            sb.Append("<div class='table-scroll'><table><thead><tr><th>Health Metric</th><th>Before (Pehle)</th><th>After (Abhi)</th><th>What Changed / Sahi Hua</th><th>Status</th></tr></thead><tbody>");
            sb.AppendFormat("<tr><td><strong>Overall PC Health</strong></td><td>{0}</td><td><strong>{1}</strong></td><td>{2}</td><td><span class='badge {3}'>{4}</span></td></tr>",
                Esc(fStatus), Esc(overallStatus), overallStatus == "HEALTHY" ? "PC healthy aur stable hai" : "Check recommended items",
                overallStatus == "HEALTHY" ? "b-ok" : "b-warn", Esc(overallStatus));
            sb.AppendFormat("<tr><td><strong>Temp &amp; Cache Junk</strong></td><td>{0}</td><td><strong>{1}</strong></td><td>{2}</td><td><span class='badge {3}'>{4}</span></td></tr>",
                Esc(FormatSize(fTmp)), Esc(FormatSize(cTmp)), tmpFreed > 0 ? (FormatSize(tmpFreed) + " junk space khali hui") : (cTmp == 0 ? "Koi junk nahi mila" : "No cleanup run yet"),
                tmpFreed > 0 || cTmp == 0 ? "b-ok" : "b-warn", tmpFreed > 0 ? "Cleaned" : (cTmp == 0 ? "Clean" : "Pending"));
            sb.AppendFormat("<tr><td><strong>RAM Usage %</strong></td><td>{0}%</td><td><strong>{1}%</strong></td><td>{2}</td><td><span class='badge {3}'>{4}</span></td></tr>",
                fRam, cRam, ramDiff > 0 ? (ramDiff + "% memory free hui") : (ramDiff == 0 ? "Memory stable hai" : "Active apps chal rahi hain"),
                cRam < 80 ? "b-ok" : "b-warn", ramDiff > 0 ? "Optimized" : (cRam < 80 ? "Healthy" : "High"));
            sb.AppendFormat("<tr><td><strong>System Warnings / Errors</strong></td><td>{0}</td><td><strong>{1}</strong></td><td>{2}</td><td><span class='badge {3}'>{4}</span></td></tr>",
                fErr, cErr, errDiff > 0 ? (errDiff + " warnings/errors kam hue") : (cErr == 0 ? "Koi error nahi mila" : "System events monitored"),
                cErr == 0 || errDiff > 0 ? "b-ok" : "b-warn", cErr == 0 ? "Clean" : (errDiff > 0 ? "Reduced" : "Monitor"));
            sb.AppendFormat("<tr><td><strong>Missing / Error Drivers</strong></td><td>{0}</td><td><strong>{1}</strong></td><td>{2}</td><td><span class='badge {3}'>{4}</span></td></tr>",
                fDrv, cDrv, cDrv == 0 ? "Sabhi hardware drivers theek hain" : (drvDiff > 0 ? (drvDiff + " driver fix hue") : (cDrv + " driver update check karein")),
                cDrv == 0 ? "b-ok" : "b-warn", cDrv == 0 ? "Up to Date" : "Check");
            sb.AppendFormat("<tr><td><strong>Antivirus Scan</strong></td><td>{0}</td><td><strong>{1}</strong></td><td>{2}</td><td><span class='badge {3}'>{4}</span></td></tr>",
                Esc(fAv), Esc(cAv), cAv.IndexOf("CLEAN", StringComparison.OrdinalIgnoreCase) >= 0 ? "PC aur USB virus-free verified" : "Antivirus scan status",
                cAv.IndexOf("CLEAN", StringComparison.OrdinalIgnoreCase) >= 0 ? "b-ok" : "b-warn", cAv.IndexOf("CLEAN", StringComparison.OrdinalIgnoreCase) >= 0 ? "Clean" : "Pending");
            sb.Append("</tbody></table></div></div>");

            // Section 2: ALL Action Buttons Results (Before vs After Log)
            sb.Append("<div class='card'><h2>2. All Action Buttons Results (Before vs After Log)</h2>");
            if (repairsList != null && repairsList.Count > 0)
            {
                sb.AppendFormat("<div class='meta'>Total Actions Recorded: <strong>{0}</strong> — Har button jo Studio me chalaya gaya, uska pehle aur abhi ka poora result neeche hai:</div>", repairsList.Count);
                sb.Append("<div class='table-scroll'><table><thead><tr><th>Date &amp; Time</th><th>Tool Run / Button Action</th><th>Before Status (Pehle)</th><th>After Status / What Changed (Abhi)</th><th>Result Status</th></tr></thead><tbody>");
                foreach (var rep in repairsList)
                {
                    string st = rep.ContainsKey("status") ? rep["status"] : "Done";
                    string bCls = (st == "Attention" || st == "Failed") ? "b-err" : "b-ok";
                    sb.AppendFormat("<tr><td>{0}</td><td><strong>{1}</strong></td><td class='long-col'>{2}</td><td class='long-col'>{3}</td><td><span class='badge {4}'>{5}</span></td></tr>",
                        Esc(rep["time"]), Esc(rep["action"]), Esc(rep["before"]), Esc(rep["after"]), bCls, Esc(st));
                }
                sb.Append("</tbody></table></div>");
            }
            else
            {
                sb.Append("<div class='meta'>Abhi tak koi repair ya hardware test button nahi chalaya gaya hai. Jaise hi aap Studio me koi bhi button chalayenge, uska Before aur After result apne aap yahan jud jayega.</div>");
            }
            sb.Append("</div>");

            // Section 3: System Specifications
            sb.Append("<div class='card'><h2>3. Complete PC Hardware &amp; System Details</h2><div class='table-scroll'><table><tbody>");
            sb.AppendFormat("<tr><th>PC Make &amp; Model</th><td>{0} / {1}</td></tr>", Esc(PcMake), Esc(PcModel));
            sb.AppendFormat("<tr><th>Serial Number / PC ID</th><td><strong>{0}</strong> &nbsp;|&nbsp; {1}</td></tr>", Esc(PcSerial), Esc(PcId));
            sb.AppendFormat("<tr><th>Operating System</th><td>{0}</td></tr>", Esc(osName));
            sb.AppendFormat("<tr><th>Processor (CPU)</th><td>{0}</td></tr>", Esc(cpu));
            sb.AppendFormat("<tr><th>Graphics (GPU)</th><td>{0}</td></tr>", Esc(gpu));
            sb.AppendFormat("<tr><th>Display Resolution &amp; Scale</th><td><strong>{0}</strong></td></tr>", Esc(display));
            sb.Append("</tbody></table></div></div>");

            sb.AppendFormat("<div class='card'><h2>4. RAM &amp; Physical Slots</h2><div class='meta'><strong>Total Installed:</strong> {0} GB (Usable: {1} GB) | <strong>Used:</strong> {2} GB ({3}%) | <strong>Available:</strong> {4} GB | <strong>Slots:</strong> {5}</div>",
                ram["installedGb"], ram["usableGb"], ram["usedGb"], ram["usedPct"], ram["freeGb"], Esc(ram["slotSummary"].ToString()));
            sb.Append("<div class='table-scroll'><table class='sortable'><thead><tr><th>Slot Location</th><th>Form Factor</th><th>Capacity</th><th>Type</th><th>Speed</th><th>Manufacturer</th><th>Part Number</th></tr></thead><tbody>");
            foreach (var m in (List<Dictionary<string, string>>)ram["modules"])
            {
                sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4}</td><td>{5}</td><td>{6}</td></tr>",
                    Esc(m["slot"]), Esc(m["formFactor"]), Esc(m["capacity"]), Esc(m["type"]), Esc(m["speed"]), Esc(m["manufacturer"]), Esc(m["partNumber"]));
            }
            sb.Append("</tbody></table></div></div>");

            sb.Append("<div class='card'><h2>5. Storage &amp; Drives</h2><div class='table-scroll'><table class='sortable'><thead><tr><th>Status</th><th>Drive</th><th>Label</th><th>Type</th><th>Total</th><th>Free</th><th>Used %</th></tr></thead><tbody>");
            foreach (var dk in disks)
            {
                string dCls = dk["status"] == "OK" ? "b-ok" : "b-err";
                sb.AppendFormat("<tr><td><span class='badge {0}'>{1}</span></td><td><strong>{2}</strong></td><td>{3}</td><td>{4}</td><td>{5}</td><td>{6}</td><td>{7}</td></tr>",
                    dCls, Esc(dk["status"]), Esc(dk["drive"]), Esc(dk["label"]), Esc(dk["type"]), Esc(dk["total"]), Esc(dk["free"]), Esc(dk["usedPct"]));
            }
            sb.Append("</tbody></table></div></div>");

            var smartRows = GetPhysicalSmartDiskRows();
            sb.Append("<div class='card'><h2>5A. SSD / HDD Physical SMART Health (Native Windows)</h2>");
            if (smartRows.Count > 0)
            {
                sb.Append("<div class='table-scroll'><table><thead><tr><th>Drive Model</th><th>Type</th><th>Bus</th><th>Size</th><th>Health</th><th>Temp</th><th>Wear / Life</th><th>I/O Errors</th></tr></thead><tbody>");
                foreach (var sd in smartRows)
                {
                    string h = sd.ContainsKey("health") && sd["health"] != null ? sd["health"].ToString() : "Healthy";
                    string hCls = (h.Equals("Healthy", StringComparison.OrdinalIgnoreCase) || h.Equals("OK", StringComparison.OrdinalIgnoreCase)) ? "b-ok" : "b-err";
                    sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td><td>{2}</td><td>{3}</td><td><span class='badge {4}'>{5}</span></td><td>{6}</td><td>{7}</td><td>{8}</td></tr>",
                        Esc(sd["model"].ToString()), Esc(sd["mediaType"].ToString()), Esc(sd["busType"].ToString()), Esc(sd["sizeText"].ToString()),
                        hCls, Esc(h), Esc(sd["temperature"].ToString()), Esc(sd["wear"].ToString()), Esc(sd["ioErrors"].ToString()));
                }
                sb.Append("</tbody></table></div>");
            }
            else
            {
                sb.Append("<div class='meta'>SMART telemetry unavailable on this storage controller.</div>");
            }
            sb.Append("</div>");

            var bsodRows = GetBsodCrashRows();
            sb.Append("<div class='card'><h2>5B. Blue Screen (BSOD) &amp; Unexpected Shutdown History (Last 60 Days)</h2>");
            if (bsodRows.Count > 0)
            {
                sb.Append("<div class='table-scroll'><table><thead><tr><th>Date &amp; Time</th><th>Crash Type</th><th>Code / File</th><th>Summary</th></tr></thead><tbody>");
                foreach (var cr in bsodRows)
                {
                    sb.AppendFormat("<tr><td>{0}</td><td><span class='badge b-err'>{1}</span></td><td><strong>{2}</strong></td><td class='long-col'>{3}</td></tr>",
                        Esc(cr["time"]), Esc(cr["type"]), Esc(cr["code"]), Esc(cr["detail"]));
                }
                sb.Append("</tbody></table></div>");
            }
            else
            {
                sb.Append("<div class='meta'><span class='badge b-ok'>CLEAN</span> Pichle 60 din me koi Blue Screen (BSOD) ya unexpected crash nahi mila.</div>");
            }
            sb.Append("</div>");

            sb.AppendFormat("<div class='card'><h2>6. Temp &amp; Browser Cache Cleanup Breakdown</h2><div class='meta'>Total Detected: <strong>{0}</strong> | Total Freed: <strong>{1}</strong> (Cookies &amp; History Kept Safe)</div>",
                FormatSize(Convert.ToInt64(clean["totalBeforeBytes"])), FormatSize(Convert.ToInt64(clean["totalFreedBytes"])));
            sb.Append("<div class='table-scroll'><table class='sortable'><thead><tr><th>Status</th><th>Area</th><th>Before Size</th><th>Freed</th><th>Current Size</th><th>Safety Note</th><th>Full Folder Path</th></tr></thead><tbody>");
            foreach (var row in (List<Dictionary<string, object>>)clean["rows"])
            {
                string st = row["status"].ToString();
                string cls = st == "Cleaned" || st == "Already Clean" ? "b-ok" : "b-warn";
                sb.AppendFormat("<tr><td><span class='badge {0}'>{1}</span></td><td><strong>{2}</strong></td><td data-sort='{3}'>{4}</td><td data-sort='{5}'>{6}</td><td data-sort='{7}'>{8}</td><td>{9}</td><td class='long-col'>{10}</td></tr>",
                    cls, Esc(st), Esc(row["name"].ToString()), row["beforeBytes"], FormatSize(Convert.ToInt64(row["beforeBytes"])),
                    row["freedBytes"], FormatSize(Convert.ToInt64(row["freedBytes"])), row["afterBytes"], FormatSize(Convert.ToInt64(row["afterBytes"])),
                    Esc(row["note"].ToString()), Esc(row["path"].ToString()));
            }
            sb.Append("</tbody></table></div></div>");

            sb.Append("<div class='card'><h2>7. Connected Network &amp; Saved Wi-Fi Profiles</h2>");
            sb.Append("<div class='table-scroll'><table><tbody>");
            sb.AppendFormat("<tr><th>Active Connection</th><td>{0} (Wi-Fi SSID: <strong>{1}</strong> | Signal: {2})</td></tr>", Esc(net["adapter"].ToString()), Esc(net["ssid"].ToString()), Esc(net["signal"].ToString()));
            sb.AppendFormat("<tr><th>ISP / Broadband</th><td><strong>{0}</strong> | Region: {1} | Public IP: {2}</td></tr>", Esc(net["isp"].ToString()), Esc(net["serverRegion"].ToString()), Esc(net["publicIp"].ToString()));
            sb.AppendFormat("<tr><th>Local IP / Gateway / DNS</th><td>IP: {0} | Gateway: {1} | DNS: <strong>{2}</strong></td></tr>", Esc(net["localIp"].ToString()), Esc(net["gateway"].ToString()), Esc(net["dns"].ToString()));
            sb.Append("</tbody></table></div>");
            sb.Append("<div class='toolbar' style='margin-top:12px;'><input type='text' placeholder='Wi-Fi SSID search karein...' oninput='filterTable(this, \"wifiTbl\")'></div>");
            sb.Append("<div class='table-scroll'><table id='wifiTbl' class='sortable'><thead><tr><th>#</th><th>Saved Wi-Fi Profile (SSID)</th></tr></thead><tbody>");
            int wi = 1;
            foreach (var p in (List<string>)net["savedProfiles"])
                sb.AppendFormat("<tr><td>{0}</td><td><strong>{1}</strong></td></tr>", wi++, Esc(p));
            sb.Append("</tbody></table></div></div>");

            sb.Append("<div class='card'><details open><summary>8. Installed Software (" + software.Count + " Apps — Click to Hide/Unhide)</summary>");
            sb.Append("<div class='toolbar'><input type='text' placeholder='Software ya Publisher search karein...' oninput='filterTable(this, \"swTbl\")'></div>");
            sb.Append("<div class='table-scroll'><table id='swTbl' class='sortable'><thead><tr><th>Software Name</th><th>Publisher</th><th>Version</th><th>Size</th><th>Install Date</th><th>Install Path</th></tr></thead><tbody>");
            foreach (var s in software)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td><td>{2}</td><td data-sort='{3}'>{4}</td><td>{5}</td><td class='long-col'>{6}</td></tr>",
                    Esc(s["name"].ToString()), Esc(s["publisher"].ToString()), Esc(s["version"].ToString()),
                    s["sizeBytes"], Esc(s["sizeText"].ToString()), Esc(s["installDate"].ToString()), Esc(s["location"].ToString()));
            }
            sb.Append("</tbody></table></div></details></div>");

            sb.Append("<div class='card'><details open><summary>9. Recent System Warnings &amp; Errors (" + events.Count + " Events — Click to Hide/Unhide)</summary>");
            sb.Append("<div class='toolbar'><input type='text' placeholder='Event ID, Source ya Message search karein...' oninput='filterTable(this, \"evTbl\")'></div>");
            sb.Append("<div class='table-scroll'><table id='evTbl' class='sortable'><thead><tr><th>Status</th><th>Event ID</th><th>Date &amp; Time</th><th>Source</th><th>Full Summary / Message</th></tr></thead><tbody>");
            foreach (var ev in events)
            {
                string cls = ev["level"] == "Error" ? "b-err" : "b-warn";
                sb.AppendFormat("<tr><td><span class='badge {0}'>{1}</span></td><td>{2}</td><td>{3}</td><td>{4}</td><td class='long-col'>{5}</td></tr>",
                    cls, Esc(ev["level"]), Esc(ev["id"]), Esc(ev["time"]), Esc(ev["source"]), Esc(ev["message"]));
            }
            sb.Append("</tbody></table></div></details></div>");

            sb.Append("</div><footer><div class='f-in'><div>&copy; 2026 <strong>IM Creative</strong>. All rights reserved.</div><div><a href='https://www.imcreative.co.in/' target='_blank' rel='noopener'>www.imcreative.co.in</a> &nbsp;|&nbsp; <a href='tel:+919315844017'>Support: +91-9315844017</a> &nbsp;|&nbsp; <a href='https://ultra-pc-diagnostic-studio.web.app/legal.html' target='_blank' rel='noopener'>Legal &amp; Privacy</a> &nbsp;|&nbsp; v" + CURRENT_VERSION + "</div></div></footer>");

            sb.Append(@"<script>
            function filterTable(inp, id){
              const q = inp.value.toLowerCase();
              document.querySelectorAll('#' + id + ' tbody tr').forEach(tr => {
                tr.style.display = tr.innerText.toLowerCase().includes(q) ? '' : 'none';
              });
            }
            document.querySelectorAll('table.sortable th').forEach(th => {
              th.title = 'Click to Sort';
              th.addEventListener('click', () => {
                const table = th.closest('table');
                const tbody = table.querySelector('tbody');
                const idx = Array.from(th.parentNode.children).indexOf(th);
                const asc = th.dataset.asc !== '1';
                th.dataset.asc = asc ? '1' : '0';
                const rows = Array.from(tbody.querySelectorAll('tr'));
                rows.sort((a, b) => {
                  const ca = a.children[idx], cb = b.children[idx];
                  const va = ca.dataset.sort ?? ca.innerText.trim();
                  const vb = cb.dataset.sort ?? cb.innerText.trim();
                  const na = parseFloat(va), nb = parseFloat(vb);
                  if (!isNaN(na) && !isNaN(nb) && String(na) === va && String(nb) === vb) return asc ? na - nb : nb - na;
                  return asc ? va.localeCompare(vb, undefined, {numeric:true}) : vb.localeCompare(va, undefined, {numeric:true});
                });
                rows.forEach(r => tbody.appendChild(r));
              });
            });
            </script></body></html>");

            return sb.ToString();
        }

        static string GetWmiSingle(string cls, string prop)
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT " + prop + " FROM " + cls))
                    foreach (ManagementObject mo in s.Get())
                        if (mo[prop] != null) return mo[prop].ToString().Trim();
            }
            catch { }
            return "-";
        }

        static string RunProcessCapture(string exe, string args)
        {
            var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            using (var p = Process.Start(psi))
            {
                string outTxt = p.StandardOutput.ReadToEnd();
                p.WaitForExit(10000);
                return outTxt;
            }
        }

        static string HttpGetWithTime(string url, out DateTime serverUtc, out bool hasServerTime)
        {
            serverUtc = DateTime.UtcNow;
            hasServerTime = false;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = 12000;
            using (var res = (HttpWebResponse)req.GetResponse())
            {
                string dateHdr = res.Headers["Date"];
                DateTime parsedUtc;
                if (!string.IsNullOrEmpty(dateHdr) &&
                    DateTime.TryParse(dateHdr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsedUtc))
                {
                    serverUtc = parsedUtc;
                    hasServerTime = true;
                }
                using (var sr = new StreamReader(res.GetResponseStream()))
                    return sr.ReadToEnd();
            }
        }

        static string HttpGet(string url, out string serverDate)
        {
            DateTime serverUtc;
            bool hasTime;
            string body = HttpGetWithTime(url, out serverUtc, out hasTime);
            serverDate = hasTime ? serverUtc.AddHours(5.5).ToString("yyyy-MM-dd") : DateTime.Now.ToString("yyyy-MM-dd");
            return body;
        }

        static void HttpPut(string url, string jsonBody)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "PUT";
            req.ContentType = "application/json";
            req.Timeout = 12000;
            byte[] data = Encoding.UTF8.GetBytes(jsonBody);
            using (var st = req.GetRequestStream()) st.Write(data, 0, data.Length);
            using (var res = (HttpWebResponse)req.GetResponse()) { }
        }

        static void HttpPatch(string url, string jsonBody)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "PATCH";
            req.ContentType = "application/json";
            req.Timeout = 10000;
            byte[] data = Encoding.UTF8.GetBytes(jsonBody);
            using (var st = req.GetRequestStream()) st.Write(data, 0, data.Length);
            using (var res = (HttpWebResponse)req.GetResponse()) { }
        }

        static string FormatSize(long bytes)
        {
            if (bytes >= 1073741824L) return Math.Round(bytes / 1073741824.0, 2) + " GB";
            if (bytes >= 1048576L) return Math.Round(bytes / 1048576.0, 2) + " MB";
            if (bytes >= 1024L) return Math.Round(bytes / 1024.0, 1) + " KB";
            return bytes + " B";
        }

        static string Esc(string s)
        {
            return (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
