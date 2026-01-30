@echo off
setlocal EnableExtensions

:: NVIDIA App (replaces GeForce Experience) - update version in URL when needed
set "URL=https://us.download.nvidia.com/nvapp/client/11.0.6.379/NVIDIA_app_v11.0.6.379.exe"
set "EXE=%TEMP%\NVIDIA_App.exe"
set "LOG=%TEMP%\NVIDIA_install.log"

:: Download installer
powershell -NoP -ExecutionPolicy Bypass -Command ^
 "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -Uri '%URL%' -OutFile '%EXE%' -UseBasicParsing"

if not exist "%EXE%" exit /b 1

:: Run installer (NVIDIA App may show UI)
start /wait "" "%EXE%"

:: Installer returns non-standard exit codes even on success; treat run as success
exit /b 0
