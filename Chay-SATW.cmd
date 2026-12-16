@echo off
if not exist "%~dp0bin\Desktop223\Automation.exe" (
  echo Chua co ban Desktop 2.2.3. Hay chay build.ps1 -OutputDir bin/Desktop223
  pause
  exit /b 1
)
start "" "%~dp0bin\Desktop223\Automation.exe"
