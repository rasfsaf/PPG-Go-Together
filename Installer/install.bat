@echo off
title PPG Go Together v2.0.0 - Mod Installer
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Installation failed. See message above.
    pause
    exit /b %ERRORLEVEL%
)
echo.
pause
