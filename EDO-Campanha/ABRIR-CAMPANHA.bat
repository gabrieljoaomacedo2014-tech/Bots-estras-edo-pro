@echo off
setlocal
cd /d "%~dp0Campanha"
if not exist "%~dp0app-v0153-audio\Campanha.exe" (
 echo Extraia o ZIP inteiro e preserve a pasta app-v0153-audio.
 pause
 exit /b 1
)
start "" /wait "%~dp0app-v0153-audio\Campanha.exe"
if errorlevel 1 pause
