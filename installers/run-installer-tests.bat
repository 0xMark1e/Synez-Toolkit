@echo off
setlocal
cd /d "%~dp0"

echo Running all installer tests. Results will be saved to installer-test-results\<timestamp>\
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0test-all-installers.ps1" %*
set "EC=%ERRORLEVEL%"
if %EC% neq 0 exit /b %EC%

:: Open results folder (newest run)
set "RESULTS=%~dp0installer-test-results"
if exist "%RESULTS%" (
    for /f "delims=" %%d in ('dir /b /ad /o-d "%RESULTS%" 2^>nul') do (
        start "" "%RESULTS%\%%d"
        goto :done
    )
)
:done
exit /b 0
