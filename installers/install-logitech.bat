@echo off
setlocal EnableExtensions

:: Logitech G HUB - direct download (URL may change; check logitech.com/support)
set "URL=https://download01.logitech.com/web/ftp/pub/techsupport/gaming/lghub_installer.exe"
set "EXE=%TEMP%\lghub_installer.exe"
set "LOG=%TEMP%\Logitech_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

start /wait "" "%EXE%" /S

set "EC=%ERRORLEVEL%"

exit /b %EC%
