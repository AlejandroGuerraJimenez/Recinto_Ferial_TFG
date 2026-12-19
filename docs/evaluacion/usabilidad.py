"""Valida y resume el piloto de usabilidad a partir de tareas.csv y cuestionario.csv.

Uso:
    python usabilidad.py CARPETA
    python usabilidad.py tareas.csv cuestionario.csv

No inventa observaciones. Los cuestionarios SUS incompletos quedan sin puntuación.
El aprendizaje se evalúa aparte y no entra en este resumen.
"""

from __future__ import annotations

import csv
import math
import sys
import unicodedata
from collections import Counter, defaultdict
from pathlib import Path
from statistics import mean, median

TAREAS = ("T1", "T2", "T3", "T4", "T5", "T6")
ESTADOS = (
    "libre",
    "con_ayuda",
    "abandono",
    "incompleta",
    "fallo_tecnico",
    "no_realizada",
)
ESTADOS_INTENTO = ("libre", "con_ayuda", "abandono", "incompleta")
COLUMNAS_TAREAS = (
    "sesion",
    "tarea",
    "destino",
    "estado",
    "activo_s",
    "carga_s",
    "errores",
    "pistas",
    "comodidad",
    "observaciones",
)
COLUMNAS_CUESTIONARIO = (
    "sesion",
    "sus1",
    "sus2",
    "sus3",
    "sus4",
    "sus5",
    "sus6",
    "sus7",
    "sus8",
    "sus9",
    "sus10",
    "sus_total",
    "presencia",
    "comentarios",
)
DESTINOS_T2 = {"rio", "sidney", "sydney"}
DESTINO_T5 = "londres"


class ErrorValidacion(ValueError):
    """Errores de validación acumulados; no se escribe ningún resumen."""


def _normalizar(texto):
    descompuesto = unicodedata.normalize("NFD", texto.strip().casefold())
    return "".join(c for c in descompuesto if unicodedata.category(c) != "Mn")


def _vacio(valor):
    return valor is None or str(valor).strip() == ""


def _texto(fila, clave):
    return (fila.get(clave) or "").strip()


def _leer_csv(ruta, columnas):
    ruta = Path(ruta)
    if not ruta.is_file():
        raise ErrorValidacion(f"No se encuentra {ruta}")
    with ruta.open(encoding="utf-8-sig", newline="") as archivo:
        lector = csv.reader(archivo)
        try:
            cabecera = next(lector)
        except StopIteration:
            raise ErrorValidacion(f"{ruta.name} no tiene cabecera") from None
        cabecera = [c.strip() for c in cabecera]
        faltan = [c for c in columnas if c not in cabecera]
        if faltan:
            raise ErrorValidacion(
                f"{ruta.name} no contiene las columnas: {', '.join(faltan)}"
            )
        filas = []
        errores = []
        for numero, valores in enumerate(lector, 2):
            if all(_vacio(v) for v in valores):
                continue
            if len(valores) != len(cabecera):
                errores.append(
                    f"Fila {numero}: se esperaban {len(cabecera)} columnas y hay {len(valores)}"
                )
                continue
            fila = {cabecera[i]: valores[i].strip() for i in range(len(cabecera))}
            filas.append((numero, {c: _texto(fila, c) for c in columnas}))
        if errores:
            raise ErrorValidacion("\n".join(errores))
        return filas


def _entero(valor, minimo, maximo, etiqueta, numero, errores):
    if _vacio(valor):
        return None
    try:
        if any(c in valor for c in ".,"):
            raise ValueError
        n = int(valor)
    except ValueError:
        errores.append(f"Fila {numero}: {etiqueta} debe ser un entero")
        return None
    if n < minimo or (maximo is not None and n > maximo):
        rango = f"{minimo}-{maximo}" if maximo is not None else f">= {minimo}"
        errores.append(f"Fila {numero}: {etiqueta} fuera de rango ({rango})")
        return None
    return n


def _real_no_negativo(valor, etiqueta, numero, errores):
    if _vacio(valor):
        return None
    if "," in valor:
        errores.append(f"Fila {numero}: {etiqueta} debe usar punto decimal")
        return None
    try:
        n = float(valor)
    except ValueError:
        errores.append(f"Fila {numero}: {etiqueta} no es numérico")
        return None
    if not math.isfinite(n) or n < 0:
        errores.append(f"Fila {numero}: {etiqueta} debe ser un número finito >= 0")
        return None
    return n


def puntuar_sus(items):
    """Puntúa un SUS completo. Devuelve None si falta algún ítem."""
    if items is None or len(items) != 10 or any(v is None for v in items):
        return None
    suma = 0
    for indice, valor in enumerate(items, 1):
        suma += (valor - 1) if indice % 2 else (5 - valor)
    return suma * 2.5


def _destino_valido(tarea, destino):
    clave = _normalizar(destino)
    if tarea == "T2":
        return clave in DESTINOS_T2
    if tarea == "T5":
        return clave == DESTINO_T5
    return True


def validar_tareas(ruta):
    errores = []
    registros = []
    vistas = set()
    sesiones = defaultdict(set)

    for numero, fila in _leer_csv(ruta, COLUMNAS_TAREAS):
        sesion = fila["sesion"]
        tarea = fila["tarea"]
        estado = fila["estado"]
        if not sesion:
            errores.append(f"Fila {numero}: sesión vacía")
        if tarea not in TAREAS:
            errores.append(f"Fila {numero}: tarea desconocida ({tarea or 'vacía'})")
        if estado not in ESTADOS:
            errores.append(f"Fila {numero}: estado desconocido ({estado or 'vacío'})")

        clave = (sesion, tarea)
        if sesion and tarea in TAREAS:
            if clave in vistas:
                errores.append(f"Fila {numero}: tarea duplicada {sesion}/{tarea}")
            vistas.add(clave)
            sesiones[sesion].add(tarea)

        if tarea in ("T2", "T5") and not _destino_valido(tarea, fila["destino"]):
            esperado = "Río o Sídney" if tarea == "T2" else "Londres"
            errores.append(
                f"Fila {numero}: destino de {tarea} debe ser {esperado}"
            )

        activo = _real_no_negativo(fila["activo_s"], "activo_s", numero, errores)
        carga = _real_no_negativo(fila["carga_s"], "carga_s", numero, errores)
        n_errores = _entero(fila["errores"], 0, None, "errores", numero, errores)
        pistas = _entero(fila["pistas"], 0, None, "pistas", numero, errores)
        comodidad = _entero(fila["comodidad"], 1, 5, "comodidad", numero, errores)

        if estado == "no_realizada":
            if any(
                not _vacio(fila[c])
                for c in ("activo_s", "carga_s", "errores", "pistas", "comodidad")
            ):
                errores.append(
                    f"Fila {numero}: no_realizada no admite tiempos, errores, pistas ni comodidad"
                )
        if estado == "libre" and pistas not in (None, 0):
            errores.append(f"Fila {numero}: libre no admite pistas")
        if estado == "con_ayuda" and (pistas is None or pistas < 1):
            errores.append(f"Fila {numero}: con_ayuda requiere al menos una pista")

        registros.append(
            {
                "fila": numero,
                "sesion": sesion,
                "tarea": tarea,
                "destino": fila["destino"],
                "estado": estado,
                "activo_s": activo,
                "carga_s": carga,
                "errores": n_errores,
                "pistas": pistas,
                "comodidad": comodidad,
                "observaciones": fila["observaciones"],
            }
        )

    for sesion, presentes in sesiones.items():
        faltan = [t for t in TAREAS if t not in presentes]
        if faltan:
            errores.append(
                f"Sesión {sesion}: faltan tareas {', '.join(faltan)}; "
                "marcar pendientes como no_realizada"
            )

    if errores:
        raise ErrorValidacion("\n".join(errores))
    return registros


def validar_cuestionario(ruta, sesiones_tareas):
    errores = []
    registros = []
    vistas = set()

    for numero, fila in _leer_csv(ruta, COLUMNAS_CUESTIONARIO):
        sesion = fila["sesion"]
        if not sesion:
            errores.append(f"Fila {numero}: sesión vacía")
        elif sesion in vistas:
            errores.append(f"Fila {numero}: cuestionario duplicado para {sesion}")
        vistas.add(sesion)
        if sesion and sesion not in sesiones_tareas:
            errores.append(
                f"Fila {numero}: cuestionario de {sesion} sin filas en tareas.csv"
            )

        items = [
            _entero(fila[f"sus{i}"], 1, 5, f"sus{i}", numero, errores)
            for i in range(1, 11)
        ]
        # Distinguir ítem ausente de ítem inválido: si el texto no está vacío
        # y el entero falló, ya hay error; si está vacío, items[i] es None.
        presencia = _entero(fila["presencia"], 1, 5, "presencia", numero, errores)
        sus = puntuar_sus(items)
        if not _vacio(fila["sus_total"]):
            if "," in fila["sus_total"]:
                errores.append(f"Fila {numero}: sus_total debe usar punto decimal")
            else:
                try:
                    declarado = float(fila["sus_total"])
                except ValueError:
                    errores.append(f"Fila {numero}: sus_total no es numérico")
                    declarado = None
                if declarado is not None:
                    if sus is None:
                        errores.append(
                            f"Fila {numero}: cuestionario incompleto no admite sus_total"
                        )
                    elif not math.isfinite(declarado) or abs(declarado - sus) > 1e-9:
                        errores.append(
                            f"Fila {numero}: sus_total no coincide con la puntuación SUS"
                        )

        registros.append(
            {
                "fila": numero,
                "sesion": sesion,
                "items": items,
                "sus": sus,
                "presencia": presencia,
                "comentarios": fila["comentarios"],
                "completo": sus is not None,
            }
        )

    if errores:
        raise ErrorValidacion("\n".join(errores))
    return registros


def _mediana(valores):
    return median(valores) if valores else None


def _media(valores):
    return round(mean(valores), 2) if valores else None


def resumir_tareas(registros):
    por_tarea = {tarea: [] for tarea in TAREAS}
    for registro in registros:
        if registro["tarea"] in por_tarea:
            por_tarea[registro["tarea"]].append(registro)

    resumen = []
    for tarea in TAREAS:
        filas = por_tarea[tarea]
        conteo = Counter(f["estado"] for f in filas)
        denominador = sum(conteo[e] for e in ESTADOS_INTENTO)
        exito = conteo["libre"]
        comodidades = [f["comodidad"] for f in filas if f["comodidad"] is not None]
        resumen.append(
            {
                "tarea": tarea,
                "n_sesiones": len(filas),
                "libre": conteo["libre"],
                "con_ayuda": conteo["con_ayuda"],
                "abandono": conteo["abandono"],
                "incompleta": conteo["incompleta"],
                "fallo_tecnico": conteo["fallo_tecnico"],
                "no_realizada": conteo["no_realizada"],
                "exito_sin_ayuda": exito,
                "denominador": denominador,
                "tasa_exito": round(exito / denominador, 3) if denominador else None,
                "comodidad_n": len(comodidades),
                "comodidad_mediana": _mediana(comodidades),
                "errores": sum(f["errores"] or 0 for f in filas),
                "pistas": sum(f["pistas"] or 0 for f in filas),
                "exclusiones_tecnicas": conteo["fallo_tecnico"],
            }
        )
    return resumen


def resumir_cuestionario(registros):
    sesiones = []
    for registro in registros:
        sesiones.append(
            {
                "sesion": registro["sesion"],
                "sus": registro["sus"],
                "presencia": registro["presencia"],
                "completo": registro["completo"],
                "comentarios": registro["comentarios"],
            }
        )
    puntuaciones = [s["sus"] for s in sesiones if s["sus"] is not None]
    presencias = [s["presencia"] for s in sesiones if s["presencia"] is not None]
    agregado = {
        "n_cuestionarios": len(sesiones),
        "n_sus": len(puntuaciones),
        "sus_media": _media(puntuaciones),
        "sus_mediana": _mediana(puntuaciones),
        "n_presencia": len(presencias),
        "presencia_mediana": _mediana(presencias),
        "cuestionarios_incompletos": sum(1 for s in sesiones if not s["completo"]),
    }
    return sesiones, agregado


def incidencias(tareas, cuestionarios):
    filas = []
    for registro in tareas:
        if registro["observaciones"]:
            filas.append(
                {
                    "origen": "tareas",
                    "sesion": registro["sesion"],
                    "tarea": registro["tarea"],
                    "estado": registro["estado"],
                    "texto": registro["observaciones"],
                }
            )
        if registro["estado"] == "fallo_tecnico":
            filas.append(
                {
                    "origen": "exclusion",
                    "sesion": registro["sesion"],
                    "tarea": registro["tarea"],
                    "estado": registro["estado"],
                    "texto": "excluida del cálculo de éxito",
                }
            )
    for registro in cuestionarios:
        if registro["comentarios"]:
            filas.append(
                {
                    "origen": "cuestionario",
                    "sesion": registro["sesion"],
                    "tarea": "",
                    "estado": "",
                    "texto": registro["comentarios"],
                }
            )
        if not registro["completo"]:
            filas.append(
                {
                    "origen": "exclusion",
                    "sesion": registro["sesion"],
                    "tarea": "",
                    "estado": "",
                    "texto": "SUS incompleto; sin puntuación",
                }
            )
    return filas


def _celda(valor):
    if valor is None:
        return ""
    if isinstance(valor, bool):
        return "si" if valor else "no"
    return valor


def _escribir_csv(ruta, columnas, filas):
    with Path(ruta).open("w", newline="", encoding="utf-8-sig") as salida:
        writer = csv.DictWriter(salida, fieldnames=columnas)
        writer.writeheader()
        for fila in filas:
            writer.writerow({c: _celda(fila.get(c)) for c in columnas})


def resolver_rutas(argumentos):
    if len(argumentos) == 1:
        base = Path(argumentos[0])
        if base.is_dir():
            return base / "tareas.csv", base / "cuestionario.csv", base
        if base.name == "tareas.csv":
            return base, base.with_name("cuestionario.csv"), base.parent
        raise ErrorValidacion("Indicar una carpeta o la ruta de tareas.csv")
    if len(argumentos) == 2:
        tareas = Path(argumentos[0])
        cuestionario = Path(argumentos[1])
        return tareas, cuestionario, tareas.parent
    raise ErrorValidacion(
        "Uso: python usabilidad.py CARPETA | python usabilidad.py tareas.csv cuestionario.csv"
    )


def analizar(ruta_tareas, ruta_cuestionario, carpeta_salida=None):
    tareas = validar_tareas(ruta_tareas)
    sesiones = {r["sesion"] for r in tareas}
    cuestionarios = validar_cuestionario(ruta_cuestionario, sesiones)
    resumen_tareas = resumir_tareas(tareas)
    sesiones_sus, agregado = resumir_cuestionario(cuestionarios)
    lista_incidencias = incidencias(tareas, cuestionarios)

    resultado = {
        "tareas": resumen_tareas,
        "cuestionarios": sesiones_sus,
        "agregado": agregado,
        "incidencias": lista_incidencias,
        "sesiones_sin_cuestionario": sorted(
            sesiones - {c["sesion"] for c in cuestionarios}
        ),
    }

    if carpeta_salida is not None:
        carpeta = Path(carpeta_salida)
        _escribir_csv(
            carpeta / "tareas.resumen.csv",
            [
                "tarea",
                "n_sesiones",
                "libre",
                "con_ayuda",
                "abandono",
                "incompleta",
                "fallo_tecnico",
                "no_realizada",
                "exito_sin_ayuda",
                "denominador",
                "tasa_exito",
                "comodidad_n",
                "comodidad_mediana",
                "errores",
                "pistas",
                "exclusiones_tecnicas",
            ],
            resumen_tareas,
        )
        _escribir_csv(
            carpeta / "cuestionario.sesiones.csv",
            ["sesion", "sus", "presencia", "completo", "comentarios"],
            sesiones_sus,
        )
        _escribir_csv(
            carpeta / "cuestionario.resumen.csv",
            [
                "n_cuestionarios",
                "n_sus",
                "sus_media",
                "sus_mediana",
                "n_presencia",
                "presencia_mediana",
                "cuestionarios_incompletos",
            ],
            [agregado],
        )
        _escribir_csv(
            carpeta / "incidencias.csv",
            ["origen", "sesion", "tarea", "estado", "texto"],
            lista_incidencias,
        )
    return resultado


def _imprimir(resultado):
    print("Éxito sin ayuda por tarea")
    for fila in resultado["tareas"]:
        tasa = "" if fila["tasa_exito"] is None else fila["tasa_exito"]
        print(
            f"  {fila['tarea']}: {fila['exito_sin_ayuda']}/{fila['denominador']}"
            f"  tasa={tasa}  fallo_tecnico={fila['fallo_tecnico']}"
            f"  no_realizada={fila['no_realizada']}"
            f"  comodidad_n={fila['comodidad_n']}"
            f"  comodidad_mediana={_celda(fila['comodidad_mediana'])}"
        )
    agg = resultado["agregado"]
    print(
        "SUS: n={n_sus} media={sus_media} mediana={sus_mediana} "
        "incompletos={cuestionarios_incompletos}".format(
            n_sus=agg["n_sus"],
            sus_media=_celda(agg["sus_media"]),
            sus_mediana=_celda(agg["sus_mediana"]),
            cuestionarios_incompletos=agg["cuestionarios_incompletos"],
        )
    )
    print(
        "Presencia: n={n_presencia} mediana={presencia_mediana}".format(
            n_presencia=agg["n_presencia"],
            presencia_mediana=_celda(agg["presencia_mediana"]),
        )
    )
    if resultado["sesiones_sin_cuestionario"]:
        print(
            "Sesiones sin cuestionario: "
            + ", ".join(resultado["sesiones_sin_cuestionario"])
        )
    print(f"Incidencias y exclusiones: {len(resultado['incidencias'])}")


def main(argv=None):
    argv = sys.argv[1:] if argv is None else argv
    try:
        ruta_tareas, ruta_cuestionario, carpeta = resolver_rutas(argv)
        resultado = analizar(ruta_tareas, ruta_cuestionario, carpeta)
    except ErrorValidacion as error:
        print(error, file=sys.stderr)
        return 1
    _imprimir(resultado)
    print(f"Resúmenes escritos en {carpeta}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
