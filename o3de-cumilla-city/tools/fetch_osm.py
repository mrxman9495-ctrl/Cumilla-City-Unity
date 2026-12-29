#!/usr/bin/env python3
"""Fetch real Cumilla map geometry from OpenStreetMap (Overpass API).

Writes data/cumilla_osm_core.json: road centrelines, bridges, river line and
water polygons for the core city bbox, with OSM ids and names kept.
Map data (c) OpenStreetMap contributors, ODbL 1.0.
Run manually when refreshing the map; CI uses the committed data file.
"""
import json, urllib.parse, urllib.request
from pathlib import Path

# Core Cumilla: Kandirpar / Dharmasagar / Tomsom Bridge / Gomti river edge
BBOX = (23.442, 91.158, 23.482, 91.205)  # south, west, north, east
QUERY = f"""
[out:json][timeout:90];
(
  way["highway"~"^(trunk|primary|secondary|tertiary|unclassified|residential|living_street)$"]{BBOX};
  way["waterway"="river"]{BBOX};
  way["natural"="water"]{BBOX};
  way["bridge"="yes"]["highway"]{BBOX};
);
out geom;
""".replace("(", "(", 1)


def main(out="data/cumilla_osm_core.json"):
    data = urllib.parse.urlencode({"data": QUERY}).encode()
    req = urllib.request.Request(
        "https://overpass-api.de/api/interpreter", data=data,
        headers={"User-Agent": "XenoCumillaCity/0.2 (OSM greybox)"})
    with urllib.request.urlopen(req, timeout=120) as r:
        raw = json.loads(r.read())

    def geom(e):
        return [[round(p["lat"], 6), round(p["lon"], 6)] for p in e.get("geometry", [])]

    def area_m2(g):
        pts = [((lon - 91.1816) * 102000, (lat - 23.4608) * 111000) for lat, lon in g]
        return abs(sum(pts[i][0] * pts[(i + 1) % len(pts)][1]
                       - pts[(i + 1) % len(pts)][0] * pts[i][1]
                       for i in range(len(pts))) / 2)

    roads, bridges, rivers, waters = [], [], [], []
    for e in raw["elements"]:
        t, g = e.get("tags", {}), geom(e)
        if len(g) < 2:
            continue
        item = {"osm_id": e["id"], "name": t.get("name:en") or t.get("name", ""),
                "points_latlon": g}
        if t.get("waterway") == "river":
            rivers.append(item)
        elif t.get("natural") == "water":
            if len(g) >= 4 and area_m2(g) >= 1000:
                item["water_kind"] = t.get("water", "")
                waters.append(item)
        elif t.get("highway"):
            item["class"] = t["highway"]
            item["lanes"] = t.get("lanes", "")
            (bridges if t.get("bridge") == "yes" else roads).append(item)

    doc = {
        "source": "OpenStreetMap via Overpass API",
        "attribution": "(c) OpenStreetMap contributors, ODbL 1.0",
        "bbox_south_west_north_east": list(BBOX),
        "origin": {"name": "Kandirpar", "lat": 23.4608, "lon": 91.1816},
        "landmarks": [
            {"name": "Kandirpar", "lat": 23.4608, "lon": 91.1816},
            {"name": "Dharmasagar", "lat": 23.4647, "lon": 91.1795},
            {"name": "Tomsom Bridge", "lat": 23.44949, "lon": 91.17871},
        ],
        "roads": roads, "bridges": bridges, "rivers": rivers, "waters": waters,
    }
    p = Path(out)
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(json.dumps(doc, separators=(",", ":")))
    print(f"roads={len(roads)} bridges={len(bridges)} rivers={len(rivers)} "
          f"waters={len(waters)} -> {out}")


if __name__ == "__main__":
    import sys
    main(sys.argv[1] if len(sys.argv) > 1 else "data/cumilla_osm_core.json")
