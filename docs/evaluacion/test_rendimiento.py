import csv
import tempfile
import unittest
from pathlib import Path
from analizar import analizar, memoria


class Rendimiento(unittest.TestCase):
    def setUp(self):
        carpeta = tempfile.TemporaryDirectory()
        self.addCleanup(carpeta.cleanup)
        self.ruta = Path(carpeta.name) / "frames.csv"

    def resumen(self, datos):
        cabecera = Path(__file__).with_name("frames.csv").read_text().splitlines()[0]
        self.ruta.write_text(cabecera + "\n" + datos)
        analizar(self.ruta)
        with self.ruta.with_suffix(".resumen.csv").open(encoding="utf-8-sig") as f:
            return list(csv.DictReader(f))

    def test_medidas(self):
        a,b,c = self.resumen("A,1,X,1,juego,90,10,5,4\nA,1,X,1,juego,90,20,6,\n")
        self.assertEqual([a[k] for k in ("p50_ms","p95_ms","fps","p95_excede")],
                         ["15.0","20.0","66.67","1"])
        self.assertEqual(c["n"], "1")

    def test_ausencia(self):
        filas = self.resumen("A,1,X,1,mapa,,10,,\nA,1,X,2,mapa,,10,,\n")
        self.assertEqual(len(filas), 6)
        self.assertEqual(filas[0]["presupuesto_ms"], "")
        self.assertEqual(filas[1]["n"], "0")

    def test_invalido(self):
        with self.assertRaises(ValueError):
            self.resumen("A,1,X,1,juego,90,nan,,\n")

    def test_memoria(self):
        self.ruta.write_text("sesion,recorrido,memoria_15s_mib\nA,1,125\nA,1,\n")
        memoria(self.ruta)
        svg = self.ruta.with_suffix(".svg").read_text(encoding="utf-8")
        self.assertIn("125.0", svg)
        self.assertIn("ND", svg)

    def test_transiciones(self):
        from analizar import transiciones
        self.ruta.write_text("orden,escena,visita,evento,t_s\n1,X,1,entrada,1\n1,X,1,cargada,3.5\n1,X,1,regreso,7\n")
        transiciones(self.ruta)
        with self.ruta.with_suffix(".resumen.csv").open(encoding="utf-8-sig") as f:
            a,b = list(csv.DictReader(f))
        self.assertEqual(a["carga_tecnica_s"], "2.5")
        self.assertEqual(b["estado"], "incompleta")
