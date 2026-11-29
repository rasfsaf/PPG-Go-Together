@echo off
title Go Together - Install Mod
set "PAYLOAD=%~dp0dist\PPGT-Friend-Installer\Payload"
if not exist "%PAYLOAD%" (
    echo [!] Built mod payload not found: "%PAYLOAD%"
    echo.
    echo Run build.bat first to compile the mod,
    echo or extract PPGT-Friend-Installer.zip and run install.bat from there.
    echo.
    pause
    exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Installer\install.ps1" -PayloadDir "%PAYLOAD%"
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Installation failed. See message above.
    pause
    exit /b %ERRORLEVEL%
)
echo.
pause
