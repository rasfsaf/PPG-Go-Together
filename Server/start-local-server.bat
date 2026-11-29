@echo off
title Go Together - Local Server
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-local-server.ps1" %*
echo.
pause
