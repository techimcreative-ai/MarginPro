@echo off
title MarginPro - 1-Click Auto Push & Live Deploy
color 0B
echo ==================================================================
echo   MARGINPRO - 1-CLICK AUTO PUSH TO GITHUB (AUTO LIVE DEPLOY)
echo ==================================================================
echo.

where git >nul 2>&1
if errorlevel 1 (
    color 0C
    echo [ERROR] Git is not installed on this PC.
    echo Download Git from https://git-scm.com/download/win or edit files directly on GitHub.com.
    pause
    exit /b 1
)

if not exist ".git" (
    color 0E
    echo [INFO] This folder is not linked to a GitHub repository yet.
    echo Run: git init ^&^& git remote add origin https://github.com/YOUR-USERNAME/marginpro.git
    pause
    exit /b 1
)

set /p "MSG=Enter update note (or press Enter for auto message): "
if "%MSG%"=="" set "MSG=Auto update MarginPro website"

echo.
echo [1/3] Staging all changes...
git add -A

echo [2/3] Committing changes...
git commit -m "%MSG%"

echo [3/3] Pushing to GitHub (GitHub Actions will auto-deploy online in ~30s)...
git push origin main

if errorlevel 1 (
    color 0C
    echo.
    echo [ERROR] Push failed. Please check your internet or GitHub login.
    pause
    exit /b 1
)

color 0A
echo.
echo ==================================================================
echo   [SUCCESS] PUSHED TO GITHUB! YOUR LIVE WEBSITE IS AUTO-UPDATING!
echo ==================================================================
pause
