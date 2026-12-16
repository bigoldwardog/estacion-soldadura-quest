"""Resume CSV exportado por la app. Uso: python Tools/resumir_fps.py FPS-archivo.csv"""
import csv
import sys
from collections import defaultdict

def summarize(paths):
    groups = defaultdict(list)
    for path in paths:
        with open(path, newline="", encoding="utf-8-sig") as source:
            for row in csv.DictReader(source):
                if row["calentamiento"].lower() == "true":
                    continue
                groups[(row["version"] + " / " + row.get("revision", "sin-revision"), row["dispositivo"], row["fase"])].append(row)
    print("| Versión | Dispositivo | Fase | Ventanas | FPS ponderados | Peor ventana FPS | Peor cuadro ms |")
    print("| --- | --- | --- | ---: | ---: | ---: | ---: |")
    for (version, device, phase), rows in sorted(groups.items()):
        seconds = sum(float(r["segundos"]) for r in rows)
        fps = sum(int(r["frames"]) for r in rows) / seconds if seconds else 0
        worst = min(float(r["fps"]) for r in rows)
        longest = max(float(r["peor_frame_ms"]) for r in rows)
        print(f"| {version} | {device} | {phase} | {len(rows)} | {fps:.2f} | {worst:.2f} | {longest:.2f} |")
    if not groups:
        print("Sin ventanas posteriores al calentamiento.")

if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    summarize(sys.argv[1:])
