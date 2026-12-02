@echo off
cd /d "%~dp0Campanha"
dotnet build Campanha.csproj -c Release
if errorlevel 1 goto fail
if exist resultado-teste-v08.txt del resultado-teste-v08.txt
dotnet run --no-build --project Campanha.csproj -c Release -- --self-test-v08
if errorlevel 1 goto fail
if not exist resultado-teste-v08.txt goto fail
type resultado-teste-v08.txt
pause
exit /b 0
:fail
if exist resultado-teste-v08.txt type resultado-teste-v08.txt
echo FALHA. Nenhum teste modifica seu save real.
pause
exit /b 1
