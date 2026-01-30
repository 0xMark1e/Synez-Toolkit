@echo off
setlocal EnableExtensions

:: DuckDuckGo Desktop Browser - installer (static CDN)
set "URL=https://staticcdn.duckduckgo.com/windows-desktop-browser/installer/funnel_browser_website/DuckDuckGo.Installer.exe"
set "EXE=%TEMP%\DuckDuckGo_install.exe"
set "LOG=%TEMP%\DuckDuckGo_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

start /wait "" "%EXE%" /S

set "EC=%ERRORLEVEL%"

exit /b %EC%
