@echo off
setlocal EnableExtensions

:: SteelSeries GG - download from official URL, silent install (MSI /qn)
powershell -NoP -ExecutionPolicy Bypass -Command "$u='https://steelseries.com/gg/downloads/gg/latest/windows';$p=$env:TEMP+'\SteelSeriesGGSetup.exe';$ProgressPreference='SilentlyContinue';Invoke-WebRequest -Uri $u -OutFile $p -UseBasicParsing;Start-Process -FilePath $p -ArgumentList '/s','/v\"/qn /norestart\"' -Wait"

exit /b %ERRORLEVEL%
