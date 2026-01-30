@echo off
setlocal EnableExtensions

set "URL=https://launcher-public-service-prod06.ol.epicgames.com/launcher/api/installer/download/EpicGamesLauncherInstaller.msi"
set "EXE=%TEMP%\EpicGamesLauncherInstaller.msi"
set "LOG=%TEMP%\Epic_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%'"

if not exist "%EXE%" exit /b 1

:: Silent install (MSI; exit 1603 can mean already installed or reboot needed)
msiexec /i "%EXE%" /qn /norestart

set "EC=%ERRORLEVEL%"

exit /b %EC%
