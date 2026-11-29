@echo off
title Go Together - Build
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -SkipDistUpload %*
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Build failed with code %ERRORLEVEL%.
    pause
    exit /b %ERRORLEVEL%
)
echo.
echo [OK] Build finished successfully.
if not "%PPGT_NO_PAUSE%"=="1" pause
