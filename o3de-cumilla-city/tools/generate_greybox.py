#!/usr/bin/env python3
"""Generate the Cumilla City greybox layout as data.

This is original XENO code. It does not contain O3DE source. The output JSON
is the level plan that an O3DE prefab importer will turn into entities
(Atom renderer, PhysX colliders) once the O3DE toolchain is available.
Units are metres. Origin = Kandirpar intersection, +X east, +Y north.
"""
import json, math, random, sys
from pathlib import Path

random.seed(20261229)

DISTRICTS = [
    # name, centre x, centre y, radius, building density, max floors
    ("Kandirpar", 0, 0, 260, 0.85, 10),
    ("Rajganj", -420, 180, 240, 0.75, 7),
    ("Chawkbazar", 380, -160, 240, 0.8, 8),
    ("Dharmasagar", 620, 420, 300, 0.35, 5),
    ("Jhautala", -650, -320, 260, 0.55, 6),
    ("Tomsom Bridge approach", 150, -780, 280, 0.5, 6),
]

def main(out):
    entities = []
    # Road grid: main avenues every 160 m, streets every 80 m
    for i, x in enumerate(range(-960, 961, 160)):
        entities.append({"type": "road", "name": f"Avenue_NS_{i}", "pos": [x, 0, 0],
                         "size": [18, 2000, 0.1], "material": "asphalt"})
    for i, y in enumerate(range(-960, 961, 160)):
        entities.append({"type": "road", "name": f"Avenue_EW_{i}", "pos": [0, y, 0],
                         "size": [2000, 18, 0.1], "material": "asphalt"})
    # Gomti river band along the south edge + bridge
    entities.append({"type": "water", "name": "GomtiRiver", "pos": [0, -1150, -2],
                     "size": [2400, 260, 1], "material": "water"})
    entities.append({"type": "bridge", "name": "TomsomBridge", "pos": [150, -1150, 6],
                     "size": [22, 300, 1.5], "material": "concrete"})
    # Dharmasagar lake
    entities.append({"type": "water", "name": "DharmasagarLake", "pos": [620, 420, -1],
                     "size": [420, 300, 1], "material": "water"})
    # Buildings per district, kept off roads
    bid = 0
    for name, cx, cy, radius, density, max_floors in DISTRICTS:
        for gx in range(cx - radius, cx + radius, 32):
            for gy in range(cy - radius, cy + radius, 32):
                if math.hypot(gx - cx, gy - cy) > radius:
                    continue
                if min(gx % 160, 160 - gx % 160) < 20 or min(gy % 160, 160 - gy % 160) < 20:
                    continue  # road corridor
                if abs(gx - 620) < 230 and abs(gy - 420) < 170:
                    continue  # Dharmasagar lake
                if random.random() > density:
                    continue
                floors = random.randint(2, max_floors)
                entities.append({
                    "type": "building", "name": f"{name.replace(' ', '')}_{bid}",
                    "district": name,
                    "pos": [gx + random.uniform(-6, 6), gy + random.uniform(-6, 6), floors * 1.6],
                    "size": [random.uniform(16, 30), random.uniform(16, 30), floors * 3.2],
                    "floors": floors, "material": "greybox_concrete"})
                bid += 1
    scene = {
        "level": "CumillaGreybox", "version": "0.1.0", "units": "metres",
        "origin": "Kandirpar intersection", "entity_count": len(entities),
        "districts": [d[0] for d in DISTRICTS], "entities": entities,
        "note": "Greybox only. Not photorealistic. Real models/textures/lighting come later.",
    }
    Path(out).parent.mkdir(parents=True, exist_ok=True)
    Path(out).write_text(json.dumps(scene, indent=1))
    print(f"entities={len(entities)} buildings={bid} -> {out}")

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Levels/CumillaGreybox/cumilla_greybox.json")
