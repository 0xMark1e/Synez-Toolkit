@echo off
setlocal EnableExtensions

:: Direct download (redirects to installer exe)
set "URL=https://discord.com/api/download?platform=win"
set "EXE=%TEMP%\DiscordSetup.exe"
set "LOG=%TEMP%\Discord_install.log"

:: Download installer (follow redirects)
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing -MaximumRedirection 5"

if not exist "%EXE%" exit /b 1

:: Silent install (-s is Discord's silent flag)
start /wait "" "%EXE%" -s

set "EC=%ERRORLEVEL%"

exit /b %EC%
