@echo off
setlocal EnableExtensions

:: Blizzard Battle.net - official download redirects to latest setup
set "URL=https://eu.battle.net/download/getInstaller?os=win&installer=Battle.net-Setup.exe"
set "EXE=%TEMP%\Battle.net-Setup.exe"
set "LOG=%TEMP%\BattleNet_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Install (Battle.net has limited silent support; --lang and --installpath optional)
start /wait "" "%EXE%" --lang=enUS

set "EC=%ERRORLEVEL%"

exit /b %EC%
