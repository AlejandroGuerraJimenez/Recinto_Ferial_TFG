# Feria TFG Piloto V11 · Quest 3

Abre la [checklist interactiva](checklist-v11-quest3.html) en el ordenador o imprímela. La hoja funciona sin conexión y conserva sus respuestas por separado de las anteriores. Las ciudades de la aplicación necesitan conexión a internet.

## Identificar la compilación

| Dato | Valor |
|---|---|
| Archivo | `build/Feria_TFG_Piloto_V11.apk` |
| Nombre en el visor | Feria TFG Piloto |
| Paquete | `com.ulpgc.feria_tfg.piloto` |
| Versión de Android | `1.1-v11` · código `11` · ARM64 |
| Tamaño | 72 425 813 bytes |
| SHA-256 | `A865D44485BE5598A0DA765AA20A563D211AE894BE547A61A516390280015572` |

El archivo anterior llamado V11 aún se identificaba como `1.1-v2`, código 2. La copia local `Feria_TFG_Piloto_V11_previa_codigo2.apk` se conserva para comparar. Usa la versión y la huella al identificar una prueba.

## Instalar sin borrar las partidas

1. Si quedan mediciones por guardar, extráelas antes de actualizar. Usa el [procedimiento de conexión](piloto.md) y autoriza la depuración USB en un solo visor. Cierra la aplicación y desconecta Quest Link.
2. Desde la raíz del proyecto, ejecuta en PowerShell las dos primeras órdenes.

~~~powershell
.\docs\evaluacion\piloto.ps1 comprobar
.\docs\evaluacion\piloto.ps1 instalar
~~~

El instalador usa V11 por defecto. También acepta `-Version V11`. Revisa la huella y espera el mensaje **OK: Feria TFG Piloto 1.1-v11 (11) en el visor.** Se usa ADB con actualización en sitio y se comprueba la versión instalada. Se necesitan ADB y AAPT del SDK incluido con Unity 6000.6.2f1 o disponibles en la ruta de comandos. Si Android rechaza la firma o la versión, guarda el error y conserva la aplicación y sus datos.

3. Desconecta el cable, usa las correas y despeja la zona. Abre Feria TFG Piloto en Orígenes desconocidos. Comprueba los récords y el diseño guardado antes de editar. Interrumpe la prueba si sientes molestias.

## Qué probar primero

El filtro **Seguimiento V1** reúne los siete casos originales y permite compararlos con la [evaluación V2](piloto-v2.md). Da prioridad a 4.4, 4.5 y 5.6. Después selecciona **Todas** y completa los demás bloques. Usa «Sin probar» cuando falte un desbloqueo, una condición de red o una forma segura de reproducir el caso.

| Bloque | Cambios y criterios |
|---|---|
| 0 · Mapa | Selección de mano, recuperación del puntero, fijación y liberación del plano, Resumen, marcas de visita y cancelación del borrado. Todas las parcelas requieren Entrar, incluida la noria. |
| 1 · Río | Contacto con START, agarre y reposición de dardos, sólidos, globos móviles y penalización por bomba. |
| 2 · Sídney | Fallo del anzuelo recuperable, reinicio de los seis patos a intervalos de 60°, trayectorias variadas y ritmo medio ×1,5 en Difícil. |
| 3 · Nueva York | Contactos de ambos puños, mecanismos de retorno, un intento por golpe y mejor marca. |
| 4 · Chicago | Tiros oblicuos y rápidos, rebotes, balones simultáneos y reutilizados. Cada acierto suma 2 una vez. Objetivos de 10 y 16 puntos en 40 s. |
| 5 · Londres | Separar carga de ciudad, guía y progreso. Comprobar paneles, [fotografías y créditos](../../Assets/_Project/Resources/Landmarks/ATTRIBUTION.txt), recuperación y vuelta completa con ciudad visible. |
| 6 · Taller | Selección de superficie, edición con ambas manos, confirmaciones, recuperación, simulación y persistencia de borradores. Usar una vía desechable para sustituir o limpiar. |
| 7 · Estabilidad | Red, reintento, suspensión y continuidad. El modo sin ciudad se ofrece en las cuatro casetas. |
| 8 · Común | Colisiones y deslizamiento, zona de juego, giro, botones físicos, paneles móviles, avisos de progreso y bloqueo de Difícil. Repetir en las cuatro casetas e identificar cada incidencia por su destino. |

Registra mano, dificultad, pasos, resultado esperado y observado, frecuencia y si impide continuar. Exporta el TXT antes de iniciar otra sesión o mover la hoja. La impresión respeta el filtro y la exportación incluye los 100 casos. Guarda las notas por separado de los datos de participantes.

## Medición técnica separada

Sigue el [protocolo cronometrado](piloto.md) y la [plantilla de visitas](visitas_piloto.csv) en un solo arranque. Haz dos visitas seguidas por destino en el orden de la tabla y deja 15 segundos en el mapa después de cada regreso. Evita las pruebas deliberadas de desconexión y suspensión durante la medición. Al terminar, deja la aplicación en segundo plano, conecta el visor y ejecuta lo siguiente.

~~~powershell
.\docs\evaluacion\piloto.ps1 extraer
~~~

Se copia la última sesión a `$HOME\FeriaPiloto`. Para otra sesión, añade `-Sesion` seguido de su identificador de 32 caracteres hexadecimales. Verifica `version.txt`, `frames.csv`, `eventos.csv`, los resúmenes y las 24 transiciones completas. Una sesión anterior puede carecer de versión. Revisa los [límites de captura y la configuración de Cesium](seguridad-quest.md).

## Verificación y límites

El 31 de diciembre de 2026 pasaron 189 pruebas de edición, 83 de juego en Unity y 36 del análisis de datos. Los informes locales de Unity son `Logs/entrega-v11-EditMode.xml`, `Logs/entrega-v11-PlayMode.xml` y `Logs/entrega-v11-Android.log`. Se verificaron el manifiesto ARM64 y la firma APK v2 con el mismo certificado Android Debug de la compilación anterior. Es una compilación de pruebas.

Con ADB simulado y los dos archivos reales, el instalador rechazó la APK de código 2, aceptó la de código 11 y detectó una versión instalada incorrecta. En Edge se comprobaron los 100 casos, el filtro de siete incidencias, el guardado local, la exportación y el reinicio de la hoja.

Para recompilar, abre Unity 6000.6.2f1 y usa **Feria → Generar APK piloto Quest 3**. Si defines `FERIA_PILOT_APK`, cambia solo la ruta. Al recompilar vuelve a medir la huella. Los binarios y registros de ejecución son locales.

La compilación usa el token compartido de Cesium. Quedan pendientes en Quest 3 la instalación, los controles físicos, la carga real de ciudades y las mediciones de rendimiento y comodidad. Un resultado automático correcto no acredita estos casos.
