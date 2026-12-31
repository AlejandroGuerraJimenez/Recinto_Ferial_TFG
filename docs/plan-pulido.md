# Plan de pulido y validación en Quest 3

La referencia actual es la [APK piloto V11](evaluacion/piloto-v11.md) y su [checklist de Quest 3](evaluacion/checklist-v11-quest3.html). Antes de cada comparación se registra su hash, el estado del progreso, la red y la frecuencia del visor. Las pruebas de Unity y las observaciones en Quest se registran por separado.

| Fase | Trabajo | Criterio de aceptación |
|---|---|---|
| 1. Controles | Dar prioridad al mando derecho, separar la pesca de los menús y detener los cronómetros durante la salida. | Mirar otro botón no cambia la selección. Cancelar conserva el tiempo y no acciona el anzuelo. |
| 2. Datos y navegación | Proteger Demo y Limpiar, gestionar errores de carga y aislar las capturas. | Cancelar conserva el trazado tras reabrir. Una carga fallida permite reintentar. Cada extracción identifica una sesión. |
| 3. Renderizado | Revisar materiales URP, estéreo y recuperación de Cesium. | En ambos ojos se leen los carteles en las doce visitas, también sin red. Anotar escena, objeto, momento y registro si aparece magenta. |
| 4. Experiencia | Unificar idioma, añadir sonido y vibración breve. Conservar los marcadores de las máquinas sin tarjetas finales. | Inicio, acción y fin se distinguen sin instrucciones externas. Comprobar volumen, intensidad y alcance físico. |
| 5. Regresión | Ejecutar EditMode, PlayMode y análisis de evaluación. Compilar y verificar la APK. | Registrar resultados reales y separar fallos previos de regresiones. |
| 6. Dispositivo | Seguir [el piloto](evaluacion/piloto.md) y [el protocolo](evaluacion/protocolo.md). | Tres recorridos por configuración. Comparar p95 con 1000/Hz, memoria tras regresar, pérdidas y tiempo hasta interacción. Cambiar una variable cada vez. |

## Registro de la versión piloto del 21 de diciembre de 2026

| Comprobación | Resultado |
|---|---|
| EditMode | 158 superadas, ninguna omitida |
| PlayMode | 29 superadas, ninguna omitida |
| Análisis de rendimiento y usabilidad en Python | 36 superadas con datos de prueba |
| Extracción de sesiones | Selección reciente, explícita e inexistente comprobadas con una lista simulada |
| Android | Compilación correcta para arm64-v8a, firma v2 verificada, 11 audios y dos mallas del botón incluidos |
| Quest 3 | Pendiente. ADB no detectó un visor conectado durante la verificación |

El SHA-256 histórico de `build/Feria_TFG_Piloto.apk` es `E81CB84EDA8B5AD821C53F0C472500A9779ACCEBE78ADDAC22C07A5EA2E0F3F7`. Si cambia, registrar el nuevo identificador antes de comparar resultados. Los informes locales están en `Logs/final-EditMode.xml`, `Logs/final-PlayMode.xml` y `Logs/final-pilot.log`.

## Comprobaciones por escena

Aplicar también las seis comprobaciones de interacción propuestas por Grok y adaptadas al proyecto.

1. Sin seguimiento del mando, mirar un control y confirmar que solo se ilumina el objetivo correcto.
2. Con seguimiento, mirar otro botón mientras se apunta con el mando. Debe prevalecer el mando.
3. Pulsar una vez dentro y fuera del área activa. No debe haber activaciones dobles ni sin contacto.
4. Probar Demo y Limpiar con una vía propia. Cancelar con B o Esc y comprobar que el archivo se conserva.
5. Alternar entre mirada y mando durante la misma sesión sin duplicar la selección.
6. Perder el seguimiento a mitad de una confirmación y comprobar que se cancela antes de reintentar.

- Mapa. Fijar superficie, cancelar el borrado, entrar y volver sin perder posición ni récords.
- Globos. Probar agarre, trayectoria, impactos rápidos, bombas y reinicio.
- Patos. Pulsar INICIO, mover la caña, pescar y cancelar la salida durante una ronda.
- Boxeo. Probar golpes lentos, laterales y dobles, retorno del brazo y puntuación.
- Canasta. Comprobar lanzamientos, rebotes, cruce inverso y una sola anotación por enceste.
- Noria. Probar ambos gatillos por separado, altura, límites, referencias de Londres y salida desde la cabina.
- Taller. Probar cancelación, deshacer, persistencia, pérdida de seguimiento y recuperación del anclaje.

Interrumpir ante malestar. Registrar incidencias antes de retocar geometría, físicas o iluminación. Conservar la entrega sin instrumentación separada del piloto. Revisar los permisos del manifiesto combinado con cada función XR activa antes de retirar permisos del SDK.

## Evidencias pendientes del visor

| Comprobación | Qué registrar | Decisión posterior |
|---|---|---|
| Materiales | En una primera visita y una repetición, distinguir texto, fondo y botones. Repetir sin red para activar la recuperación de ciudad. | Si aparece magenta, identificar el material y el mensaje de Unity en ese instante antes de sustituirlo. |
| Audio y tacto | Comprobar la música al fijar el mapa, el volumen de los efectos, el mando que responde y la vibración tras cada acierto. | Ajustar volumen y lateralidad según la mano que se utilice. Los avisos de puntuación usan inicialmente el mando derecho. |
| Rendimiento | Medir el tiempo de fotograma y memoria con la misma ruta, incluida una sesión prolongada y reanudación. | Optimizar primero la fase que exceda su presupuesto. Las pruebas de escritorio no acreditan el rendimiento de Quest. |
| Accesibilidad | Observar el alcance de los controles y la legibilidad sentado y de pie. | Ajustar las dimensiones originales en Blender si hay dificultades repetibles. |

## Datos y permisos

El script de extracción selecciona una sesión por fecha de modificación del directorio o por identificador explícito. Usar el identificador cuando haya varias sesiones próximas. Registrar el responsable y la fecha de eliminación acordada de los CSV. No borrar datos de participantes sin revisar el consentimiento.

El procesador de manifiestos de Unity Meta OpenXR añade `IMPORT_EXPORT_IOT_MAP_DATA` al activar los anclajes AR que utiliza el taller. También añade `BOUNDARY_VISIBILITY` y `USE_COLOCATION_DISCOVERY_API` con las funciones de visibilidad de límites y descubrimiento de dispositivos. No se encontró una llamada directa a estas dos funciones en los scripts propios. Para una prueba de mínimos permisos, desactivar por separado cada función opcional en Android, inspeccionar el manifiesto generado y validar en el visor la vuelta al mapa, el seguimiento y la recuperación de la superficie. Conservar los anclajes AR.
