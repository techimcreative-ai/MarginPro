# MarginPro — Invoice Margin & Auto Sale Price Calculator

![Version](https://img.shields.io/badge/Version-v1.4.0-2563eb?style=flat-square)
![Hosting](https://img.shields.io/badge/Hosting-GitHub%20Pages%20Free-059669?style=flat-square)
![Dependencies](https://img.shields.io/badge/Dependencies-Zero%20(Offline%20Ready)-0f172a?style=flat-square)

> **Created by IM Creative**

## What's New in v1.4.0

- **Portable Floating Mini Calculator:** Draggable on-screen calculator popup accessible from both **Desktop Web View** (`Mini Calc`) and **Mobile APK View** (`Calc`). Includes top-right **Minimize (`−`)** (hides while preserving your calculation) and **Close (`×`)** (closes and clears calculation), plus 1-click **Copy**.

- **Auto Sale Price Engine:** Automatically calculates Sale Price as soon as you enter Lending Price or change Department/Company percentages (`Sale = Lending ÷ ((100 − Dept% − Company%) ÷ 100)`).
- **0% to 100% Share Dropdowns:** Both Department % (default `35%`) and Company % (default `15%`) now support `0%` through `100%`.
- **Manual Override + Safety Guard:** Type a custom Sale Price anytime to test MRP caps, snap back with **Auto Sale**, and stay protected if `Department % + Company % >= 100%`.

## Exact Formula

1. **Remaining %** = `100 − (Department % + Company %)`
2. **Factor** = `Remaining % ÷ 100`
3. **Auto Sale Price** = `Lending Price ÷ Factor`
4. **Lending Basic** = `Lending Price ÷ 1.18`
5. **Sale Basic** = `Sale Price ÷ 1.18`
6. **Total Margin** = `Sale Basic − Lending Basic`
7. **Department Share** = `Sale Basic × (Department % ÷ 100)`
8. **Company Share** = `Sale Basic × (Company % ÷ 100)`
9. **FINALLY** = `Total Margin − Department Share − Company Share`

## GitHub Pages Upload (Root Ready)

All files in this package sit directly in the repository root so **Settings → Pages → Deploy from a branch (`main` / `root`)** works immediately and auto-updates on every commit.

---

**MarginPro v1.4.0** — Created by **IM Creative**
&copy; 2026 IM Creative. All rights reserved.
