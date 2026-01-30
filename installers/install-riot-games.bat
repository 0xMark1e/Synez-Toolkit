@echo off
setlocal

set "URL=https://valorant.secure.dyn.riotcdn.net/channels/public/x/installer/current/live.live.na.exe"
set "EXE=%TEMP%\Riot_VALORANT_Installer.exe"

:: Download
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%'"

if not exist "%EXE%" exit /b 1

:: Just open installer UI, DO NOT wait
start "" "%EXE%"

exit /b 0
