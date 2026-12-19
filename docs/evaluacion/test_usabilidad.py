"""Pruebas sintéticas del análisis de usabilidad. No usan datos de participantes."""

import csv
import io
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import usabilidad


CABECERA_TAREAS = (
    "sesion,tarea,destino,estado,activo_s,carga_s,errores,pistas,comodidad,observaciones"
)
CABECERA_CUEST = (
    "sesion,sus1,sus2,sus3,sus4,sus5,sus6,sus7,sus8,sus9,sus10,sus_total,presencia,comentarios"
)


def _fila_tarea(
    sesion="P01",
    tarea="T1",
    destino="",
    estado="libre",
    activo_s="12.5",
    carga_s="3.0",
    errores="0",
    pistas="0",
    comodidad="4",
    observaciones="",
):
    return (
        f"{sesion},{tarea},{destino},{estado},{activo_s},{carga_s},"
        f"{errores},{pistas},{comodidad},{observaciones}"
    )


def _sesion_completa(sesion="P01", estados=None, extras=None):
    estados = estados or {t: "libre" for t in usabilidad.TAREAS}
    extras = extras or {}
    destinos = {"T2": "Río", "T5": "Londres"}
    filas = [CABECERA_TAREAS]
    for tarea in usabilidad.TAREAS:
        estado = estados[tarea]
        extra = extras.get(tarea, {})
        if estado == "no_realizada":
            filas.append(
                _fila_tarea(
                    sesion=sesion,
                    tarea=tarea,
                    destino=destinos.get(tarea, extra.get("destino", "")),
                    estado=estado,
                    activo_s="",
                    carga_s="",
                    errores="",
                    pistas="",
                    comodidad="",
                    observaciones=extra.get("observaciones", ""),
                )
            )
        else:
            pistas = extra.get("pistas", "1" if estado == "con_ayuda" else "0")
            filas.append(
                _fila_tarea(
                    sesion=sesion,
                    tarea=tarea,
                    destino=extra.get("destino", destinos.get(tarea, "")),
                    estado=estado,
                    activo_s=extra.get("activo_s", "10.0"),
                    carga_s=extra.get("carga_s", "2.0"),
                    errores=extra.get("errores", "0"),
                    pistas=pistas,
                    comodidad=extra.get("comodidad", "4"),
                    observaciones=extra.get("observaciones", ""),
                )
            )
    return "\n".join(filas) + "\n"


def _cuestionario(
    sesion="P01",
    items=None,
    sus_total="",
    presencia="4",
    comentarios="",
):
    items = items if items is not None else ["5", "1", "5", "1", "5", "1", "5", "1", "5", "1"]
    return (
        CABECERA_CUEST
        + "\n"
        + ",".join([sesion, *items, sus_total, presencia, comentarios])
        + "\n"
    )


class BaseTemporal(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.carpeta = Path(self._tmp.name)

    def tearDown(self):
        self._tmp.cleanup()

    def escribir(self, nombre, contenido):
        ruta = self.carpeta / nombre
        ruta.write_text(contenido, encoding="utf-8")
        return ruta

    def analizar(self, tareas, cuestionario):
        ruta_t = self.escribir("tareas.csv", tareas)
        ruta_c = self.escribir("cuestionario.csv", cuestionario)
        return usabilidad.analizar(ruta_t, ruta_c, self.carpeta)


class PruebasSus(unittest.TestCase):
    def test_mejor_puntuacion(self):
        self.assertEqual(usabilidad.puntuar_sus([5, 1, 5, 1, 5, 1, 5, 1, 5, 1]), 100)

    def test_peor_puntuacion(self):
        self.assertEqual(usabilidad.puntuar_sus([1, 5, 1, 5, 1, 5, 1, 5, 1, 5]), 0)

    def test_ejemplo_conocido(self):
        # Impares: 4-1=3; pares: 5-2=3; suma 30; 30*2.5=75.
        self.assertEqual(usabilidad.puntuar_sus([4, 2, 4, 2, 4, 2, 4, 2, 4, 2]), 75)

    def test_todo_cinco_y_todo_uno_dan_50(self):
        self.assertEqual(usabilidad.puntuar_sus([5] * 10), 50)
        self.assertEqual(usabilidad.puntuar_sus([1] * 10), 50)

    def test_incompleto_sin_puntuacion(self):
        items = [5, 1, 5, 1, 5, 1, 5, 1, 5, None]
        self.assertIsNone(usabilidad.puntuar_sus(items))


class PruebasAnalisis(BaseTemporal):
    def test_plantillas_vacias_no_inventan_observaciones(self):
        resultado = self.analizar(CABECERA_TAREAS + "\n", CABECERA_CUEST + "\n")
        for fila in resultado["tareas"]:
            self.assertEqual(fila["n_sesiones"], 0)
            self.assertEqual(fila["exito_sin_ayuda"], 0)
            self.assertEqual(fila["denominador"], 0)
            self.assertIsNone(fila["tasa_exito"])
            self.assertEqual(fila["comodidad_n"], 0)
            self.assertIsNone(fila["comodidad_mediana"])
        self.assertEqual(resultado["agregado"]["n_sus"], 0)
        self.assertIsNone(resultado["agregado"]["sus_media"])
        self.assertEqual(resultado["agregado"]["n_presencia"], 0)
        self.assertEqual(resultado["incidencias"], [])

    def test_exito_sin_ayuda_excluye_fallo_tecnico_y_no_realizada(self):
        estados_a = {
            "T1": "libre",
            "T2": "con_ayuda",
            "T3": "abandono",
            "T4": "incompleta",
            "T5": "fallo_tecnico",
            "T6": "no_realizada",
        }
        estados_b = {t: "libre" for t in usabilidad.TAREAS}
        tareas = _sesion_completa("P01", estados_a) + _sesion_completa("P02", estados_b).split("\n", 1)[1]
        cuestionario = (
            _cuestionario("P01")
            + _cuestionario("P02").split("\n", 1)[1]
        )
        resultado = self.analizar(tareas, cuestionario)
        por_tarea = {f["tarea"]: f for f in resultado["tareas"]}

        self.assertEqual(por_tarea["T1"]["exito_sin_ayuda"], 2)
        self.assertEqual(por_tarea["T1"]["denominador"], 2)
        self.assertEqual(por_tarea["T1"]["tasa_exito"], 1.0)

        self.assertEqual(por_tarea["T2"]["libre"], 1)
        self.assertEqual(por_tarea["T2"]["con_ayuda"], 1)
        self.assertEqual(por_tarea["T2"]["exito_sin_ayuda"], 1)
        self.assertEqual(por_tarea["T2"]["denominador"], 2)
        self.assertEqual(por_tarea["T2"]["tasa_exito"], 0.5)

        self.assertEqual(por_tarea["T5"]["fallo_tecnico"], 1)
        self.assertEqual(por_tarea["T5"]["exito_sin_ayuda"], 1)
        self.assertEqual(por_tarea["T5"]["denominador"], 1)
        self.assertEqual(por_tarea["T5"]["exclusiones_tecnicas"], 1)

        self.assertEqual(por_tarea["T6"]["no_realizada"], 1)
        self.assertEqual(por_tarea["T6"]["denominador"], 1)
        self.assertEqual(por_tarea["T6"]["exito_sin_ayuda"], 1)

        self.assertEqual(por_tarea["T3"]["abandono"], 1)
        self.assertEqual(por_tarea["T3"]["denominador"], 2)
        self.assertEqual(por_tarea["T4"]["incompleta"], 1)
        self.assertEqual(por_tarea["T4"]["denominador"], 2)

    def test_comodidad_y_presencia_ignoran_vacios(self):
        extras = {"T1": {"comodidad": "5"}, "T2": {"comodidad": "3"}}
        tareas = _sesion_completa("P01", extras=extras)
        # Segunda sesión: T1 sin comodidad observada.
        extras_b = {"T1": {"comodidad": ""}, "T2": {"comodidad": "1"}}
        tareas += _sesion_completa("P02", extras=extras_b).split("\n", 1)[1]
        cuestionario = _cuestionario("P01", presencia="5") + _cuestionario(
            "P02", presencia=""
        ).split("\n", 1)[1]
        resultado = self.analizar(tareas, cuestionario)
        por_tarea = {f["tarea"]: f for f in resultado["tareas"]}
        self.assertEqual(por_tarea["T1"]["comodidad_n"], 1)
        self.assertEqual(por_tarea["T1"]["comodidad_mediana"], 5)
        self.assertEqual(por_tarea["T2"]["comodidad_n"], 2)
        self.assertEqual(por_tarea["T2"]["comodidad_mediana"], 2)
        self.assertEqual(resultado["agregado"]["n_presencia"], 1)
        self.assertEqual(resultado["agregado"]["presencia_mediana"], 5)

    def test_sus_completo_e_incompleto(self):
        tareas = _sesion_completa("P01") + _sesion_completa("P02").split("\n", 1)[1]
        items_incompletos = ["4", "2", "4", "2", "4", "2", "4", "2", "4", ""]
        cuestionario = _cuestionario("P01", sus_total="100", presencia="3") + (
            _cuestionario("P02", items=items_incompletos, presencia="2").split("\n", 1)[1]
        )
        resultado = self.analizar(tareas, cuestionario)
        por_sesion = {c["sesion"]: c for c in resultado["cuestionarios"]}
        self.assertEqual(por_sesion["P01"]["sus"], 100)
        self.assertIsNone(por_sesion["P02"]["sus"])
        self.assertEqual(resultado["agregado"]["n_sus"], 1)
        self.assertEqual(resultado["agregado"]["sus_media"], 100)
        self.assertEqual(resultado["agregado"]["cuestionarios_incompletos"], 1)
        textos = [i["texto"] for i in resultado["incidencias"]]
        self.assertIn("SUS incompleto; sin puntuación", textos)

    def test_registra_observaciones_sin_rellenarlas(self):
        extras = {"T3": {"observaciones": "pidio repetir la consigna"}}
        resultado = self.analizar(
            _sesion_completa(extras=extras),
            _cuestionario(comentarios="el mapa costaba de leer"),
        )
        textos = {(i["origen"], i["texto"]) for i in resultado["incidencias"]}
        self.assertIn(("tareas", "pidio repetir la consigna"), textos)
        self.assertIn(("cuestionario", "el mapa costaba de leer"), textos)

    def test_escribe_resumenes_junto_a_la_captura(self):
        self.analizar(_sesion_completa(), _cuestionario())
        for nombre in (
            "tareas.resumen.csv",
            "cuestionario.sesiones.csv",
            "cuestionario.resumen.csv",
            "incidencias.csv",
        ):
            self.assertTrue((self.carpeta / nombre).is_file(), nombre)
        with (self.carpeta / "tareas.resumen.csv").open(encoding="utf-8-sig") as archivo:
            filas = list(csv.DictReader(archivo))
        self.assertEqual([f["tarea"] for f in filas], list(usabilidad.TAREAS))
        self.assertEqual(filas[0]["exito_sin_ayuda"], "1")
        self.assertEqual(filas[0]["denominador"], "1")

    def test_sesion_sin_cuestionario_se_informa(self):
        resultado = self.analizar(_sesion_completa("P01"), CABECERA_CUEST + "\n")
        self.assertEqual(resultado["sesiones_sin_cuestionario"], ["P01"])
        self.assertEqual(resultado["agregado"]["n_cuestionarios"], 0)

    def test_acepta_sidney_y_sydney_en_t2(self):
        for destino in ("Sídney", "Sidney", "Sydney", "Rio"):
            extras = {"T2": {"destino": destino}}
            self.analizar(_sesion_completa(extras=extras), _cuestionario())


class PruebasValidacion(BaseTemporal):
    def test_estado_desconocido(self):
        tareas = _sesion_completa(estados={**{t: "libre" for t in usabilidad.TAREAS}, "T1": "ok"})
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(tareas, _cuestionario())
        self.assertIn("estado desconocido", str(ctx.exception))

    def test_tarea_duplicada(self):
        tareas = _sesion_completa() + _fila_tarea(tarea="T1") + "\n"
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(tareas, _cuestionario())
        self.assertIn("duplicada", str(ctx.exception))

    def test_faltan_tareas(self):
        tareas = CABECERA_TAREAS + "\n" + _fila_tarea() + "\n"
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(tareas, _cuestionario())
        self.assertIn("faltan tareas", str(ctx.exception))

    def test_libre_con_pistas(self):
        extras = {"T1": {"pistas": "1"}}
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(extras=extras), _cuestionario())
        self.assertIn("libre no admite pistas", str(ctx.exception))

    def test_con_ayuda_sin_pistas(self):
        estados = {t: "libre" for t in usabilidad.TAREAS}
        estados["T4"] = "con_ayuda"
        extras = {"T4": {"pistas": "0"}}
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(estados=estados, extras=extras), _cuestionario())
        self.assertIn("con_ayuda requiere", str(ctx.exception))

    def test_sus_fuera_de_rango(self):
        items = ["5", "1", "5", "1", "5", "1", "5", "1", "5", "6"]
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(), _cuestionario(items=items))
        self.assertIn("sus10", str(ctx.exception))

    def test_sus_total_no_coincide(self):
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(), _cuestionario(sus_total="90"))
        self.assertIn("sus_total no coincide", str(ctx.exception))

    def test_incompleto_con_sus_total(self):
        items = ["4", "2", "4", "2", "4", "2", "4", "2", "4", ""]
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(), _cuestionario(items=items, sus_total="75"))
        self.assertIn("incompleto no admite sus_total", str(ctx.exception))

    def test_coma_decimal_rechazada(self):
        extras = {"T1": {"activo_s": '"12,5"'}}
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(extras=extras), _cuestionario())
        self.assertIn("punto decimal", str(ctx.exception))

    def test_coma_sin_comillas_desalinea_columnas(self):
        extras = {"T1": {"activo_s": "12,5"}}
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(extras=extras), _cuestionario())
        self.assertIn("columnas", str(ctx.exception))

    def test_comodidad_fuera_de_rango(self):
        extras = {"T1": {"comodidad": "0"}}
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(extras=extras), _cuestionario())
        self.assertIn("comodidad", str(ctx.exception))

    def test_destino_t2_incorrecto(self):
        extras = {"T2": {"destino": "Londres"}}
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa(extras=extras), _cuestionario())
        self.assertIn("destino de T2", str(ctx.exception))

    def test_cuestionario_sin_tareas(self):
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar(_sesion_completa("P01"), _cuestionario("P99"))
        self.assertIn("sin filas en tareas.csv", str(ctx.exception))

    def test_no_realizada_con_datos(self):
        estados = {t: "libre" for t in usabilidad.TAREAS}
        estados["T6"] = "no_realizada"
        tareas = _sesion_completa(estados=estados)
        # Sustituir la fila T6 ya vacía por una con tiempo inventado.
        lineas = tareas.strip().splitlines()
        lineas[-1] = _fila_tarea(
            tarea="T6", estado="no_realizada", activo_s="8.0", carga_s="", errores="", pistas="", comodidad=""
        )
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar("\n".join(lineas) + "\n", _cuestionario())
        self.assertIn("no_realizada no admite", str(ctx.exception))

    def test_cabecera_incompleta(self):
        with self.assertRaises(usabilidad.ErrorValidacion) as ctx:
            self.analizar("sesion,tarea\nP01,T1\n", _cuestionario())
        self.assertIn("no contiene las columnas", str(ctx.exception))

    def test_validacion_no_escribe_resumen(self):
        with self.assertRaises(usabilidad.ErrorValidacion):
            self.analizar("sesion,tarea\n", _cuestionario())
        self.assertFalse((self.carpeta / "tareas.resumen.csv").exists())


class PruebasCli(BaseTemporal):
    def test_cli_carpeta(self):
        self.escribir("tareas.csv", _sesion_completa())
        self.escribir("cuestionario.csv", _cuestionario())
        captura = io.StringIO()
        stdout = sys.stdout
        try:
            sys.stdout = captura
            codigo = usabilidad.main([str(self.carpeta)])
        finally:
            sys.stdout = stdout
        self.assertEqual(codigo, 0)
        self.assertIn("T1: 1/1", captura.getvalue())
        self.assertTrue((self.carpeta / "cuestionario.resumen.csv").is_file())

    def test_cli_error_devuelve_1(self):
        self.escribir("tareas.csv", "sesion,tarea\n")
        self.escribir("cuestionario.csv", CABECERA_CUEST + "\n")
        stderr = sys.stderr
        captura = io.StringIO()
        try:
            sys.stderr = captura
            codigo = usabilidad.main([str(self.carpeta)])
        finally:
            sys.stderr = stderr
        self.assertEqual(codigo, 1)


if __name__ == "__main__":
    unittest.main()
