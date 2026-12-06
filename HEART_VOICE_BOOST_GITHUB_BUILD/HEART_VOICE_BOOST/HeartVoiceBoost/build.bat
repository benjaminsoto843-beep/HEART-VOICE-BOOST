@echo off
setlocal
dotnet publish HeartVoiceBoost\HeartVoiceBoost.csproj -c Release -r win-x64 --self-contained true
if errorlevel 1 (
  echo.
  echo No se pudo compilar. Instala .NET 8 SDK y vuelve a ejecutar.
  pause
  exit /b 1
)
echo.
echo Ejecutable creado en:
echo HeartVoiceBoost\bin\Release\net8.0-windows\win-x64\publish\HeartVoiceBoost.exe
pause
