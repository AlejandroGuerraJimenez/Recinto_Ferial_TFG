# Seguridad de los APK de Quest

## Capturas del piloto

El piloto almacena CSV por sesión en la carpeta `Evaluacion` de `Application.persistentDataPath`. Con 100 carpetas de sesión o 1 GiB de CSV se impide comenzar otra captura. La aplicación nunca borra sesiones. Desde V2, el escritor deja de registrar fotogramas al alcanzar aproximadamente 64 MiB por sesión. La última grabación puede superar el umbral total. Al pausar o salir se espera hasta 200 ms al hilo de fotogramas. Si tarda más, se interrumpe la toma de nuevas muestras y el hilo termina de guardar las pendientes. Si la cola se llena, el registro de eventos indica cuántas muestras se descartaron al detener la captura. Repetir las mediciones incompletas.

El responsable del piloto debe revisar el espacio antes de cada bloque de pruebas. Al terminar el bloque, cerrar la aplicación, copiar las carpetas necesarias al almacenamiento autorizado del estudio y verificar en destino la integridad de `frames.csv`, `eventos.csv` y, desde V11, `version.txt`. Eliminar manualmente del visor solo las carpetas de sesiones ya verificadas mediante el explorador de archivos autorizado para el dispositivo. Conservar las copias durante el plazo establecido para el estudio. Volver a abrir el piloto y comprobar que registra una sesión nueva.

## Compilación

El menú **Feria → Generar APK piloto Quest 3** acepta la variable de entorno `FERIA_PILOT_APK` al iniciar Unity. Por defecto escribe en `build/Feria_TFG_Piloto_V11.apk`. La variable solo cambia la ruta de salida. La versión interna del piloto es `1.1-v11`, código 11.

En `Assets/_Project/Settings/`, usar `cesium-ion-token.pilot.txt` para el piloto y `cesium-ion-token.release.txt` para entrega. El proceso de compilación copia el archivo seleccionado a `Resources/cesium-ion-token.txt`. El token queda disponible en el cliente y en la copia local. Ambos deben ser tokens públicos separados, limitados a `assets:read` y al activo `2275207`. Revisar sus permisos y consumo en [Cesium ion](https://cesium.com/learn/ion/cesium-ion-access-tokens/). Si falta el archivo específico, la compilación local ordinaria usa `cesium-ion-token.txt` con un aviso.

Para publicar, configurar en Unity una firma propia con el almacén de claves fuera del proyecto. Las compilaciones Android que no sean de desarrollo ni del paquete piloto exigen automáticamente firma personalizada, archivo de token de entrega y ausencia del símbolo global de evaluación. Iniciar Unity con `FERIA_REQUIRE_RELEASE=1` también impide generar por error el piloto o una compilación de desarrollo. Verificar el APK final con `apksigner verify --print-certs` comparando el certificado con el aprobado y revisar los permisos con `aapt dump permissions`. Confirmar en Quest el funcionamiento de los planos, los mandos y la ciudad. El control de compilación no valida los permisos del token ni la identidad del certificado.
