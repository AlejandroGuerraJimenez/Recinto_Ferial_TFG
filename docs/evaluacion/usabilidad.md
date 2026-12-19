# Análisis de usabilidad del piloto

Este bloque cubre solo el resumen de `tareas.csv` y `cuestionario.csv`. La instrumentación Unity y el análisis de rendimiento quedan fuera.

El script usa únicamente la biblioteca estándar de Python. No inventa observaciones: un campo vacío permanece vacío y un SUS incompleto no recibe puntuación. El aprendizaje se evalúa aparte y no entra en estos resúmenes.

## Entradas

Copiar las plantillas a una carpeta privada por sesión, o reunir varias sesiones en los mismos CSV con un código sin nombre.

`tareas.csv`:

```
sesion,tarea,destino,estado,activo_s,carga_s,errores,pistas,comodidad,observaciones
```

`cuestionario.csv`:

```
sesion,sus1,sus2,sus3,sus4,sus5,sus6,sus7,sus8,sus9,sus10,sus_total,presencia,comentarios
```

Usar punto decimal. Cada sesión presente en `tareas.csv` debe tener las seis tareas T1–T6. Si una tarea no se llegó a hacer, marcarla `no_realizada` y dejar vacíos tiempos, errores, pistas y comodidad.

Estados admitidos: `libre`, `con_ayuda`, `abandono`, `incompleta`, `fallo_tecnico`, `no_realizada`.

- T2: destino Río o Sídney. También se aceptan Rio, Sidney y Sydney.
- T5: destino Londres.
- `libre` no admite pistas. `con_ayuda` exige al menos una pista.
- Comodidad: entero de 1 (muy incómodo) a 5 (muy cómodo), o vacío si no se observó.
- Presencia: entero de 1 (ninguna) a 5 (muy alta), o vacío.
- Ítems SUS: enteros de 1 a 5. Si falta alguno, el cuestionario queda sin puntuación y no admite `sus_total`.

## Puntuación SUS

En los ítems impares se suma respuesta menos uno. En los pares, cinco menos respuesta. La suma se multiplica por 2,5. El resultado queda entre 0 y 100.

Si `sus_total` viene relleno, debe coincidir con esa puntuación. Si el cuestionario está incompleto, `sus_total` tiene que estar vacío.

## Éxito, denominador y exclusiones

El éxito sin ayuda de cada tarea es el recuento de `libre`.

El denominador incluye solo intentos: `libre`, `con_ayuda`, `abandono` e `incompleta`.

Quedan fuera del cálculo de éxito:

- `fallo_tecnico`, publicado aparte como exclusión técnica
- `no_realizada`, publicado como pendiente

`con_ayuda` cuenta como intento y no como éxito sin ayuda. La tasa es `exito_sin_ayuda / denominador`, o queda vacía si el denominador es 0.

La comodidad y la presencia se resumen solo con valores observados. Las sesiones con tareas y sin cuestionario se informan; no se rellenan.

## Ejecución

Desde la carpeta de la sesión:

```
python docs/evaluacion/usabilidad.py RUTA/CARPETA_SESION
```

También admite las dos rutas:

```
python docs/evaluacion/usabilidad.py RUTA/tareas.csv RUTA/cuestionario.csv
```

Si la validación falla, el proceso termina con código 1 y no escribe resúmenes. Si termina bien, deja junto a los CSV:

- `tareas.resumen.csv`: recuentos por estado, éxito sin ayuda, denominador, tasa, comodidad, errores y pistas
- `cuestionario.sesiones.csv`: SUS y presencia por sesión
- `cuestionario.resumen.csv`: n, media y mediana de SUS; n y mediana de presencia; cuestionarios incompletos
- `incidencias.csv`: observaciones, comentarios, exclusiones técnicas y SUS incompletos

No ejecutar el análisis sobre las plantillas vacías de `docs/evaluacion` si no se quieren esos ficheros de resumen en la carpeta del repositorio.

## Pruebas sintéticas

```
python docs/evaluacion/test_usabilidad.py -v
```

Las pruebas no usan datos de participantes. Cubren la fórmula SUS, cuestionarios incompletos, éxito por tarea, exclusión de fallos técnicos, comodidad, presencia, plantillas vacías, destinos, coherencia de pistas, punto decimal y rechazo de CSV inválidos.

## Resultado de las pruebas

Ejecutado el 18 de diciembre de 2026 con Python 3.11.0:

```
python docs/evaluacion/test_usabilidad.py -v
Ran 31 tests in 0.120s
OK
```

Las 31 pruebas sintéticas pasaron. Eso acredita el análisis con entradas inventadas para comprobar reglas. No acredita el piloto en dispositivo ni con participantes.
