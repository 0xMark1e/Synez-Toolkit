@echo off
setlocal EnableExtensions

:: Steam - official installer (URL may redirect to latest)
set "URL=https://cdn.cloudflare.steamstatic.com/client/installer/SteamSetup.exe"
set "EXE=%TEMP%\SteamSetup.exe"
set "LOG=%TEMP%\Steam_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Steam setup may show UI; /S if supported
start /wait "" "%EXE%" /S

set "EC=%ERRORLEVEL%"

exit /b %EC%
