@echo off
setlocal EnableExtensions

:: Razer Synapse 4 (PC Beta) - download and launch installer
powershell -NoP -ExecutionPolicy Bypass -Command "$u='https://rzr.to/synapse-4-pc-beta-download';$p=$env:TEMP+'\RazerSynapse4Beta.exe';$ProgressPreference='SilentlyContinue';Invoke-WebRequest -Uri $u -OutFile $p -UseBasicParsing;Start-Process $p"

exit /b %ERRORLEVEL%
