@echo off
setlocal EnableExtensions

:: Opera GX - gaming browser (get.opera.com CDN; update version if needed)
set "URL=https://get.opera.com/pub/opera_gx/118.0.5461.76/win/Opera_GX_118.0.5461.76_Setup_x64.exe"
set "EXE=%TEMP%\Opera_GX_Setup.exe"
set "LOG=%TEMP%\OperaGX_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Silent if supported
start /wait "" "%EXE%" /silent

set "EC=%ERRORLEVEL%"

exit /b %EC%
