@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo.
echo   SalesApp - uchet prodazh i ostakov
echo   Adres: http://localhost:5228
echo.
dotnet run --project src\SalesApp.Api\SalesApp.Api.csproj
pause
