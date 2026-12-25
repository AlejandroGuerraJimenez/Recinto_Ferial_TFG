# Verificación de las correcciones en Quest 3

## Controles

| Dónde | Acción |
|---|---|
| Mapa | Pulsa el stick de la mano con la que quieras apuntar. El gatillo de esa mano selecciona el plano y confirma Entrar. Si solo se detecta un mando, se usa ese. Para la noria, apunta a la maqueta y pulsa el gatillo. |
| Mapa | B o menú izquierdo sueltan el plano o permiten volver a solicitar permiso. Y abre la confirmación de salida del juego. |
| Casetas y noria | Pulsa el stick derecho para recuperar los paneles de Salir y Dificultad cuando estén disponibles. Pulsa el izquierdo para alternar entre giro continuo y giro de 30°. Centra el stick derecho para volver a girar por pasos. |
| Salida | Apunta a Salir o No y confirma con el gatillo. Sin seguimiento de ambos mandos, la dirección del visor apunta a los botones. Para cancelar también se admite B, menú izquierdo o Esc en el editor. |
| Taller | El mando del puntero controla el gatillo, el agarre, la edición con A o X y la precisión al pulsar el stick. El otro permite deshacer y centrar. B o menú izquierdo cancelan la edición. Al cambiar de mano durante una operación, suelta los controles antes de reintentar. |

## Pruebas automáticas

Unity 6000.6.2f1 superó 159 pruebas EditMode y 44 PlayMode, sin omisiones. Los informes locales están en `Logs/audit-EditMode.xml` y `Logs/verified-PlayMode.xml`. La primera ejecución de PlayMode detectó cinco fallos en Globos por inicializar MaterialPropertyBlock en un campo del componente. Tras trasladar la creación a la preparación del efecto se repitió la suite completa de PlayMode.

Las pruebas nuevas cubren los cuatro botones de entrada mediante rayos y colliders, la cancelación por mirada, el bloqueo de acciones del mapa, la selección de mano según el seguimiento disponible, el giro y el recentrado. También comprueban la reutilización del efecto, el retorno único de proyectiles, el reparto de comprobaciones de teselas, la previsualización del trazado y los límites de sesiones. Las 36 pruebas de `python -B -m unittest discover -s docs/evaluacion` usan datos sintéticos.

## APK de prueba verificada

Unity generó `build/Feria_TFG_Auditoria.apk` para ARM64 con el identificador `com.ulpgc.feria_tfg.piloto`. SHA-256 `D8CE9164815C09DE17941B1292AA145601FCFF8B437378E63D07350DCA9EC7D8`. Se comprobó que la APK piloto anterior conserva su hash original.

La firma v2 es válida con certificado Android Debug. Uso interno. El manifiesto de la nueva APK ya no solicita importación y exportación de mapas, visibilidad de límites ni descubrimiento de colocación. Tampoco solicita seguimiento ocular. Mantiene permisos de escena, anclajes, seguimiento de manos, modelos de mandos y red. La compilación utilizó el token compartido de Cesium. Quedan por verificar su alcance efectivo y la conexión a las ciudades. El editor no pudo reanudar la sesión de Cesium ion durante las pruebas.

## Pendiente en el visor

1. Verificar los [controles de seguridad](seguridad-quest.md) y registrar la huella de la APK instalada. El script de instalación del piloto original apunta a `Feria_TFG_Piloto.apk`. Para probar la versión revisada, instalar específicamente `build/Feria_TFG_Auditoria.apk`. Comparten identificador de aplicación y una sustituye a la otra en el visor.
2. Conceder y denegar el permiso espacial. Probar ambos mandos por separado, recuperar seguimiento y cambiar de mano. Abrir las cuatro casetas desde el mapa, entrar en la noria y volver desde la cabina. Comprobar la legibilidad con fondos claros.
3. Cancelar la salida apuntando a un control del fondo. Verificar que se conserva el progreso. En el taller, perder el seguimiento entre las dos pulsaciones de Limpiar y comprobar que la vía sigue intacta.
4. Probar el entorno con y sin red. Cronometrar la primera interacción útil y la primera malla visible por separado. Repetir el [circuito](visitas_piloto.csv) tres veces a frecuencia fija. Revisar p95, CPU, GPU, asignaciones y memoria tras los regresos. Comparar especialmente 20 explosiones y arrastres con 10, 64 y 128 puntos. La precarga de explosiones reserva memoria al entrar en Globos.
5. Pausar y reanudar, salir y extraer la captura. Revisar la continuidad de las muestras y las 24 transiciones. Comparar la versión instrumentada y una sin captura usando medición externa. La comprobación de fluidez, comodidad y rendimiento real requiere el dispositivo.
