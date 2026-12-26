# MarginPro — Invoice GST & Net Profit Calculator

![Version](https://img.shields.io/badge/Version-v1.1.0-2563eb?style=flat-square)
![Platform](https://img.shields.io/badge/Platform-Web%20%7C%20Mobile%20APK%20View-059669?style=flat-square)
![Dependencies](https://img.shields.io/badge/Dependencies-Zero%20(Offline%20Ready)-0f172a?style=flat-square)

> **Created by IM Creative**

## Overview

**MarginPro** is a lightweight, zero-dependency, offline-ready invoice margin and net profit calculator designed for fast billing and procurement data entry. It automatically removes 18% inclusive GST, calculates customizable **Department** and **Company** percentage shares (`1%–100%` dropdowns), and tracks the combined **Grand Total (FINALLY)** across multiple invoice items.

---

## Key Features

- **Exact 18% GST Basic Extraction:** Automatically converts gross Lending and Sale prices into basic pre-GST values using the exact `÷ 1.18` divisor.
- **Customizable Share Dropdowns (`1%` to `100%`):** Select any integer percentage from `1%` to `100%` for both **Department %** (default `35%`) and **Company %** (default `15%`).
- **Two-View Mode Switcher:** Switch instantly between **Desktop Web View** and **Mobile APK View** (`412px` Android viewport) with real-time state synchronization.
- **Multi-Item Invoice Ledger & Grand Total:** Add multiple items to an invoice, review column-wise totals, and view the color-coded **GRAND TOTAL (FINALLY)** net profit/loss banner at the bottom.
- **Auto-Save, CSV Export & Print:** Entries persist automatically in browser `localStorage`, export cleanly to `.csv` for Excel, and support one-click print formatting.
- **100% Offline & GitHub Pages Ready:** Built with pure HTML, CSS, and JavaScript—no external CDNs, frameworks, or build steps required.

---

## Exact Calculation Formula

| Step | Metric | Formula |
| :--- | :--- | :--- |
| 1 | **Lending Basic** | `Lending Price ÷ 1.18` |
| 2 | **Sale Basic** | `Sale Price ÷ 1.18` |
| 3 | **Total Margin** | `Sale Basic − Lending Basic` |
| 4 | **Department Share** | `Sale Basic × (Department % ÷ 100)` *(Default: 35%)* |
| 5 | **Company Share** | `Sale Basic × (Company % ÷ 100)` *(Default: 15%)* |
| 6 | **FINALLY (Net Profit / Loss)** | `Total Margin − Department Share − Company Share` |

### Verified Examples

| Lending | Sale | Lending Basic | Sale Basic | Total Margin | Dept (35%) | Company (15%) | FINALLY |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `200.00` | `400.00` | `169.49` | `338.98` | `169.49` | `118.64` | `50.85` | **`0.00`** |
| `500.00` | `1,500.00` | `423.73` | `1,271.19` | `847.46` | `444.92` | `190.68` | **`+211.86`** |

---

## Repository Files

```text
├── index.html       # Complete self-contained MarginPro web application
├── manifest.json    # Web App / Android WebView APK manifest
├── .nojekyll        # Ensures fast static asset serving on GitHub Pages
├── README.md        # Project overview and GitHub deployment guide
└── USER_GUIDE.md    # Step-by-step operating manual for end users
```

---

## How to Deploy on GitHub Pages

1. Extract the ZIP archive on your computer.
2. Create a new **Public** repository on [GitHub](https://github.com) (for example: `marginpro-calculator`).
3. Click **Add file → Upload files**.
4. Drag and drop all extracted files (`index.html`, `manifest.json`, `.nojekyll`, `README.md`, `USER_GUIDE.md`) and click **Commit changes**.
5. Open **Settings → Pages** in your repository.
6. Under **Build and deployment → Branch**, select `main` and `/ (root)`, then click **Save**.
7. Wait 1–2 minutes and open your live app at:
   `https://<your-username>.github.io/<repository-name>/`

---

## Documentation

For detailed step-by-step usage instructions, see **[USER_GUIDE.md](./USER_GUIDE.md)**.

---

**MarginPro v1.1.0** — Created by **IM Creative**
&copy; 2026 IM Creative. All rights reserved.
