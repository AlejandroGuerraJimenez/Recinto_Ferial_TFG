# Piloto V2 · Quest 3

> Histórico. Para las pruebas actuales usa la [V11](piloto-v11.md). Android puede rechazar la instalación de una versión anterior. Conserva los datos del visor.

Esta repetición conserva la ficha V1. La aplicación sigue apareciendo como **Feria TFG Piloto**. El paquete `com.ulpgc.feria_tfg.piloto` es el mismo que usa el piloto anterior. La actualización ocupa su lugar en el visor. No desinstales la aplicación para actualizarla, pues se podrían perder las partidas y las sesiones locales. Si necesitas preservar una sesión técnica, extráela antes de actualizar.

## Binario verificado

- `build/Feria_TFG_Piloto_V2.apk`, versión `1.1-v2`, código 2, ARM64, 71 866 499 bytes.
- SHA-256 `D7FF4254EECDF40424B9E3C4B91C4AD11A44B44CB6231C207A3D5AD6013421DB`.
- Firma v2 verificada con apksigner. Certificado Android Debug idéntico al de la APK anterior. Solo para pruebas internas. Usa el token compartido de Cesium porque no había un archivo específico de piloto. Antes de publicar hacen falta credenciales de entrega y revisar el alcance del token.
- Con aapt se ha comprobado que no se declaran seguimiento ocular, importación de mapas, visibilidad de límites ni descubrimiento de colocación. Se ha retirado el identificador de plano del mensaje de creación de parcelas.
- Proyecto base `9d2e0e9` con cambios locales. Unity 6000.6.2f1. Pasaron 159 pruebas EditMode, 50 PlayMode y 36 de Python. Informes locales en `Logs/pilot-v2-EditMode.xml`, `Logs/pilot-v2-PlayMode.xml` y `Logs/pilot-v2-Android.log`. Las pruebas de Canasta ejercitan el cruce físico, la suelta con muestras sintéticas y los casos límite del detector. No miden gestos reales. La sesión V1 no incluía la huella de su APK.

## Instalación

Con un único visor conectado y autorizado para ADB, ejecuta desde la raíz del proyecto en PowerShell

```powershell
.\docs\evaluacion\piloto.ps1 comprobar
.\docs\evaluacion\piloto.ps1 instalar -Version V2
```

El segundo comando muestra el SHA-256 e instala mediante `adb install -r`. Si Android rechaza la firma, conserva el mensaje y los datos del visor. La versión anterior tiene un código de versión inferior. Android puede impedir volver a ella mediante una actualización normal.

## Repetición de los siete fallos

Anota fecha, versión, mano del puntero, nivel, red, resultado y cualquier diferencia respecto a V1. Comprueba los pasos por separado para distinguir un fallo de lanzamiento de otro de puntuación.

Sesión del 28 de diciembre de 2026. APK `1.1-v2`, SHA-256 `D7FF4254EECDF40424B9E3C4B91C4AD11A44B44CB6231C207A3D5AD6013421DB`. Mano, nivel y red no quedaron anotados en esta pasada.

| Caso | Qué comprobar | Resultado en Quest |
|---|---|---|
| 0.7 · Mapa | Busca **Borrar progreso** en el borde del mapa. Pulsa y cancela. Repite con B o menú izquierdo. No confirmes el borrado. Los récords y el plano deben conservarse. | Aprobado. El tester indica que ya funciona. No detalla B frente a menú izquierdo, ni récords frente a plano. |
| 2.4 · Pesca | Con la ronda activa, apunta fuera de los aros y pulsa el gatillo. La punta baja unos 12 cm, regresa y no suma. Comprueba que puedes volver a intentar. | Aprobado. El fallo y el reintento funcionan. En Difícil los patos se agrupan; el tester pide patrones de movimiento más complejos. |
| 2.8 · Difícil | Pesca los seis patos en Fácil. Comprueba el desbloqueo en el panel derecho. Selecciona Difícil y pulsa INICIO. Verifica seis patos de nuevo, cero capturas, 30 s y movimiento 1,5 veces más rápido. | Aprobado. El agrupamiento de patos en Difícil queda fuera de este criterio. |
| 4.3 · Tiros | Con cada mano, gira la muñeca sin lanzar y después haz un tiro corto y otro largo. Anota si el balón sale en la dirección del movimiento final o en la del impulso hacia atrás. | Aprobado. El tester pide varias rondas; eso queda para una pasada posterior. |
| 4.4 · Rebotes | Haz rebotar el balón en el aro y en el tablero. Si no entra, el marcador debe permanecer igual. Comprueba por separado un rebote que sí entra. | Fallido. El marcador no suma aunque el balón pase por el medio. Un rebote que entra no puede acreditarse. |
| 4.5 · Canasta | Un cruce completo por el centro desde arriba suma dos puntos solo una vez. Un paso ascendente que vuelve a caer por el aro, una entrada lateral o un contacto que rebota hacia fuera deben sumar cero. | Fallido. El cruce por el centro no suma. Los casos que deben puntuar cero siguen sin poder comprobarse. |
| 5.6 · Londres | En la cabina, usa **Lugares** dos veces para ocultar y recuperar los puntos. Abre y cierra una lectura. Pulsa el stick derecho para recuperar los paneles. Comprueba Salir a la izquierda y la guía a la derecha. | Fallido. Solo se ven letras marcadas en el aire. Lugares, lectura, stick, Salir y la ciudad no quedaron confirmados. |

## Comprobaciones adicionales

- El stick pulsado en el mapa elige la mano del puntero. En taquilla, con ambos mandos y el derecho seleccionado, el gatillo izquierdo no debe embarcar. Con el izquierdo seleccionado, su gatillo sirve para embarcar. A sigue disponible.
- Con el plano fijado, pulsa y suelta X o usa la estantería para entrar en el taller. Activa una sola vez Limpiar con una vía de prueba, abre el diálogo de salida del juego con Y y cancela. Deben conservarse los puntos y desaparecer la instrucción anterior. No confirmes el borrado.
- Comprueba que la previsualización se actualiza al arrastrar un punto y que la vía recupera el detalle al soltarlo. El ajuste reduce la geometría temporal de los raíles de diez a cinco lados por sección.
- Prueba las ciudades con internet y sin conexión. Comprueba que se puede reintentar o volver al mapa. El editor no pudo reanudar la sesión de Cesium ion durante las pruebas. No se verificaron los permisos de la cuenta.
- Para medir, completa el [circuito](visitas_piloto.csv), pausa y reanuda. Extrae los CSV con `.\docs\evaluacion\piloto.ps1 extraer`. Comprueba los avisos de muestras descartadas y la continuidad de las 24 transiciones. Los [límites de captura](seguridad-quest.md) protegen las sesiones anteriores.
