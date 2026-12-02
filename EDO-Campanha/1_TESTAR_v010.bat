@echo off
cd /d "%~dp0Campanha"
tasklist /FI "IMAGENAME eq Campanha.exe" | find /I "Campanha.exe" >nul
if not errorlevel 1 (
 echo Feche e salve todas as janelas da campanha antes de testar.
 pause
 exit /b 1
)
echo Verificando a compilacao da interface v0.1.0...
dotnet build Campanha.csproj -c Release
if errorlevel 1 goto fail
if exist resultado-teste-v09.txt del resultado-teste-v09.txt
dotnet run --no-build --project Campanha.csproj -c Release -- --self-test-v09
if errorlevel 1 goto fail
if not exist resultado-teste-v09.txt goto fail
type resultado-teste-v09.txt
echo Interface compilada. Abra 2_ABRIR_CAMPANHA.bat para verificar o visual.
pause
exit /b 0
:fail
if exist resultado-teste-v09.txt type resultado-teste-v09.txt
echo FALHA. Os testes nao usam o save real.
pause
exit /b 1
