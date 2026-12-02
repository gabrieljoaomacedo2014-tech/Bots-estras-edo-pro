@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0instalar-correcao.ps1"
if errorlevel 1 echo FALHA. Confira a mensagem acima.
pause
