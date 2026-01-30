@echo off
setlocal EnableExtensions

:: Google Chrome - enterprise stable (silent-friendly)
set "URL=https://dl.google.com/chrome/install/latest/chrome_installer.exe"
set "EXE=%TEMP%\chrome_installer.exe"
set "LOG=%TEMP%\Chrome_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Silent install
start /wait "" "%EXE%" /silent /install

set "EC=%ERRORLEVEL%"

exit /b %EC%
