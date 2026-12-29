@echo off
title Claude widget setup
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0files\setup.ps1" %*
echo.
pause
