@echo off
setlocal
cd /d "%~dp0WindBot-v04"
dotnet build WindBot.csproj -c Release -p:TargetFrameworkVersion=v4.8
if errorlevel 1 (
 echo FALHA. Nenhum arquivo do EDOPro foi modificado.
 pause
 exit /b 1
)
if not exist "bin\Release\WindBot.exe" exit /b 1
if not exist "bin\Release\ExecutorBase.dll" exit /b 1
echo Compilado. Feche EDOPro e execute 2_INSTALAR_BOTS.bat.
pause
