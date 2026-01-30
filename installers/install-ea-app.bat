@echo off
setlocal EnableExtensions

set "URL=https://origin-a.akamaihd.net/EA-Desktop-Client-Download/installer-releases/EAappInstaller.exe"
set "EXE=%TEMP%\EAappInstaller.exe"
set "LOG=%TEMP%\EAapp_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%'"

if not exist "%EXE%" exit /b 1

:: Silent install (no UI, no auto launch)
start /wait "" "%EXE%" /silent /launch=false

set "EC=%ERRORLEVEL%"

:: Safety kill in case it tries to open
taskkill /F /IM EADesktop.exe >nul 2>&1
taskkill /F /IM EALauncher.exe >nul 2>&1

exit /b %EC%
