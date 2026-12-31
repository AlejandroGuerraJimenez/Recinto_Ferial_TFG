# Piloto técnico de las seis atracciones en Quest 3

El instalador selecciona la [V11](piloto-v11.md) por defecto. Usa la [checklist de Quest 3](checklist-v11-quest3.html) en una sesión separada del recorrido cronometrado. La [ficha V2](piloto-v2.md) conserva los resultados anteriores.

Objetivo — validar la captura y detectar problemas del recorrido antes del estudio. Una sesión, doce visitas y doce regresos. Reservar unos 25–35 minutos. No hace falta borrar datos de la feria.

## Preparación

1. Cargar visor y mandos. Usar una red Wi-Fi estable con internet para Cesium. Preparar un espacio despejado con una superficie plana reconocible. Anotar red, hora, batería y configuración. No activar Quest Link. Mantener el mismo ajuste de frecuencia entre visitas.
2. Con el modo de desarrollador activado en las Quest, conectar un cable USB de datos. Aceptar la depuración USB en el visor para este ordenador. Si no aparece, comprobar el modo de desarrollador en Meta Horizon y reconectar el cable.
3. Abrir PowerShell en la carpeta del proyecto y ejecutar las órdenes de una en una.

~~~powershell
Set-Location "$HOME\Documents\TFG\proyecto\Recinto_Ferial_TFG"
.\docs\evaluacion\piloto.ps1 comprobar
.\docs\evaluacion\piloto.ps1 instalar
~~~

Continuar únicamente si se muestra un dispositivo con estado device, la instalación devuelve Success y se confirma 1.1-v11 (11) en el visor. Si indica unauthorized, aceptar el aviso dentro del visor. Si la lista está vacía, comprobar cable, puerto y depuración. Si Windows bloquea el script, usar desde esa carpeta las órdenes equivalentes del apartado final.

## Registro manual

Antes de empezar abrir una copia de visitas_piloto.csv en otro dispositivo o imprimirla. Si es posible, pedir a otra persona que cronometre. Usar segundos y punto decimal. Para cada visita iniciar dos cronómetros juntos al confirmar la entrada. Parar uno al responder un control y el otro al reconocer la ciudad, en cualquier orden. Medir aparte el regreso desde la confirmación de salida. Anotar en incidencias cualquier error, ayuda, ronda corta o escenario alternativo. Dejar vacíos los datos sin medir. Después de extraer los archivos, completar sesion con el nombre de la carpeta de la captura. La primera visita puede aprovechar caché previa.

## Un solo arranque

4. Desconectar el cable para jugar. Abrir Biblioteca, filtrar por orígenes desconocidos e iniciar Feria TFG Piloto (com.ulpgc.feria_tfg.piloto). Permitir los datos espaciales. Si no se detecta una superficie, revisar la configuración de espacio de la habitación. B permite repetir el aviso o liberar un plano fijado.
5. Apuntar al plano elegido y pulsar el gatillo. Cuando el mapa esté colocado, esperar 15 segundos sin apuntar a la noria. No cerrar ni suspender la aplicación entre visitas.
6. **Río 1.** Apuntar a los dardos y confirmar Entrar. Cronometrar desde la confirmación hasta la primera respuesta de un control y, por separado, hasta distinguir el Pan de Azúcar. Mantener la dificultad fácil. Pulsar START, coger un dardo, lanzar a los globos y repetir durante 30 segundos. Si la ronda termina antes, anotar la duración real.
7. Apuntar con el mando derecho al panel Salir, pulsar el gatillo y confirmar el regreso. Medir hasta que responda el mapa. Esperar 15 segundos completos después de que responda. Repetir los pasos 6 y 7 para **Río 2**.
8. **Sídney 1 y 2.** Repetir el ciclo de los pasos 6 y 7 dos veces en la pesca de patos. Identificar la Ópera, pulsar INICIO, apuntar con la caña al aro de un pato y pulsar el gatillo. Comprobar si registra la captura.
9. **Nueva York 1 y 2.** Repetir el mismo ciclo dos veces en boxeo. Observar si se carga la calle junto al Madison Square Garden. Pulsar START, esperar al despliegue del brazo, golpear la bola y comprobar la puntuación y el retorno del brazo.
10. **Chicago 1 y 2.** Repetir el ciclo dos veces en baloncesto. Identificar el entorno del United Center, pulsar el botón de inicio, recoger el balón, lanzar y comprobar si registra la canasta.
11. **Londres 1.** Apuntar a la noria. Confirmar Entrar como en las demás parcelas. Cronometrar desde la confirmación. Cuando aparezca la taquilla, apuntar con el mando derecho a Sí en «¿Subir a la noria?» y pulsar el gatillo derecho o A. Anotar cuándo responde y cuándo se reconoce el entorno de Londres. Observar el recorrido 30 segundos, localizar un punto de interés y volver como en el paso 7. Esperar 15 segundos. El piloto corto no acredita una vuelta completa. Para validar el progreso, hacer aparte una vuelta de 60 segundos a partir del embarque con la ciudad visible.
12. Repetir el paso 11 para **Londres 2**. Tras el último regreso esperar otros 15 segundos. Si aparece el escenario alternativo, se interrumpe la red o hay un reintento, anotarlo. No considerar ese intento una carga correcta de la ciudad. Si hay malestar, interrumpir la sesión.
13. **Montaña rusa 1.** Con el mapa fijado, pulsa una vez X en el mando izquierdo. Suelta el botón, porque dentro del taller X deshace cambios. Si pide una superficie, elige una plana con el gatillo. Cronometra desde X hasta que se vea la mesa y, por separado, hasta que responda un control. En esta escena entorno_s significa mesa visible. No hay ciudad que descargar.
14. Apunta con el mando derecho y pulsa el gatillo sobre **Demo** solo si el taller está vacío y no hay un trazado que quieras conservar. Los cambios se guardan automáticamente. Si tienes un trazado válido, usa ese mismo en ambas visitas. Anota longitud y número de puntos. Pulsa **Simular**, observa el carro hasta Fin o 30 segundos, pausa y reanuda si sigue en marcha. Pulsa **Detener** y **Salir**. Confirma la vuelta al mapa. Comprueba la posición del mapa, anota si pide recolocarlo y espera 15 segundos desde que responda.
15. **Montaña rusa 2.** Vuelve con X. Antes de tocar nada, comprueba si se mantienen trazado, longitud y puntos. Repite la simulación con la misma velocidad. Si no reaparece la vía, anota la incidencia antes de recuperarla. Sal al mapa y espera 15 segundos. Si una vía previa impide simular, registra el aviso en vez de borrarla.
16. Abrir el menú del sistema y dejar la aplicación en segundo plano para que guarde los búferes. Reconectar por USB, aceptar la depuración si se solicita y ejecutar desde el mismo PowerShell:

~~~powershell
.\docs\evaluacion\piloto.ps1 extraer
~~~

El script copia solo la sesión más reciente a una carpeta nueva dentro de FeriaPiloto en tu perfil de Windows y ejecuta el análisis con Python 3. Comprueba el código de sesión antes de asociar las notas. Para seleccionar otra captura utiliza `extraer -Sesion <código de 32 caracteres>`. El script conserva los originales del visor. Registra el plazo de conservación acordado en el consentimiento y elimina las copias del visor y del ordenador cuando venza.

## Comprobar resultados

- eventos.resumen.csv debe contener 24 transiciones completas. Por orden, BalloonThrow, DuckFishing, PunchingBall, BasketballHoop, FerrisWheel y RollerCoaster, cada una con visitas 1 y 2, cada visita con entrada y regreso. Si hubo una pausa en la transición, repetir el piloto.
- frames.csv debe incluir intervalos positivos y frecuencias detectadas. En frames.resumen.csv comprobar n y total para CPU y GPU. Si n es cero, falta la medición. Revisar p95_excede por fase y registrar qué fase supera el presupuesto.
- La carga técnica acaba al cargar la escena. Los tiempos de interacción y de entorno se anotan aparte en visitas_piloto.csv. Si no se distingue un hito, dejarlo vacío y explicar el motivo. La memoria reservada por Unity y la memoria total de la aplicación son medidas diferentes. No deducir fotogramas perdidos del compositor a partir de los FPS.
- Conservar cada sesión por separado. Verificar que version.txt contiene 1.1-v11 y cotejar la APK con Get-FileHash .\build\Feria_TFG_Piloto_V11.apk. No usar estos datos como evaluación final.

## Alternativa sin script

~~~powershell
$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
& $adb devices
& $adb install -r .\build\Feria_TFG_Piloto_V11.apk
& $adb shell dumpsys package com.ulpgc.feria_tfg.piloto | Select-String "versionCode=|versionName="
# Después de la prueba
$destino = "$HOME\FeriaPiloto\$(Get-Date -Format yyyyMMdd-HHmmss)"
New-Item -ItemType Directory -Path $destino
& $adb pull /sdcard/Android/data/com.ulpgc.feria_tfg.piloto/files/Evaluacion $destino
Get-ChildItem $destino -Recurse -Filter frames.csv | ForEach-Object { python -B .\docs\evaluacion\analizar.py $_.FullName }
~~~


