# MarginPro — User Guide (v1.1.0)

Welcome to the official User Guide for **MarginPro — Invoice GST & Net Profit Calculator** by **IM Creative**. This guide walks you through every feature of the application in simple steps.

---

## 1. Switching Between Desktop Web View and Mobile APK View

At the top-right corner of the header bar, you will see two layout buttons:

- **Desktop Web View:** Displays a wide two-column layout with the Item Margin Calculator on the left and the Invoice Items Ledger on the right. Best for laptops and desktop monitors.
- **Mobile APK View:** Switches the workspace into a centered `412px` Android phone frame with an APK header and stacked single-column cards. Best for previewing or using inside a mobile app / WebView.

> **Note:** Your entered numbers and invoice items stay 100% synchronized when switching views, and your preferred view mode is remembered automatically.

---

## 2. Calculating Margin for a Single Item

1. **Item Name / Description (Optional):** Type a product name (e.g., *Network Switch* or *Printer Cartridge*). If left blank, the app automatically assigns a label like `Item #1`.
2. **Lending Price (Incl. 18%):** Enter your purchase / landing price including 18% GST.
3. **Sale Price (Incl. 18%):** Enter your invoice / negotiated sale price including 18% GST.
   - *Tip:* Click the **2× Sale** button to instantly set the Sale Price to double the Lending Price.
4. **Department % Dropdown (`1%` to `100%`):** Default is **`35%`**. Click the dropdown to pick any percentage between `1%` and `100%`.
5. **Company % Dropdown (`1%` to `100%`):** Default is **`15%`**. Click the dropdown to pick any percentage between `1%` and `100%`.

As soon as you type or change a dropdown, the live breakdown table updates automatically:

- **Lending Basic** (`Lending ÷ 1.18`)
- **Sale Basic** (`Sale ÷ 1.18`)
- **Total Margin** (`Sale Basic − Lending Basic`)
- **Department Share** (`Sale Basic × Selected Dept %`)
- **Company Share** (`Sale Basic × Selected Company %`)
- **FINALLY (Net Profit / Loss)** — Highlighted in **Green** for Profit, **Amber** for Break-Even (`0.00`), and **Red** for Loss.

### Quick Test Presets
Use the **Quick Test** buttons at the top of the calculator card to verify the formulas anytime:
- `200 / 400 (0.00)` → Break-even test
- `500 / 1500 (+211.86)` → Net profit test

---

## 3. Adding Multiple Items & Checking Grand Total

1. After reviewing an item's live calculation, click **+ Add Item to Invoice**.
2. The item is added to the **Invoice Items & Grand Total** table, and the item counter updates.
3. Repeat for as many invoice items as needed.
4. Check the dark **TOTAL** footer row for column-wise sums across all items.
5. Check the prominent bottom **GRAND TOTAL (FINALLY)** banner for your overall invoice **Net Profit**, **Break-Even**, or **Net Loss**.

### Managing Items
- **Remove a single item:** Click the red **`×`** button in that item's **Action** column.
- **Clear all items:** Click **Clear All** in the top-right corner of the Invoice Items card.
- **Reset inputs:** Click **Reset** in the Item Margin Calculator header to clear prices and restore defaults (`35%` Department, `15%` Company).

---

## 4. Exporting Reports & Printing

- **Export CSV:** Click **Export CSV** to download `MarginPro-invoice-report.csv`. You can open this file directly in Microsoft Excel or Google Sheets—it includes every item, percentage, and the final `GRAND TOTAL` row.
- **Print / Save as PDF:** Click **Print** to open your browser's print dialog. Toolbars and buttons are hidden automatically for a clean printable summary.

---

## 5. Offline Usage & Data Privacy

- **Auto-Save:** Your invoice list is saved locally in your browser (`localStorage`), so refreshing the page will not erase your work.
- **100% Private:** All calculations happen locally on your device. No invoice numbers or business data are ever sent to any external server.

---

**MarginPro v1.1.0** — Created by **IM Creative**
&copy; 2026 IM Creative. All rights reserved.
