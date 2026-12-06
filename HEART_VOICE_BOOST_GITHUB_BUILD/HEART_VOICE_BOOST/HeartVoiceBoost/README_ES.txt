# HEART VOICE BOOST (prototipo Windows)

Esta primera entrega es un **prototipo funcional de transmisión**, no el ejecutable final ya compilado.

## Qué hace
- Captura el audio reproducido por un dispositivo de Windows (WASAPI loopback).
- Aplica ganancia, ajuste sencillo de graves/presencia y un limitador suave.
- Envía esa copia a otro dispositivo, normalmente `CABLE Input`.
- Tu escucha personal puede permanecer directa por los auriculares; su volumen se controla desde Windows.

## Requisito
- Windows 10/11 x64
- .NET 8 SDK
- VB-Audio CABLE instalado

## Compilar
1. Extrae el ZIP.
2. Abre PowerShell dentro de la carpeta `HeartVoiceBoost`.
3. Ejecuta: `dotnet restore`
4. Ejecuta: `dotnet publish -c Release -r win-x64 --self-contained true`
5. El ejecutable quedará en `bin\Release\net8.0-windows\win-x64\publish\HeartVoiceBoost.exe`.

También puedes ejecutar `build.bat`.

## Configuración de prueba
1. En Windows, deja la música saliendo por el dispositivo que seleccionarás como **origen**.
2. En la app, selecciona ese origen (por ejemplo, Headphones) y como salida `CABLE Input`.
3. Inicia la transmisión.
4. Solo después de comprobar que no hay eco, selecciona `CABLE Output` como micrófono en Virtual Droid.

**MUY IMPORTANTE SOBRE EL ECO:** el loopback captura todo lo que suena por el dispositivo de origen. Si Virtual Droid también reproduce por ese mismo dispositivo, el sonido del juego puede volver al micrófono. Para evitarlo, la fuente capturada debe contener solo la música, o el audio del juego debe salir por otro dispositivo. No cambies tu configuración actual hasta hacer una prueba controlada.

## Límites de esta versión
- No puede recuperar detalle que YouTube Music ya haya eliminado antes de llegar a Windows.
- No garantiza calidad idéntica entre fuentes; solo evita parte de la degradación añadida y permite ajustes.
- La opción de claridad es un realce tonal simple, no restauración con IA.
- Esta entrega contiene código fuente; no se incluye un `.exe` compilado porque este entorno no dispone del compilador .NET para Windows.
