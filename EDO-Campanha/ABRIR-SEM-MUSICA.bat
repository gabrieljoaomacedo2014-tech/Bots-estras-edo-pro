@echo off
setlocal
cd /d "%~dp0Campanha"
start "" /wait "%~dp0app-v0153\Campanha.exe"
if errorlevel 1 pause
