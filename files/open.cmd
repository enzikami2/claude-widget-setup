@echo off
rem The "Claude" icon on the desktop: starts the widget if it is missing, then continues the last conversation.
title Claude
cd /d "%~dp0.."
tasklist /fi "imagename eq ClaudeWidget.exe" | "%SystemRoot%\System32\find.exe" /i "ClaudeWidget.exe" >nul || call "%~dp0start.cmd"
set PID=0
if exist "%~dp0claude.txt" set /p PID=<"%~dp0claude.txt"
tasklist /fi "pid eq %PID%" /fi "imagename eq claude.exe" | "%SystemRoot%\System32\find.exe" /i "claude.exe" >nul && goto already
if "%1"=="check" (echo would continue the conversation in %CD% & exit /b)
if not exist "%~dp0claude.txt" ("%USERPROFILE%\.local\bin\claude.exe" "Hi! This is our first conversation here." & exit /b)
"%USERPROFILE%\.local\bin\claude.exe" --continue "Hi, I'm back."
exit /b
:already
echo.
echo   Claude is already open. Look for the other terminal window, or just say "Hey, Claude".
if "%1"=="check" exit /b
timeout /t 8 >nul
exit
