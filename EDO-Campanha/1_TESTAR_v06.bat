@echo off
cd /d "%~dp0Campanha"
dotnet build Campanha.csproj -c Release
if errorlevel 1 goto fail
if exist resultado-teste-v06.txt del resultado-teste-v06.txt
dotnet run --no-build --project Campanha.csproj -c Release -- --self-test
if errorlevel 1 goto fail
if not exist resultado-teste-v06.txt goto fail
type resultado-teste-v06.txt
pause
exit /b 0
:fail
if exist resultado-teste-v06.txt type resultado-teste-v06.txt
echo FALHA. Nenhum teste modifica seu save real.
pause
exit /b 1
