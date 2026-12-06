@echo off
setlocal
cd /d "%~dp0HeartVoiceBoost"
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
if errorlevel 1 (
  echo.
  echo Error al compilar. Instala .NET 8 SDK o usa GitHub Actions como indica README_ES.txt.
  pause
  exit /b 1
)
echo.
echo EXE generado en: HeartVoiceBoost\bin\Release\net8.0-windows\win-x64\publish\
pause
