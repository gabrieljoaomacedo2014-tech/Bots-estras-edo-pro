@echo off
cd /d "%~dp0Campanha"
dotnet build Campanha.csproj -c Release
if errorlevel 1 goto fail
if exist resultado-teste-v07.txt del resultado-teste-v07.txt
dotnet run --no-build --project Campanha.csproj -c Release -- --self-test-v07
if errorlevel 1 goto fail
if not exist resultado-teste-v07.txt goto fail
type resultado-teste-v07.txt
pause
exit /b 0
:fail
if exist resultado-teste-v07.txt type resultado-teste-v07.txt
echo FALHA. Nenhum teste modifica seu save real.
pause
exit /b 1
