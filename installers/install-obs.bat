@echo off
setlocal EnableExtensions

:: OBS Studio - 64-bit installer (update version in URL when new releases come out)
set "URL=https://cdn-fastly.obsproject.com/downloads/OBS-Studio-32.0.4-Windows-x64-Installer.exe"
set "EXE=%TEMP%\OBS-Studio-Full-Installer-x64.exe"
set "LOG=%TEMP%\OBS_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Silent install
start /wait "" "%EXE%" /S

set "EC=%ERRORLEVEL%"

exit /b %EC%
