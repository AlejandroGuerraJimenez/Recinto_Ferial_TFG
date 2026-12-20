# Evaluación de la feria en Meta Quest 3 · Piloto v2

El piloto sirve para comprobar que dos observadores reconocerían los mismos eventos. Separar sus datos de la muestra final. Acordar con el tutor la muestra, el consentimiento, la conservación de datos y la versión española del SUS antes de reclutar.

## Preparación

Copiar las plantillas a una carpeta privada por sesión. Usar un código sin nombre. Completar sesion.csv y registrar el hash del APK con Get-FileHash. Identificar también los cambios locales si la compilación no corresponde al commit. Mantener iguales la red, los ajustes gráficos, el estado inicial del progreso y el periodo de reposo entre recorridos. Anotar desviaciones. Separar capturas instrumentadas y APK de entrega.

## Recorrido técnico

Hacer tres recorridos como mínimo por configuración. Reiniciar la aplicación al comenzar cada recorrido. Visitar dos veces cada destino consecutivamente (cinco ciudades y taller) y volver al mapa después de cada visita. Primera significa primera visita del recorrido. Registrar caché desconocida si no se ha verificado su estado.

| Orden | Escena | Referencia para reconocer el entorno | Acción |
|---|---|---|---|
| 1 | BalloonThrow | Pan de Azúcar, Río | Lanzar un dardo |
| 2 | DuckFishing | Ópera de Sídney | Pescar un pato |
| 3 | PunchingBall | Calle junto al Madison Square Garden, Nueva York | Golpear la bola |
| 4 | BasketballHoop | United Center, Chicago | Lanzar a canasta |
| 5 | FerrisWheel | Vista urbana desde la noria de Londres | Iniciar el recorrido |
| 6 | RollerCoaster | Mesa del taller visible tras pulsar X | Simular la misma vía y comprobar persistencia al regresar |

1. Capturar 15 s de mapa estable. Al confirmar el destino iniciar la ventana de entrada. Medir desde esa confirmación por separado hasta la primera respuesta visible a una acción y hasta reconocer la referencia de la tabla. Intentar interactuar en cuanto aparezcan los controles. Anotar si la referencia queda fuera de campo.
2. Cerrar entrada al poder interactuar. Capturar 30 s de juego desde el inicio de la actividad, repitiendo la acción cuando sea posible. Registrar duración real si termina antes. Identificar por separado el entorno alternativo, los errores y los tiempos sin observar.
3. Medir regreso desde confirmar la salida hasta que el mapa responda. Registrar memoria de la aplicación a los 15 s de volver y pico de cada transición usando el mismo contador y unidad. Registrar fotogramas perdidos por ventana como incremento del contador.
4. Usar una fila de visitas.csv por visita. En frames.csv introducir una fila por fotograma con fase mapa, entrada, juego o regreso. Asociar el mapa al destino del que se regresa. El mapa inicial lleva visita 0. Usar intervalos reales entre fotogramas de la aplicación en ms. Dejar vacíos los datos ausentes. Conservar capturas originales y anotar fuente y reloj. Si solo hay promedios, no calcular percentiles a partir de ellos.
5. Ejecutar python analizar.py RUTA/frames.csv. El resumen se guarda junto a la captura. Comparar el p95 con 1000/Hz y revisar CPU y GPU por separado. Mostrar cargas individuales y memoria por orden de regreso. Repetir cambiando un único parámetro cada vez.

## Piloto con participantes

Explicar el propósito, la duración prevista, los datos recogidos, quién tendrá acceso y cuándo se eliminarán. Recoger el consentimiento acordado por separado. Recordar que se evalúa la aplicación y que se puede parar en cualquier momento. Detener la sesión si aparece malestar.

Leer solo la columna de consigna. Alternar Río y Sídney como primer destino entre participantes y usar Londres después. Iniciar el cronómetro al terminar de leer y pararlo al cumplir el criterio. Excluir las cargas del tiempo activo y anotarlas aparte.

| ID | Consigna | Criterio observable |
|---|---|---|
| T1 | Coloca el mapa donde te resulte cómodo. | Mapa colocado y participante confirma que puede usarlo |
| T2 | Viaja a la ciudad que te indique. | Entra en el destino asignado |
| T3 | Juega una partida hasta ver tu resultado. | Aparece el resultado |
| T4 | Vuelve al mapa de la feria. | Mapa interactivo |
| T5 | Viaja a Londres y encuentra un punto de interés. | Identifica un punto mostrado y dice su nombre |
| T6 | Vuelve al mapa y dime qué progreso llevas. | Lee un dato que coincide con el progreso mostrado |

Contar como error cada acción equivocada que obligue a corregir el recorrido. Repetir literalmente la consigna no cuenta como ayuda. Si pide orientación, dar una pista y anotarla. Codificar libre, con_ayuda, abandono (decide dejar la tarea), incompleta (no alcanza el criterio al concluir el intento) o fallo_tecnico. Marcar pendientes como no_realizada. Separar fallos técnicos del cálculo de éxito y publicar los recuentos por estado.

Después de cada tarea preguntar por comodidad de 1 (muy incómodo) a 5 (muy cómodo). Al final recoger el SUS completo y preguntar por sensación de presencia de 1 (ninguna) a 5 (muy alta) y qué dificultó la visita. Para SUS sumar respuesta menos uno en ítems impares y cinco menos respuesta en pares, y multiplicar la suma por 2,5. Dejar sin puntuación cuestionarios incompletos. Evaluar aprendizaje aparte.

Antes de cerrar el piloto verificar que se pueden distinguir los dos tiempos de entrada, que las capturas coinciden con las visitas y que las consignas se entienden. Registrar cambios del protocolo antes de repetir.

## Captura de Unity

En el perfil Android de evaluación añadir FERIA_EVALUACION a Scripting Define Symbols y activar Frame Timing Stats. Registrar ambos ajustes. Mantener el perfil de entrega sin el símbolo. Compilar desde Fairground. Anotar versión, hash, frecuencia seleccionada y configuración de Cesium en sesion.csv. Cada arranque genera un identificador y un recorrido 1. Distinguir las repeticiones por identificador. Esperar al menos 15 s en el mapa tras cada regreso. Al finalizar, poner la aplicación en segundo plano para vaciar los búferes antes de copiar.

Desde la raíz del proyecto con adb en PATH, usar un directorio privado fuera del repositorio. Sustituir RUTA por la carpeta de la sesión extraída.

~~~powershell
adb devices
adb pull /sdcard/Android/data/com.ulpgc.feria_tfg.piloto/files/Evaluacion "$HOME/FeriaPiloto"
python docs/evaluacion/analizar.py RUTA/frames.csv RUTA/visitas.csv
python docs/evaluacion/usabilidad.py RUTA
~~~

El segundo argumento de analizar.py es opcional. Aportar visitas.csv en orden cronológico para producir visitas.svg. Registrar ahí memoria de la aplicación con el mismo contador externo en todo el ensayo. La memoria reservada por Unity en frames.csv tiene otro alcance.

Leer eventos.resumen.csv para duraciones técnicas desde la solicitud hasta completar la operación asíncrona. Descartar transiciones interrumpidas o incompletas. Contrastar con vídeo para interacción, visibilidad y partida efectiva. La fase juego automática incluye menús y espera dentro de la atracción. Para estudiar solo los 30 s de actividad, filtrar una copia por t_s antes del análisis. La fase se asigna al final del intervalo. Una carga muy breve puede carecer de muestras intermedias.

En frames.resumen.csv, n/total indica cobertura. FPS deriva del intervalo entre LateUpdate. CPU y GPU proceden de FrameTimingManager y pueden llegar con retraso. Revisar los límites de fase y excluir conclusiones con datos insuficientes. Sin Hz se omite la comparación. Un p95 superior al presupuesto se marca con 1. Medir pérdidas del compositor por separado. Registrar pausas y repetir las ventanas afectadas. Contrastar el coste de escritura y asignaciones con el APK sin captura.

