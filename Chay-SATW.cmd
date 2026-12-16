@echo off
if not exist "%~dp0bin\Desktop2\Automation.exe" (
  echo Chua co ban Desktop 2.1. Hay chay build.ps1 -OutputDir bin/Desktop2
  pause
  exit /b 1
)
start "" "%~dp0bin\Desktop2\Automation.exe"
