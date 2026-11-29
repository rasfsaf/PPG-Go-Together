@echo off
title Go Together - Start Server
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Server\start-local-server.ps1" %*
echo.
pause
