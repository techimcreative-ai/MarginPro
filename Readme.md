# IM Creative — Ultra PC Diagnostic Studio (v8.6.1)

Official licensed PC Diagnostic, Full Automation Repair & Remote Service Center platform by **IM Creative** (IT Consultancy & Services, New Delhi).

> **Current Version:** `v8.6.1`  
> **Release Type:** Stage 1 + Stage 2 + Stage 3 Unified Master Release  
> **Last Updated:** 4 December 2026

---

## 1. Architecture & Core IP Protection

- **Online-First Studio (Zero Core Code on Client PC):** The main **8-Tab Ultra PC Diagnostic Studio** (`public/service.html`) stays strictly online on Firebase Hosting. `IMC_Client_PC.exe` loads it **in RAM only** — zero `.ps1`, `.bat`, or `.html` source files are ever written to the client's hard drive.
- **Lightweight Installed Binary & Single Shortcut:** On activation, only the compiled binary installs cleanly to `C:\Program Files\IM Creative\IMC Client\IMC_Client_PC.exe` with **one shortcut (`IMC Client PC`)** on the Desktop & Start Menu, plus a clean Windows Apps & Features Uninstall entry (`--uninstall`).
- **Zero Console Window & Zero Browser Permission Popup:** `IMC_Client_PC.exe` hides the console immediately on launch and opens the animated Activation Wizard / Studio in a clean standalone Edge/Chrome App Window served from its own same-origin dynamic loopback port — eliminating Chrome/Edge `Allow/Block` permission popups and address-bar exposure.

---

## 2. Live URLs & Security

| Page / Role | Live URL | Access & Security |
| :--- | :--- | :--- |
| **Main Landing & Download Page** | `https://ultra-pc-diagnostic-studio.web.app/` | Public / Clients (Auto-updating `.exe` download, SHA-256, Mobile Diagnose Coming Soon, Support & WhatsApp QR). Reveals **Admin Smart Menu** ONLY when Admin is signed in. |
| **8-Tab Online Service Studio** | `https://ultra-pc-diagnostic-studio.web.app/service.html` | **Locked** — Loaded in RAM via licensed `IMC Client PC` (or in Admin Preview Mode for signed-in Admin). Any direct/manipulated URL redirects to `/`. |
| **Service Center Live Dashboard** | `https://ultra-pc-diagnostic-studio.web.app/dashboard.html` | **Admin Only** — Live PC Health Reports, **1-Click Remote Error Fix Commands**, and **Live Support Tickets Queue**. |
| **License Key Manager** | `https://ultra-pc-diagnostic-studio.web.app/license-admin.html` | **Admin Only** — Masked Keys (`IMC-XXXX-****-****` + 12s Eye Toggle), Client GST Registration + 1-Click Copy Invoice, Deferred Activation Expiry, and **Offline Activation Code Generator**. |

---

## 3. Complete v7.1 Features & Bug Fixes

### A. Animated Activation Wizard & Offline Licensing (Stage 2 Complete)
1. **Landing-Page-Themed Animated Wizard:** Deep slate-indigo canvas (`#35355a`), rotating translucent gears, floating white rounded cards, PC Hardware Card (`PC Name`, `Make`, `Model`, `Serial No`, `Date`, `PC ID` + 1-Click Copy), 4 segmented license input boxes (`IMC - XXXX - XXXX - XXXX` + Paste), animated progress checklist, and Activation Successful summary card.
2. **2 Activation Modes Only:**
   - **Online Cloud Activation:** Real-time Firebase validation, Single-PC Hardware Lock, System Date Anti-Tamper check (vs Key Generated Date & real server IST time), and Deferred Activation-Based Expiry.
   - **Offline Activation Code (No Internet / Missing Driver):** Admin generates a PC-locked HMAC-SHA256 signed `IMCOFF-...` code in `license-admin.html`. `IMC Client PC` validates it 100% offline with AES-256 machine-bound encrypted vault (`lic.vault`) and anti-backdate clock high-water-mark protection (`clock.dat`).
3. **Restart-Safe Background Auto-Sync:**
   - Diagnostic reports generated offline are saved locally and queued in an encrypted pending sync queue (`pending_sync.json`).
   - Windows Scheduled Task (`IMCreative_Client_AutoSync`) silently runs `IMC_Client_PC.exe --sync-only` at logon & every 10 minutes — automatically uploading pending reports to the Live Dashboard as soon as internet connects, even after app close or PC restart.

### B. Full 8-Tab Automation Studio & Service Center Remote Control (Stage 3 Complete)
1. **Live Scorecard + ALL-IN-ONE Diagnose & Auto-Fix** top strip.
2. **Tab 1 (Full Report):** 16-Point Checkup + Single Consolidated HTML Report (`Desktop\IM_Creative_Reports\IM_Creative_PC_Report_<PCName>.html`), Installed Software & Bloatware Uninstaller, Default Apps Fix.
3. **Tab 2 (Hardware & Speed):** Built-in Left/Right Stereo Speaker Test, Live Microphone Level Meter, Full-Screen LCD Dead-Pixel Color Test, Interactive Keyboard Test, C: Drive SSD TRIM / Defrag Optimizer, Resource Monitor.
4. **Tab 3 (Auto-Fix & Cleanup):** 1-Click 8-Step Safe Auto-Fix Engine (Restore Point + Registry Backup, Temp/Prefetch/Browser Cache & Recycle Bin, Exact India IST Time Sync, Proxy OFF + DNS Flush, Firewall & Defender ON, Unlock TaskMgr/CMD/Regedit Malware Locks, Spooler/Audio/BT Services Repair, C: Optimize) + Antivirus C: & USB Scan.
5. **Tab 4 (Drivers & Updates):** Brand & Model Aware Auto Driver & Microsoft Catalog Installer, Windows OS Update Blocker & Unblocker (365-Day Safe Pause / Hard Block / Driver-Only Toggle / Restore), Safe App Updater (Freeware vs Paid License protection + Step-by-Step Y/N), Microsoft Store Updates, IMC Client Self-Update.
6. **Tab 5 (Printer, NAS & Sharing):** 1-Click Print Spooler & Queue Clear, Physical Printers list (skipping virtual PDF/Fax printers) + Test Print, LAN Printer & NAS SMB Sharing Auto-Fix (Firewall, Network Discovery, FDResPub, SMB).
7. **Tab 6 (Wi-Fi, Keys & Tools):** Local-Only Wi-Fi Passwords Notepad (never uploaded online), Local BIOS OEM Windows Key viewer, Startup Apps Manager, Disk Cleanup, Device Manager.
8. **Tab 7 (Deep Repair):** Risk-Gated SFC `/scannow`, DISM `/RestoreHealth`, CHKDSK Read-Only, Full Network Winsock/IP Reset, RAM Hardware Diagnostic (`mdsched`), 60-Sec Performance Report (`perfmon`).
9. **Tab 8 (Remote, Sync & Mobile):** Microsoft Quick Assist + Admin Black-Screen UAC Fix toggle, Windows Remote Assistance, Live Support Ticket submission to Service Center Dashboard, Force Cloud Sync, and Mobile Diagnose (Android APK — Coming Soon).
10. **Service Center Remote Error Fix (`dashboard.html`):** Admin can send remote diagnostic & repair commands (`Remote Full Diagnostic`, `8-Step Auto-Fix`, `Temp Clean`, `Antivirus Scan`, `Printer Spooler Fix`, `Quick Assist`) directly to any online licensed PC and view live completion results.

---


### C. v7.1 Critical Fixes (Native Setup Dialog, Direct Online Bridge & Full Uninstall)
1. **Compact Native Windows Setup & Activation Dialog (Always-on-Top):** Replaced the oversized browser-based activation window with a true native Windows FixedDialog (`580 x 485`, centered, no Minimize/Maximize buttons, IMC logo icon, `TopMost = true` so clicking outside never hides it, and native Windows `Clipboard` Paste with zero clipboard permission popup).
2. **100% Online-First Service Studio Bridge:** After activation (and on every future launch from the `IMC Client PC` Desktop shortcut), `IMC_Client_PC.exe` runs silently in the background (no console, no window) and opens the live online `https://ultra-pc-diagnostic-studio.web.app/service.html` directly in the browser. Fixed `callBridgeApi` in `service.html` to connect directly to `http://127.0.0.1:48620` with full CORS & Private Network Access headers so all 8 tabs execute live PC actions from the online browser.
3. **Auto-Preconfigured Chrome & Edge Policies:** As Administrator, `IMC_Client_PC.exe` configures official Chrome & Edge registry policies (`LocalNetworkAccessAllowedForUrls`, `LoopbackNetworkAccessAllowedForUrls`, `InsecurePrivateNetworkRequestsAllowedForUrls`, `AudioCaptureAllowedUrls`) for `https://ultra-pc-diagnostic-studio.web.app` to suppress repetitive browser permission popups.
4. **Instant Auto-Exit on Browser Tab Close:** Closing the online Service Studio tab triggers a `pagehide` beacon (`/api/tab-closed`) with a 3-second refresh grace period, automatically shutting down the background `IMC_Client_PC.exe` process cleanly.
5. **100% Complete Uninstall:** Uninstalling `IM Creative - IMC Client PC` from Programs & Features terminates any running background instance, removes shortcuts, scheduled task, registry keys, vault cache, browser policies, and executes self-deletion from `%TEMP%` so `C:\Program Files\IM Creative\IMC Client\IMC_Client_PC.exe` and its folder are completely deleted.
6. **Offline Code Generator Expiry Fix (`license-admin.html`):** Recalculates expiry from today when generating an offline code for an existing expired license key.

---


### D. v7.2 Master Upgrades (Zero Idle Drop, Parallel Multi-Tasking, Before-vs-After Report & Quota Optimization)
1. **Zero Idle Auto-Kill & Async Background Job Engine (`/api/job/start`, `/api/jobs`):** Removed the 30-second idle disconnect completely so `IMC_Client_PC.exe` stays connected for hours until the user closes the Studio tab or clicks **Exit Studio**. Long-running tasks (Antivirus Scan, SFC, DISM, Full Diagnostic, 8-Step Auto-Fix) run asynchronously in background threads with zero HTTP timeout, and UI polls local `127.0.0.1` every 1.5s **only while jobs are active** (0% internet/Firebase quota) and re-attaches seamlessly across `F5` refreshes.
2. **Smart Parallel Multi-Tasking + Live `RUN` (Green) / `RUNNING` (Blue) / `WAIT` (Red) Badges:** Replaced the global single-task lock with Smart Conflict Groups (`DISK_OS`, `DIAG`, `AV`, `WU_DRIVER`, `APP_PKG`, `PRINTER`, `NET_RESET`, `NONE`). Non-conflicting commands run simultaneously (e.g., Antivirus + Cleanup + Driver Scan + Printer Fix + Hardware Tests), while conflicting buttons automatically show a red `WAIT` badge with a tooltip explaining which task is running, alongside a live **Parallel Background Tasks Strip**.
3. **Single Consolidated Report with "Before vs After" Comparison & Repair Timeline:** Still maintains strictly **1 single report file** on Desktop (`IM_Creative_PC_Report_<PCName>.html`), now featuring **Section 0: Before vs After Comparison & Repair History** comparing First Scan (Baseline), Previous Scan, and Current Scan metrics (Health, RAM %, Temp Junk, System Errors, Missing Drivers, Antivirus) plus a timestamped log of all repairs performed.
4. **Expanded Browser & System Permission Fixes:** Auto-configures Chrome, Microsoft Edge, and Brave policies across both `HKLM` and `HKCU` with exact origin and `[*.]` wildcard patterns (`LocalNetworkAccessAllowedForUrls`, `LoopbackNetworkAccessAllowedForUrls`, `InsecurePrivateNetworkRequestsAllowedForUrls`, `AudioCaptureAllowedUrls`, `VideoCaptureAllowedUrls`), adds system-wide `WindowsApps` fallback for `winget.exe` under elevated admin sessions, and adds `sc.exe` fallback for protected Windows Update services.
5. **Firebase Free-Tier Quota Optimization:** Increased remote command polling interval from 7 seconds to 30 seconds so 50–100 concurrent licensed PCs stay comfortably within Firebase Free Tier limits.

---


### E. v7.3 Critical Fixes (Fresh PC / Sandbox Activation Crash & Safe App Updater Parser)
1. **Fixed Fresh PC & Windows Sandbox Startup Crash (`System.Drawing` Assembly Token):** Corrected `System.Drawing` PublicKeyToken (`b03f5f7f11d50a3a`) in `WinUi` with automatic `RuntimeEnvironment.GetRuntimeDirectory()` DLL fallback, explicit `Type.EmptyTypes` reflection calls, and a top-level native `MessageBoxW` + `startup_error.log` crash guard so the Activation Setup Dialog opens reliably on every new PC and Windows Sandbox.
2. **Fixed Safe App Updater (`winget`) Column Parsing & Upgrades:** Replaced fragile space-splitting with exact right-to-left parsing, `< 1.2.3` version normalization, truncated-ID (`…`) filtering, `--include-unknown --disable-interactivity` upgrade support with interactive fallback, and clear failure reasons + no-scroll compact table layout in `service.html`.

---


### F. v7.4 Master Upgrades (Dual-Anchor Hardware Binding & Multi-PC License Keys)
1. **Clone-Proof Dual-Anchor Hardware Binding (`Branded` & `Assembled` PCs):**
   - **Branded PCs:** Bound using **Anchor 1 = PC BIOS Serial Number** + **Anchor 2 = Onboard Physical PCI LAN/Wi-Fi MAC ID** (automatically excluding VPN, Bluetooth, USB, Hotspot & Virtual adapters).
   - **Assembled PCs:** Bound using **Anchor 1 = Motherboard Serial / Valid UUID** (ignoring placeholder strings like `Default string` or `To Be Filled By O.E.M.`) + **Anchor 2 = Onboard Physical PCI LAN/Wi-Fi MAC ID**.
   - **Smart Match Rule (Either 1 Match = Active):** If a PC gets a fresh pendrive Windows install, BIOS update, or single hardware change, matching **either** Anchor 1 or Anchor 2 keeps the license active without wasting a seat or needing Admin unlock. If **both** anchors differ (e.g. 100 cloned SSD images on different PCs), unauthorized PCs are blocked immediately.
2. **Multi-PC License Keys (`1, 5, 10, 20, 50, 100` or Custom PCs):**
   - Admin can generate single-PC (`1 PC`) or multi-PC corporate keys (`5, 10, 20, 50, 100`, or any custom seat count) in `license-admin.html`.
   - Live table shows **`Active: X / Y PCs (Z Bache Hain)`** with a visual progress meter and a **`Manage PCs`** modal listing every bound PC (Name, Branded/Assembled Type, Make/Model, Serial Anchor, Onboard MAC, Dates) with 1-click individual **Remove PC**, **Unlock All PCs**, and live **Update PC Limit** controls.
   - Common expiry starts on the 1st PC activation; once `X/X` seats are full, any extra PC is blocked with `[LIMIT FULL]`.

---


### G. v7.5 Master Upgrades (Light/Dark Theme Toggle & Bilingual Hindi/English Switcher)
1. **Dual-Mode Light Glass / Dark Slate Theme Switcher:** Added a quick dropdown theme toggle in the top navbar (`Light Glass` vs `Dark Slate`) that instantly updates CSS variables with persistent localStorage memory, preserving 3D white-glass depth and active perimeter chasing borders.
2. **Bilingual English & Hindi (हिंदी) Dropdown Switcher:** Built-in translation toggle for non-technical users, seamlessly translating key navigation items, status pills, and log notifications in real time.

---


### H. v7.6 Master Upgrades (3-Column 3D White-Glass Tech UI, Live Module Animations, Clean Native Dialog & Direct Admin Routing)
1. **True 3-Column 3D White-Glass Tech Interface (`public/service.html` & `public/dashboard.html`):**
   - **Clean Indigo Canvas:** Deep corporate indigo `#35355a` background with subtle rotating gears (matching landing page; zero aurora fog, zero background graphs).
   - **Left Sidebar Panel:** IM Creative Logo, User & PC Hardware details (`Branded PC` / `Unbranded PC`), Main Dashboard button, Report & Result buttons (`Single PC Report`, `Open Reports Folder`, `Local Wi-Fi Passwords`, `Windows OEM Key`) or Admin Navigation links, and bottom Exit / Logout button.
   - **Center Dynamic Stage + Bottom Activity Log:** Live KPI scorecards + dedicated 3D animated visual dashboard for every selected/running action (Health Score Ring, SSD TRIM 3D Isometric Sector Alignment + Speed Meter, Antivirus 360° Cyber Radar, 8-Step Glowing Circuit, Cleanup Vortex, Printer/LAN/Remote Signal Tunnel, Hardware Diagnostics Wave) with an active chasing perimeter glowing border, plus bottom-center Live Automation & Activity Log.
   - **Right Smart Action Panel:** Search box + all 49 real actions organized across 8 collapsible categories in `service.html` (with all 9 interactive modals & Fullscreen LCD test preserved 100%) and Smart Remote Control panel in `dashboard.html`, complete with live `RUN` / `RUNNING` / `WAIT` badges and active chasing glowing borders.
2. **Full-Website Light Glass / Dark Slate Theme & English / हिंदी (Hindi) Dropdown Switchers:** Added across all 4 HTML pages (`index.html`, `service.html`, `dashboard.html`, `license-admin.html`) with persistent `localStorage` sync and zero JS errors.
3. **Clean Native Windows Setup Dialog (`IMC_Client_PC.cs`):** Removed all technical jargon (`Bridge`, `Dual-Anchor Lock`, `Anchor 1/2`), shows clean `Branded PC` / `Unbranded PC`, added smooth animated glowing border on activation panel & key input fields, fixed `&` display (`&&`), and made bottom Support Phone (`+91-9315844017`) and Website (`www.imcreative.co.in`) clickable hyperlinks.
4. **Fixed Direct Admin Login Routing & No-Cache Headers (`firebase.json`):** Explicit rewrites for `/dashboard`, `/license-admin`, and `/service` before `**` fallback, plus `Cache-Control: no-cache, no-store, must-revalidate` on `**/*.html`.

---


### I. v7.6.1 Polish Upgrades (Zero Duplicate Buttons, 48 Unique Animated Graphics & Clean Output Filter)
1. **Zero Duplicate Buttons (`public/service.html`):** Moved all Report, Result, Support & Sync buttons (`Open Single PC Report`, `Open Reports Folder`, `60-Sec Performance Report`, `Local Wi-Fi Passwords`, `Windows OEM Key`, `Raise Support Ticket to Service Center`, `Cloud Sync Status & Force Sync`) exclusively to the **Left Sidebar** and removed all duplicates from the **Right Smart Action Panel**.
2. **Center Stage Sync on Left Sidebar Click:** Clicking any Left Sidebar button now automatically updates the Center Stage heading, category badge, unique animated visual, and result box to match the clicked action.
3. **48 Unique Live Animated SVG Graphics (Zero Repetition):** Every single button across the Left Sidebar and all 8 Right Panel categories now has its own dedicated, distinct animated SVG visual tailored to that exact tool.
4. **Eliminated `#< CLIXML <Objs...` Technical Noise (`IMC_Client_PC.cs`):** Silenced PowerShell progress XML streams (`$ProgressPreference = 'SilentlyContinue'`) and added `CleanPowerShellOutput` sanitization so popups and result boxes (such as Windows OEM Key) display only clean, readable text.

---


### J. v7.7 Master Upgrades (Dedicated Ticket Management Portal, 2-Tab Client Ticket Popup with Screenshots, Clean Non-Technical Client Copy & Light/Dark Contrast Fixes)
1. **Dedicated Admin Ticket Management & Customer Queue Page (`public/tickets-admin.html`):**
   - Linked directly from Live Dashboard's Left Sidebar **Support Tickets** button (with live open-ticket badge) and Admin Smart Menu bars.
   - Displays Top KPI cards (`Total Tickets`, `Open`, `In Progress`, `Closed`), Search + Priority/Status filters, Customer Ticket Queue table (Ticket No., Date, Client & PC Info, Address, Contact, Issue, Screenshot thumbnail + fullscreen Lightbox, Technician, Priority & Status), and an active glowing **Ticket Assignment & Dispatch Panel** (Technician Name with history datalist, Contact No., Location & City, Assign Date, Expected Date, Priority `Low/Medium/High`, Status `Open/In Progress/Closed`, Remarks, 1-Click WhatsApp to Technician & Client, Print Job Sheet, and Export CSV/Excel).
2. **Upgraded Client 2-Tab Support Ticket Popup (`public/service.html` & `IMC_Client_PC.cs`):**
   - **New Ticket Tab:** Client Name, Contact / WhatsApp No., Full Address & City, Issue Description, and compressed Screenshot Upload with live thumbnail preview. Keeps the existing `TKT-YYYYMMDD-HHmmss` ticket number format.
   - **My Tickets (Follow-Up) Tab:** Shows all submitted tickets from this PC with Ticket No. (+ 1-Click Copy), Complaint Date, Live Status (`Open / In Progress / Closed`), Assigned Technician details, Remarks, and clickable Uploaded Screenshot Preview for easy call follow-up.
3. **Clean, Reassuring Client-Facing Language:** Removed `Cloud Sync & Force Sync` button from Client Left Sidebar and eliminated all technical/sync/scary terms (`Service Center par sync`, `Cloud Sync`, `Not Synced`, `winget`, `bridge`, `Registry`) from client popups, labels, logs, and results while keeping background dashboard sync active silently.
4. **Complete Light Glass & Dark Slate Contrast Fixes:** Audited and fixed contrast across all 5 HTML pages (`service.html`, `dashboard.html`, `tickets-admin.html`, `index.html`, `license-admin.html`), including Interactive Keyboard keys, modals, form inputs, focus states, hover cards, badges, and SVG labels.

---


### K. v7.7.1 Ticket Management Workflow & Client Preview Upgrades
1. **PC Brand, Model & Serial Number on Every Ticket (`IMC_Client_PC.cs` & `public/tickets-admin.html`):** Automatically stores and displays `Make/Model` (Dell, HP, Lenovo, etc.) and `PC Serial No.` in the Ticket Queue, Right Panel, Print Job Sheet, and CSV export — with automatic fallback lookup from synced PC reports for older tickets.
2. **Direct Table Priority & Status Dropdowns + Mandatory Close Remark Popup + Permanent Closed Lock:**
   - Change Priority (`Low/Medium/High`) or Status (`Open/In Progress/Closed`) directly in the queue table.
   - Selecting `Closed` opens a mandatory **Close Ticket Popup** with auto Close Date & Time and Close Remark.
   - Added a **Closed Info** column right after **Action** displaying Close Date & Close Remark.
   - Once `Closed`, the ticket is **permanently locked** (Priority/Status dropdowns and Edit button become unhighlighted and non-editable; Print, Preview & Delete remain available).
3. **2-Mode Right Panel (`Make Changes` vs `Assign Again (New)`) + Searchable India City Dropdown:**
   - Already-assigned tickets default to **`Make Changes`** (Technician locked; quick edit for Priority, Status & Notes + `Save Changes`).
   - Full technician reassignment only unlocks when clicking **`Assign Again (New)`**, featuring an auto-populated Indian Cities & Delhi NCR dropdown (`<datalist>`) that also supports manual typing.
4. **Client Form Polish & Live Technician Details (`public/service.html`):** Replaced sample placeholders with clean `Type here`, and added live auto-refresh in `My Tickets (Follow-Up)` so clients immediately see Assigned Technician Name, Contact, City, Assign Date, Priority, Live Status, Closing Remark, and Screenshot Preview.

---


### L. v7.7.2 Report Before-vs-After Upgrade, Real PC Serial Number Fix & Uniform Clean Header/Footer
1. **True Before-vs-After Single PC Report + All Studio Action Buttons Logged (`IMC_Client_PC.cs` & `public/service.html`):**
   - Captures a real pre-fix baseline snapshot (`firstScan`) before any cleanup/repair runs.
   - Records **Before Status (Pehle)**, **After Status / What Changed (Abhi)**, and **Result Status** for EVERY backend and browser button (including Speaker L/R, Live Microphone, LCD Color, and Interactive Keyboard tests) and automatically updates the Single HTML Report (`IM_Creative_PC_Report_<PCName>.html`) on every action and on `Open Single PC Report`.
2. **Real PC Serial Number Fix (Zero `N/A`):**
   - `IMC_Client_PC.cs` reads serial numbers across 4 WMI sources (`Win32_BIOS`, `Win32_ComputerSystemProduct.IdentifyingNumber`, `Win32_SystemEnclosure`, `Win32_BaseBoard`) and stores both `serialNo` and `serialAnchor`.
   - `public/tickets-admin.html` resolves PC Brand/Model & Serial Number across 3 live sources (`support_tickets`, `reports`, and `licenses -> boundPcs`) so even previously created tickets display the real hardware Serial Number immediately.
3. **Zero Repeated Version/Words & Uniform Clean Footer Across All 5 Pages + Report:**
   - Removed version numbers from all `<title>` tags, top headers, headings, logo subtitles, and pills; kept version strictly in the clean bottom footer (`© 2026 IM Creative. All rights reserved. | www.imcreative.co.in | Support: +91-9315844017 | v7.7.2`) with zero city/pincode clutter in footers.

---


### M. v8.0 Major Diagnostic, Repair & Pro Technician Engine Upgrade (100% Original Code)
1. **Why Is My PC Slow? — Root-Cause Health Doctor:** Detects exact causes of slowness (Full C: Drive, High RAM + Top 6 Apps, Heavy Startups, Temp Junk, Broken Drivers, BSOD Crash Dumps, Long Uptime) with 1-Click Fix buttons directly inside the modal.
2. **18-Point Deep Safe Cleanup + Large Folder Space Analyzer:** Pre-scans 18 safe/caution Windows, Update, Browser, WER & Crash Dump targets with expected GB preview, running-browser warning, and Top 15 Largest Folders visual space analyzer.
3. **Native Windows SSD / HDD SMART Health & Blue Screen (BSOD) Crash Analyzer:** Reads real physical drive Health, Temperature, Remaining Life/Wear & I/O Errors plus last 60 days BSOD Minidumps & Kernel-Power/WHEA crashes — integrated into both live Studio modals and the Single PC Report.
4. **Reversible Windows Speed & Clutter Cleaner:** Toggle Windows ads, tips, telemetry, startup delay, Win11 End Task, Classic Context Menu & File Extensions with a 1-Click **Restore Windows Defaults (Undo All)** safety button.
5. **Customizable 8-Step Auto-Fix + Microsoft-Order Master Deep Repair (`DISM` -> `SFC`) + Fast `pnputil` Broken/Unsigned Driver Audit:** Full checkbox control for Auto-Fix, official 4-step Microsoft repair sequence, WinSxS cleanup, and deep Winsock/TCP/IPv4/IPv6 network reset.
6. **Legal On-Demand Official Microsoft Sysinternals & Pro Technician Toolbox:** Launches official Microsoft Sysinternals tools (`Autoruns`, `Process Explorer`, `TCPView`, `RAMMap`, `Procmon`) directly from `live.sysinternals.com` on demand (zero bundled third-party binaries) plus official pages for CrystalDiskInfo, BlueScreenView, DDU & Emsisoft.
7. **Full Online, Remote & Offline Parity:** Upgraded Offline Fallback Studio and Admin Live Dashboard Remote Control Panel to support the new v8.0 engines while preserving Dual-Anchor Licensing, Multi-PC seats, and Auto-Sync 100%.

---


### N. v8.0.1 Stability, Remote Control & UI Polish Fixes
1. **Service Center Remote Control Engine Fixed:** Fast 5-second polling (immediate first check), dual PC-ID lookup (`PcId` + `LegacyPcId`), live PC Online/Offline presence indicator (`● ONLINE` / `○ OFFLINE`), and unified `JobsList` execution so incoming remote commands immediately appear in Client Studio's Live Activity Log (`[REMOTE] Service Center se remote command aaya hai — Kripya wait karein...`) and Remote Alert Banner.
2. **Live Ticking Timers & Double-Click Lock on Both Client Studio & Admin Dashboard:** Active commands tick live (`RUNNING 00:14` / `PENDING 00:03`), conflicting buttons lock with red `WAIT` to prevent duplicate execution, and buttons automatically unlock back to green `RUN` with exact completion time (`DONE 00:42`) once finished. Added a 1-click Cancel/Reset button on Dashboard for stuck commands on offline PCs.
3. **2026 Chrome/Edge v146+ Local Network Permission Fix:** Added Microsoft's official new split registry policies (`LoopbackNetworkAllowedForUrls` & `LocalNetworkAllowedForUrls`) across `HKLM` & `HKCU` (64-bit & 32-bit views) for Chrome, Edge, WebView2 & Brave to eliminate the `"Access other apps and services on this device"` prompt.
4. **Strict Close-Button-Only Modals:** Removed all accidental outside-click backdrop closing handlers across all 5 HTML pages.
5. **Admin Login Password View Eye (`👁` / `🙈`):** Added show/hide password eye toggles on `dashboard.html`, `license-admin.html`, and `tickets-admin.html`.
6. **Select All / Deselect All Checkboxes Everywhere:** Added header Select All checkboxes + quick Safe/Clear bars on `appUpdaterModal`, `deepCleanupModal`, `tweaksModal`, `autoFixCustomModal`, and `driverWuModal`.

---


### O. v8.1 Technician Registration & Isolated Remote PC Studio
1. **Technician Registration & Staff Manager (`public/tickets-admin.html`):**
   - Auto-generated sequential Technician Registration Numbers (`TECH-001`, `TECH-002`, ...) with Full Name, Contact, City, unique Login ID, salted SHA-256 encrypted Password (`tech_auth/{loginKey}` & `technicians/{techId}`), 1-Click Copy Credentials, Password Reset, Block/Unblock, and Delete.
   - Ticket Assignment Right Panel features a Registered Technician Dropdown that auto-fills Technician Reg. No., Name, Contact & City and automatically maintains real-time `tech_assignments/{techId}/{ticketId}` access records.
2. **Direct Technician Remote Login & Isolated Ticket Dropdown (`public/service.html`):**
   - Opening `service.html` directly without local `IMC Client PC` displays a clean Technician Login screen (Login ID + Password with Eye toggle). Client PCs launching via `IMC_Client_PC.exe` still bypass login automatically.
   - Logged-in Technicians see ONLY their own active (`OPEN` / `IN_PROGRESS`) assigned tickets in a dropdown with live `● ONLINE` / `○ OFFLINE` PC presence (`pc_presence/{pcId}/info`).
   - Selecting a ticket and clicking **Go** opens the full 3-Column Service Studio strictly locked to that ticket's assigned Client PC — enforced server-side in `database.rules.json` so zero cross-PC access or conflict is possible, with instant revocation the moment a ticket is closed or reassigned.
3. **Full Remote Interactive Modal Parity (`IMC_Client_PC.cs` + `public/service.html`):**
   - Remote commands now carry full structured action payloads and return complete diagnostic/repair results (`resultData`), allowing Technicians to remotely operate Slow PC Doctor, 18-Point Deep Cleanup, Disk Space Analyzer, SSD/HDD SMART Health, BSOD Crash Analyzer, Drivers & Windows Updates, Windows Update Blocker, Safe App Updater, Bloatware Uninstaller, Startup Manager, Printers & Test Print, Windows OEM Key, Remote Before-vs-After Report Summary, and all Deep Repairs with live ticking timers and Technician attribution in Client PC's Live Log.

---


### P. v8.2 Legal Shield, Mandatory EULA Agreement & Zero Data Selling Privacy Policy (English)
1. **Built-in Offline Legal Reader & Mandatory "Yes, I Agree" Lock (`IMC_Client_PC.cs`):**
   - Activation & Setup dialog now includes a clickable **"Read License Agreement (EULA), Privacy Policy (No Data Selling) & Legal Warning"** link opening an embedded offline scrollable Legal Reader window with a **"Yes, I Agree & Continue"** button.
   - Users must tick the mandatory **"Yes, I have read and agree..."** checkbox before the **Activate & Install IMC Client** button unlocks.
   - Verifiable acceptance proof (`eulaAccepted`, `eulaVersion`, `eulaAcceptedAt`) is saved in both the encrypted local vault (`lic.vault`) and Firebase `licenses/{key}/boundPcs/{slotId}` (visible to Admin in License Manager -> Manage PCs).
2. **Dedicated Online Legal Center (`public/legal.html` + `/legal`, `/privacy`, `/terms`, `/eula`):**
   - Pure English legal compliance portal covering: (1) End-User License Agreement (EULA), (2) Intellectual Property & Anti-Copy Legal Warning under Indian Copyright Act, 1957 & IT Act, 2000, (3) Privacy Policy with strict Public Data Not Selling Guarantee (DPDP Act, 2023), (4) Remote Support Consent & Liability Disclaimer, and (5) Strict No-Refund Policy & New Delhi Courts Jurisdiction.
   - Linked in the footer across all web pages, Single PC Report, and source code copyright headers.

---

## 4. Repository Structure & How to Upload Updates

```text
Ultra-PC-Diagnostic-Studio/
├── .github/workflows/auto-release.yml   # Auto-builds IMC_Client_PC_v8.2.exe + Publishes Release + Deploys Firebase
├── IMC_Client_PC.cs                     # C# 5.0 Client (Animated Wizard + Offline Vault + Auto-Sync + 8-Tab Engine)
├── version.txt                          # 8.2
├── release_notes.txt                    # Release notes for website & auto-updater
├── firebase.json                        # Hosting redirects & security headers
├── database.rules.json                  # Strict Admin lock + active license rules (licenses, reports, remote_commands, support_tickets)
├── Readme.md                            # This documentation
└── public/
    ├── index.html                       # Main Landing & Download Page
    ├── service.html                     # Locked 8-Tab Online Studio (Loaded in RAM by IMC Client PC)
    ├── dashboard.html                   # Admin Live PC Dashboard + Remote Control
    ├── tickets-admin.html               # Admin Ticket Management, Customer Queue & Technician Assignment
    ├── license-admin.html               # Admin Masked License Manager + GST Invoice + Offline Code Generator
    └── legal.html                       # Official English EULA, Anti-Copy Warning, Privacy Policy & No-Refund Terms
```

### Uploading to GitHub (Auto-Overwrite — Do NOT Delete Old Files)
1. Extract `IMC_Ultra_PC_Studio_v8.2_Master.zip`.
2. Open `https://github.com/imcreative-co-in/Ultra-PC-Diagnostic-Studio` (**Code** tab) -> **Add file -> Upload files**.
3. Select all files and the `public` folder **inside** the extracted folder and drag-and-drop them into GitHub.
4. Keep **Commit directly to the main branch** selected and click **Commit changes**.
5. Wait 3–4 minutes in **Actions** for the green checkmark *(never click Re-run on older builds)*. Existing `v6.3` clients will automatically update to `v8.6.1`, and the main website will show **`IMC_Client_PC_v8.2.exe`**.

---

## 5. Official Technical Support — IM Creative

- **Website:** http://www.imcreative.co.in/
- **Support Helpline & WhatsApp:** +91-9315844017
- **Technical Support Email:** tech.imcreative@gmail.com
- **General / Sales Email:** info@imcreative.co.in
- **Office Address:** 1474A/13, Tughlakabad, New Delhi - 110044, India


---

### Step 4 — Android Mobile Diagnose App & 4-OS Cloud Build (v8.6.1)
- **4 Supported Operating Systems:** Windows (`.exe`), Linux (`.deb`), macOS (`.dmg`), and Android (`.apk` direct install + `.aab` Google Play Store bundle).
- **Compact Hero OS Switcher:** All 4 OS selector buttons are placed cleanly inside the top Hero card above the 1-2-3 steps for instant access without scrolling.
- **Android Mobile Diagnose (`android/`):** Native Android Studio/Gradle project (API 35 Play Store ready) with IM Creative License Key + Offline Code (`IMCOFF-...`), Mandatory Built-in EULA Lock, Battery/Temp/RAM/Storage/Wi-Fi Ping Checkup, Multi-Touch & Dead Pixel Test, Speaker/Earpiece/Mic/Camera/Vibration/Sensors Tests, Shareable Before/After HTML Report, Support Tickets, and Live Admin Dashboard Sync (`Android` badge).
- **Google Play Store Guide:** See `android/PLAY_STORE_LAUNCH_GUIDE.txt` for copy-paste Play Console details and Data Safety answers.
