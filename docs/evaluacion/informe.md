# Informe del Plan 2 · Evaluación de la feria en Quest 3

**Dictamen del 18 de diciembre de 2026.** El software de captura y análisis está preparado para un piloto técnico. Todavía no hay resultados empíricos que permitan afirmar que la feria cumple el presupuesto de fotograma o que es fácil de usar.

## Desarrollo y verificación

Codex definió los [criterios](requisitos.md), instrumentó la ruta compartida de las cinco atracciones y preparó el [protocolo](protocolo.md). Grok Build implementó el [análisis de usabilidad](usabilidad.md) y sus pruebas. Codex ejecutó la batería conjunta.

| Evidencia | Resultado | Alcance |
|---|---|---|
| Compilación C# de Fairground.View con Roslyn de Unity 6000.6.2f1 | 4 de 4 | Editor y Player con y sin FERIA_EVALUACION. La caché Player estaba obsoleta. Se sustituyeron su lista de fuentes y referencias internas por las actuales del Editor para esta comprobación temporal |
| Rendimiento | 5 pruebas superadas | FPS, mediana, p95, visitas, datos ausentes e inválidos, gráfico y transiciones |
| Usabilidad | 31 pruebas superadas | SUS, éxito, exclusiones, comodidad, presencia y validación de entradas |
| Dispositivo | ADB sin dispositivos | Sin APK nuevo, ejecución XR ni capturas reales |
| Participantes | Sin sesiones | Sin estimaciones de SUS, aprendizaje ni éxito observado |

Repetir las pruebas desde la raíz con python -B -m unittest discover -s docs/evaluacion. Las 36 pruebas usan datos sintéticos. No se ejecutó PlayMode ni una compilación completa de Android.

## Decisiones para el piloto

1. Validar primero un circuito corto de Río y Londres. Comprobar que hay Hz, cobertura de CPU y GPU, eventos emparejados y archivos recuperables tras pausar. Si falta un contador, documentar la ausencia y contrastar con una captura externa.
2. Verificar los tiempos con observación. La carga técnica puede finalizar antes de que la ciudad sea reconocible. El indicador de memoria de Unity tampoco representa toda la aplicación.
3. Tras estabilizar la versión, hacer tres circuitos completos por configuración, diez visitas por circuito. Comparar por ciudad y fase sin agrupar revisitas con primeras visitas. Revisar picos, deriva de memoria y sobrecoste del registrador.
4. Acordar muestra, consentimiento y versión SUS con el tutor. Usar la [hoja del piloto](participantes.md). Separar los datos del piloto de los definitivos. No incluir identificadores ni respuestas privadas en Git.

El símbolo de captura queda desactivado por defecto. Los siete archivos que ya tenían cambios de boxeo y pruebas quedaron fuera de esta intervención.
