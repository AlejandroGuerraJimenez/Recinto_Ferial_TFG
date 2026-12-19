from collections import defaultdict
import csv
import math
from pathlib import Path
from statistics import median
import sys


def numero(valor):
    if not valor:
        return None
    n = float(valor)
    if not math.isfinite(n) or n <= 0:
        raise ValueError(f"Medida inválida {valor}")
    return n


def analizar(ruta):
    grupos = defaultdict(list)
    with ruta.open(encoding="utf-8-sig", newline="") as archivo:
        for i, fila in enumerate(csv.DictReader(archivo), 2):
            clave = tuple(fila[k].strip() for k in
                          ("sesion", "recorrido", "escena", "visita", "fase", "hz"))
            if not all(clave[:-1]) or clave[4] not in ("mapa", "entrada", "juego", "regreso"):
                raise ValueError(f"Identificación incorrecta en fila {i}")
            numero(clave[-1])
            grupos[clave].append([numero(fila[k]) for k in ("intervalo_ms", "cpu_ms", "gpu_ms")])

    with ruta.with_suffix(".resumen.csv").open("w", newline="", encoding="utf-8-sig") as salida:
        writer = csv.writer(salida)
        writer.writerow("sesion recorrido escena visita fase hz presupuesto_ms fps metrica n total p50_ms p95_ms p95_excede".split())
        for clave, filas in grupos.items():
            columnas = list(zip(*filas))
            fps = round(1000 * len(filas) / sum(columnas[0]), 2) if all(columnas[0]) else ""
            limite = 1000 / float(clave[-1]) if clave[-1] else None
            for nombre, columna in zip(("intervalo", "cpu", "gpu"), columnas):
                datos = sorted(v for v in columna if v is not None)
                p95 = datos[math.ceil(0.95 * len(datos)) - 1] if datos else None
                writer.writerow([*clave, round(limite, 3) if limite else "", fps, nombre,
                                 len(datos), len(filas), median(datos) if datos else "", p95,
                                 int(p95 > limite) if limite and datos else ""])


def memoria(ruta):
    with ruta.open(encoding="utf-8-sig", newline="") as archivo:
        filas = list(csv.DictReader(archivo))
    if len({(f["sesion"], f["recorrido"]) for f in filas}) > 1:
        raise ValueError("Usa un archivo de visitas por recorrido")
    valores = [numero(f["memoria_15s_mib"]) for f in filas]
    maximo = max(filter(None, valores), default=1)
    svg = ['<svg xmlns="http://www.w3.org/2000/svg" width="760" height="360">',
           '<rect width="100%" height="100%" fill="white"/>',
           '<text x="20" y="28">Memoria de la aplicación (MiB) a los 15 s de cada regreso</text>']
    ancho = 700 / max(1, len(valores))
    for i, valor in enumerate(valores):
        x = 25 + ancho * i
        alto = 240 * (valor or 0) / maximo
        svg.append(f'<rect x="{x}" y="{300-alto}" width="{ancho*.8}" height="{alto}" fill="#126960"/>')
        svg.append(f'<text x="{x}" y="{292-alto}">{valor or "ND"}</text>')
        svg.append(f'<text x="{x}" y="322">#{i+1}</text>')
    ruta.with_suffix(".svg").write_text("\n".join(svg + ["</svg>"]), encoding="utf-8")


def transiciones(ruta):
    pendiente = None
    with ruta.open(encoding="utf-8-sig", newline="") as entrada, \
            ruta.with_suffix(".resumen.csv").open("w", newline="", encoding="utf-8-sig") as salida:
        writer = csv.writer(salida)
        writer.writerow("orden escena visita fase carga_tecnica_s estado".split())
        for fila in csv.DictReader(entrada):
            evento = fila["evento"]
            clave = [fila[k] for k in ("orden", "escena", "visita")]
            t = float(fila["t_s"])
            if pendiente:
                anterior, fase, inicio = pendiente
                if evento == "cargada" and anterior == clave and math.isfinite(t-inicio) and t >= inicio:
                    writer.writerow([*clave, fase, round(t-inicio, 6), "completa"])
                else:
                    writer.writerow([*anterior, fase, "", "interrumpida"])
                pendiente = None
            if evento in ("entrada", "regreso"):
                pendiente = clave, evento, t
        if pendiente:
            writer.writerow([*pendiente[0], pendiente[1], "", "incompleta"])


if __name__ == "__main__":
    analizar(Path(sys.argv[1]))
    eventos = Path(sys.argv[1]).with_name("eventos.csv")
    if eventos.exists():
        transiciones(eventos)
    if len(sys.argv) > 2:
        memoria(Path(sys.argv[2]))
