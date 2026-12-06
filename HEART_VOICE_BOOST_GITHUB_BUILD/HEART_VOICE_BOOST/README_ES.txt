HEART VOICE BOOST — paquete de compilación para Windows

ESTADO REAL
Este paquete contiene el código fuente corregido para no leer controles de Windows Forms desde el hilo de audio y un flujo de GitHub Actions que compila el programa en Windows y publica el ejecutable como artefacto. El ejecutable todavía debe generarse en tu cuenta de GitHub y probarse en tu PC. No voy a presentarlo como probado cuando no lo está.

QUÉ HACE ESTA VERSIÓN
- Captura el audio de un dispositivo de reproducción de Windows (WASAPI loopback).
- Ajusta ganancia, graves y presencia/claridad.
- Aplica un techo suave para reducir picos.
- Envía el audio procesado a otro dispositivo, normalmente VB-CABLE: CABLE Input.
- No cambia automáticamente tus dispositivos predeterminados ni la configuración de Virtual Droid.

CÓMO GENERAR EL EXE (una sola vez)
1. Crea un repositorio nuevo en GitHub.
2. Sube TODO el contenido de esta carpeta al repositorio, manteniendo la carpeta .github.
3. Abre la pestaña Actions del repositorio.
4. Selecciona “Build HEART VOICE BOOST (Windows)” y pulsa “Run workflow”.
5. Cuando termine en verde, abre esa ejecución, baja a Artifacts y descarga “HEART-VOICE-BOOST-Windows-x64”.
6. Extrae el ZIP descargado y ejecuta HeartVoiceBoost.exe.

PRUEBA SEGURA CON VIRTUAL DROID
1. No cambies todavía tus dispositivos actuales de Windows ni de Virtual Droid.
2. En la app, elige como ORIGEN el dispositivo por donde realmente sale la música y como SALIDA “CABLE Input”.
3. Inicia la transmisión y comprueba primero que no haya repetición ni eco.
4. Solo si la prueba está limpia, selecciona “CABLE Output” como micrófono en Virtual Droid.
5. Para detenerlo, pulsa “Detener”.

LIMITACIÓN IMPORTANTE DE CAPTURA
Esta versión captura TODO el sonido del dispositivo elegido como origen, no solo YouTube Music. Si el juego/Virtual Droid también suena por ese mismo dispositivo, puede volver a capturarse y producir eco o duplicación. Para transmitir únicamente Chrome, Chrome debe salir por un dispositivo de reproducción separado del audio del juego. No selecciones Mezcla estéreo como origen sin una prueba controlada: puede incluir más sonidos del sistema.

CALIDAD
Los controles modifican el audio que se transmite. No pueden recuperar detalles que la fuente ya haya perdido ni garantizar que Virtual Droid no comprima el micrófono. Comienza con ganancia 100%, graves 0 dB y claridad +2 dB; sube poco a poco. Si aparece distorsión, baja la ganancia.

REQUISITOS
Windows 10/11 x64 y VB-Audio Cable instalado. La compilación en GitHub instala .NET 8 automáticamente; el PC donde se ejecuta el EXE no necesita instalar .NET porque se publica autocontenido.
