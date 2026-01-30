@echo off
setlocal EnableExtensions

:: Firefox - latest 64-bit en-US (Mozilla direct)
set "URL=https://download.mozilla.org/?product=firefox-latest-ssl&os=win64&lang=en-US"
set "EXE=%TEMP%\Firefox_Setup.exe"
set "LOG=%TEMP%\Firefox_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Silent install
start /wait "" "%EXE%" -ms

set "EC=%ERRORLEVEL%"

exit /b %EC%
