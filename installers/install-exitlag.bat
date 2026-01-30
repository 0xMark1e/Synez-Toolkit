@echo off
setlocal EnableExtensions

:: ExitLag - no direct silent installer; open official download page in default browser
:: Replace with a direct .exe URL if ExitLag provides one later
set "URL=https://www.exitlag.com/download"
start "" "%URL%"
exit /b 0
