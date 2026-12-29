@echo off
setlocal
title Spacedesk Viewer Fix (Windows 7)
if not exist "%~dp0desinstalar.ps1" (
  echo Primero extrae el ZIP completo en una carpeta y vuelve a ejecutar este archivo.
  pause
  exit /b 1
)
fltmc >nul 2>&1
if errorlevel 1 (
  echo Pidiendo permiso de administrador...
  set "OCX_BAT=%~f0"
  powershell -NoProfile -Command "Start-Process -FilePath $env:OCX_BAT -Verb RunAs"
  exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0desinstalar.ps1"
echo.
pause
