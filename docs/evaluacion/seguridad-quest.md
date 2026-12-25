# Seguridad de los APK de Quest

## Capturas del piloto

El piloto almacena CSV por sesión en la carpeta `Evaluacion` de `Application.persistentDataPath`. Antes de abrir una sesión se comprueba si ya hay 100 carpetas de sesión o 1 GiB de CSV. Si se alcanza un umbral, la aplicación continúa sin grabar y deja un aviso en el registro. Una grabación en curso puede superar 1 GiB. La aplicación nunca borra sesiones.

El responsable del piloto debe revisar el espacio antes de cada bloque de pruebas. Al terminar el bloque, cerrar la aplicación, copiar las carpetas necesarias al almacenamiento autorizado del estudio y verificar en destino la integridad de `frames.csv` y `eventos.csv`. Eliminar manualmente del visor solo las carpetas de sesiones ya verificadas mediante el explorador de archivos autorizado para el dispositivo. Conservar las copias durante el plazo establecido para el estudio. Volver a abrir el piloto y comprobar que registra una sesión nueva.

## Compilación

El menú **Feria → Generar APK piloto Quest 3** acepta la variable de entorno `FERIA_PILOT_APK` al iniciar Unity. Por defecto escribe en `build/Feria_TFG_Piloto.apk`. Para probar sin reemplazar ese archivo, usar una ruta distinta como `build/Feria_TFG_Auditoria.apk`.

En `Assets/_Project/Settings/`, usar `cesium-ion-token.pilot.txt` para el piloto y `cesium-ion-token.release.txt` para entrega. El proceso de compilación copia el archivo seleccionado a `Resources/cesium-ion-token.txt`. El token queda disponible en el cliente y en la copia local. Ambos deben ser tokens públicos separados, limitados a `assets:read` y al activo `2275207`. Revisar sus permisos y consumo en [Cesium ion](https://cesium.com/learn/ion/cesium-ion-access-tokens/). Si falta el archivo específico, la compilación local ordinaria usa `cesium-ion-token.txt` con un aviso.

Para publicar, configurar en Unity una firma propia con el almacén de claves fuera del proyecto. Iniciar Unity con `FERIA_REQUIRE_RELEASE=1` para exigir una compilación Android sin piloto, sin modo de desarrollo, sin símbolo global de evaluación, con firma personalizada configurada y archivo de token de entrega. Verificar el APK final con `apksigner verify --print-certs` comparando el certificado con el aprobado y revisar los permisos con `aapt dump permissions`. Confirmar en Quest el funcionamiento de los planos, los mandos y la ciudad. El control de compilación no valida los permisos del token ni la identidad del certificado.
