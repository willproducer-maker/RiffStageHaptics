[English guide](README.en.md)

# Riff Stage Haptics

Aplicación local para Windows. DualSense Edge por USB y Stage Tour en primer plano.

## Uso

1. Detén los puentes anteriores para evitar que dos programas escriban al mismo mando.
2. Abre RiffStageHaptics.exe. Para iniciar automáticamente, ejecútalo con el argumento --auto. Ajusta la intensidad o usa Probar pulso USB en el panel.
3. Elige el modo y pulsa Iniciar. Vuelve al juego.
4. Ctrl+Shift+F10 detiene la sesión y abre el panel. Detener también apaga la salida.

Esta versión inicia al 100 % y selecciona Rasgueo inmediato de forma predeterminada. Al rasguear con uno o varios trastes presionados, vibra hasta que cambie esa combinación. Un rasgueo sin trastes dura 110 ms. Los pulsos de prueba usan la intensidad seleccionada.

La duración sigue los trastes físicos. El programa no conoce la duración de la nota en el juego. Si mantienes el mismo traste entre notas, la vibración también continúa. La lectura de los trastes usa los bytes 46 y 47 del informe HID de 64 bytes descritos en [dipper](https://github.com/Najatski/dipper/blob/main/dipper.pyw). Si el dispositivo entrega un informe corto, se usa el pulso de 110 ms.

## Modos

- Aciertos estimados usa aumentos estables de la puntuación visible. Puede incluir puntos de notas sostenidas y omitir aumentos rápidos. La zona de lectura está ajustada al HUD observado en 16:9. Requiere que Windows pueda capturar la imagen del juego.
- Rasgueo inmediato usa el HID de RiffMaster PS4 USB y pulsa con cada rasgueo. Incluye los rasgueos fallidos. Selecciónalo para comprobar la vibración rápida.

El panel cuenta los pulsos enviados a Windows, los rasgueos detectados en el modo inmediato y los cambios de puntuación en el modo estimado. La aceptación de una escritura USB no garantiza una sensación física.

## Estado de verificación

El pulso USB y el puente de rasgueo anterior fueron confirmados físicamente por el usuario. El lector de puntuación previo llegó a leer 0 sin detectar incrementos en la última prueba. Esta versión integra ambos modos y conserva el diagnóstico. La vibración exclusiva por acierto real sigue pendiente de validación con aumentos visibles de puntuación. No hay acceso a eventos internos del juego.

No instala controladores, modifica el juego ni guarda capturas. Compilar.bat utiliza el compilador de .NET Framework incluido en Windows. Los archivos SelfTest.cs y ScoreReaderTest.cs contienen pruebas sin dispositivos.

