@echo off
cd /d "%~dp0Campanha"
dotnet run --project Campanha.csproj -c Release
if errorlevel 1 pause
