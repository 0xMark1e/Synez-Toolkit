@echo off
setlocal EnableExtensions

:: Brave Browser - standalone installer (S3 CDN)
set "URL=https://brave-browser-downloads.s3.brave.com/latest/brave_installer-x64.exe"
set "EXE=%TEMP%\BraveBrowserSetup.exe"
set "LOG=%TEMP%\Brave_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Silent install (official args)
start /wait "" "%EXE%" --install --silent --system-level

set "EC=%ERRORLEVEL%"

exit /b %EC%
