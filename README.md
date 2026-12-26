# MarginPro — Invoice Margin & Auto Sale Price Calculator

![Version](https://img.shields.io/badge/Version-v2.2.0-2563eb?style=flat-square)
![Hosting](https://img.shields.io/badge/Hosting-GitHub%20Pages%20Free-059669?style=flat-square)
![Dependencies](https://img.shields.io/badge/Dependencies-Zero%20(Offline%20Ready)-0f172a?style=flat-square)

> **Created by IM Creative**

## What's New in v2.2.0

- **Bug Fix — Mobile Keypad Persistence in Mini Calc:** Tapping `+`, `−`, `×`, `÷`, `=`, `%`, `C`, or digits inside the Mini Calculator no longer dismisses the mobile virtual keypad once opened.
- **Bug Fix — Clean Mini Calc Placement:** Moved the **Mini Calc** button directly to the left of the **Reset** button inside the calculator card so it never triggers or collides with the auto-hide top header.

- **Optional Item Qty Beside Item Name (Default `1`):** Increase or decrease quantity with `−` / `+` buttons or manual typing; **Lending Price** and **Auto Sale Price** automatically scale with quantity (`Unit Lending × Qty`).
- **Tactile `−` / `+` Stepper Buttons on Qty, Lending Price & Sale Price:** Quickly adjust numbers up or down by `1` on desktop or mobile without re-typing.
- **Qty Support in Invoice Table & Live Excel CSV:** Includes `Qty`, `Unit Lending`, and auto-calculated `Total Lending` formulas in exported CSV reports.

- **Live Real Device Status Bar:** Shows actual device clock, real network status (`Wi-Fi` / `4G` / `Online` / `Offline`), and real battery percentage at the top of the app.
- **Full Keyboard, Numpad & Mobile Keypad Mini Calculator:** Use the Mini Calculator directly from your PC/laptop keyboard or Numpad (`0–9`, `+`, `-`, `*`, `/`, `%`, `Enter`, `Backspace`, `Esc`), or tap the calculator display on mobile to open your phone's numeric keypad.

- **Unified Single Responsive View:** Removed the separate Mobile APK mode and standardized on the clean responsive Web View that works smoothly across both PC and mobile browsers.
- **Smooth Full-Page Scrolling Restored:** Fixed the mobile vertical scroll lock while keeping internal table scrolling after 2 invoice items.
- **Top-Center Mini Calc Button:** Repositioned the floating **Mini Calc** button to the top center so it never overlaps the **Reset** button.

- **Auto-Responsive Mobile & PC Layout Fix:** Fixed horizontal overflow and left-aligned narrow cards in Mobile View across PC browsers, Android phones, and iPhones (portrait & landscape) using `minmax(0, 1fr)` CSS Grid and `100dvh` safe-area sizing.
- **No Scroll Past Footer:** Eliminated blank bottom overscroll on mobile browsers and added iPhone/Android gesture-bar safe-area padding.
- **Internal Card Scroll After 2 Items:** Invoice Items table keeps a compact height for 0–2 items and scrolls smoothly inside its own card (with sticky column headers and sticky TOTAL row) when 3 or more items are added.

- **Live Excel Formula CSV Export:** Exported `.csv` files now include working Excel formulas for `Lending Basic`, `Sale Price (Auto)`, `Sale Basic`, `Total Margin`, `Department Amt`, `Company Amt`, `Finally`, and `GRAND TOTAL`. Change `Lending`, `Department %`, or `Company %` offline in Excel/Sheets on PC or mobile and every column recalculates automatically.
- **Cleaner Item Name Input:** Removed sample placeholder text for a clean entry box.

- **Modern Animated UI Design:** Frosted white-glass cards, smooth entrance animations, soft floating hero glow, and refined spacing across `index.html`, `app.html`, and `guide.html`.
- **Glossy 3D Button Hover Effects:** Interactive light-sweep shine, tactile lift, and press feedback on all primary, preset, navigation, and Mini Calculator buttons.

- **Full-Screen Mobile App View:** Edge-to-edge mobile layout with no wasted side margins, hidden desktop header, and a clickable **PC Mode** button to return to Desktop Web View.
- **Real Device Status Bar:** Displays actual live clock, real network status (`Wi-Fi` / `4G` / `Online` / `Offline`), and real battery percentage where supported by the browser (no fake static values).
- **Auto-Hide Desktop Header:** Opens clean with only **Mini Calc** and **Mobile View** pinned at top-right; hover the top edge or empty area beside them to reveal the full navigation header.
- **Updated Footer:** Clean single-brand credit (`Created by IM Creative | © 2026 Akshar Enterprises. All rights reserved.`).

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

**MarginPro v2.2.0** — Created by **IM Creative**
&copy; 2026 Akshar Enterprises. All rights reserved.
