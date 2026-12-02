@echo off
cd /d "%~dp0Campanha"
tasklist /FI "IMAGENAME eq Campanha.exe" | find /I "Campanha.exe" >nul
if not errorlevel 1 (
 echo Feche e salve todas as janelas da campanha antes de testar.
 pause
 exit /b 1
)
echo Verificando a compilacao da campanha v0.1.3...
dotnet build Campanha.csproj -c Release
if errorlevel 1 goto fail
if exist resultado-teste-v013.txt del resultado-teste-v013.txt
dotnet run --no-build --project Campanha.csproj -c Release -- --self-test-v013
if errorlevel 1 goto fail
if not exist resultado-teste-v013.txt goto fail
type resultado-teste-v013.txt
echo Testes concluidos. Abra 2_ABRIR_CAMPANHA.bat e carregue o catalogo.
pause
exit /b 0
:fail
if exist resultado-teste-v013.txt type resultado-teste-v013.txt
echo FALHA. Os testes nao usam o save real.
pause
exit /b 1
