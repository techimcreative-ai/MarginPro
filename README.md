# MarginPro — Invoice GST & Net Profit Calculator

![Version](https://img.shields.io/badge/Version-v1.2.0-2563eb?style=flat-square)
![Hosting](https://img.shields.io/badge/Auto--Deploy-GitHub%20Pages%20%7C%20Firebase-059669?style=flat-square)
![Dependencies](https://img.shields.io/badge/Dependencies-Zero%20(Offline%20Ready)-0f172a?style=flat-square)

> **Created by IM Creative**

## Overview

**MarginPro** is a complete, free, offline-ready web application and website for fast invoice margin calculation. Anyone can open it online via your live web link—no login or installation required.

### Live Website Links (After Enabling GitHub Pages)
- **Official Website:** `https://<your-username>.github.io/<repo-name>/`
- **Direct Web App Link:** `https://<your-username>.github.io/<repo-name>/app.html`
- **Direct Mobile APK View:** `https://<your-username>.github.io/<repo-name>/app.html?view=mobile`
- **Online User Guide:** `https://<your-username>.github.io/<repo-name>/guide.html`

---

## Automatic Deployment (Zero Manual Steps After Setup)

This repository includes **`.github/workflows/deploy-pages.yml`**.
Whenever you edit any file inside `public/` (either directly on GitHub.com or by running `Auto_Push_To_GitHub.bat` from your PC), **GitHub Actions automatically deploys the updated website to GitHub Pages within 30–60 seconds**—100% free, with zero API keys or secrets required.

---

## Folder Structure

```text
├── .github/
│   └── workflows/
│       └── deploy-pages.yml    # Automatic GitHub Pages deployment on every commit
├── public/
│   ├── index.html              # Official MarginPro Website (Landing Page + Shareable Link)
│   ├── app.html                # Full MarginPro Calculator Web App (Desktop + Mobile APK View)
│   ├── guide.html              # Online User Guide Webpage
│   ├── manifest.json           # Web App / Mobile APK Manifest
│   └── .nojekyll               # Fast static hosting flag
├── firebase.json               # Optional Firebase Hosting config (points to public/)
├── Auto_Push_To_GitHub.bat     # Optional 1-click Windows script to push local edits to GitHub
├── README.md                   # Project documentation
└── USER_GUIDE.md               # End-user manual
```

---

## One-Time Setup on GitHub Pages (2 Minutes)

1. Create a new **Public** repository on GitHub (e.g., `marginpro`).
2. Upload all files and folders from this package (`public/`, `.github/`, `firebase.json`, `README.md`, `USER_GUIDE.md`, `Auto_Push_To_GitHub.bat`) to the `main` branch.
3. Open **Settings → Pages**.
4. Under **Build and deployment → Source**, select **GitHub Actions**.
5. Done! Your website goes live automatically, and every future change auto-deploys.

---

**MarginPro v1.2.0** — Created by **IM Creative**
&copy; 2026 IM Creative. All rights reserved.
