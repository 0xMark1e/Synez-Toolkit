@echo off
setlocal EnableExtensions

:: Ubisoft Connect - official short link (redirects to current installer)
set "URL=https://ubi.li/4vxt9"
set "EXE=%TEMP%\UbisoftConnectInstaller.exe"
set "LOG=%TEMP%\Ubisoft_install.log"

:: Download installer (short URL redirects; follow redirects)
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing -MaximumRedirection 5"

if not exist "%EXE%" exit /b 1

:: Silent install if supported; otherwise run and wait
start /wait "" "%EXE%" /S

set "EC=%ERRORLEVEL%"

exit /b %EC%
