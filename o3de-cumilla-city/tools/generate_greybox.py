#!/usr/bin/env python3
"""Generate the Cumilla City greybox from REAL OpenStreetMap geometry.

Location rule (owner, 2026-12-29): map location must be perfect - real road
centrelines, Gomti river, bridges and lake/pond polygons stay where they are
in Cumilla. Shops/houses may be generic: buildings are generated boxes placed
along the real streets, not copies of real buildings.

Input : data/cumilla_osm_core.json (see tools/fetch_osm.py)
Output: level JSON, units metres, origin Kandirpar (23.4608, 91.1816),
        +X east, +Y north. Equirectangular projection; scale error over
        this ~4.5 km core is well under 1 m.
Map data (c) OpenStreetMap contributors, ODbL 1.0.
"""
import json, math, random, sys
from pathlib import Path

random.seed(20261229)
ROOT = Path(__file__).resolve().parent.parent
LAT0, LON0 = 23.4608, 91.1816
MX = 111320 * math.cos(math.radians(LAT0))   # metres per degree lon
MY = 110540                                  # metres per degree lat
BBOX = (23.442, 91.158, 23.482, 91.205)
ROAD_WIDTH = {"trunk": 14, "primary": 11, "secondary": 9, "tertiary": 8,
              "unclassified": 6, "residential": 5.5, "living_street": 4.5}


def xy(lat, lon):
    return [round((lon - LON0) * MX, 1), round((lat - LAT0) * MY, 1)]


def clip_segment(a, b):
    """Liang-Barsky clip of lat/lon segment to BBOX; None if outside."""
    s, w, n, e = BBOX
    x0, y0, x1, y1 = a[1], a[0], b[1], b[0]
    dx, dy, t0, t1 = x1 - x0, y1 - y0, 0.0, 1.0
    for p, q in ((-dx, x0 - w), (dx, e - x0), (-dy, y0 - s), (dy, n - y0)):
        if p == 0:
            if q < 0:
                return None
        else:
            t = q / p
            if p < 0:
                t0 = max(t0, t)
            else:
                t1 = min(t1, t)
            if t0 > t1:
                return None
    return ([y0 + t0 * dy, x0 + t0 * dx], [y0 + t1 * dy, x0 + t1 * dx])


def clip_polyline(pts):
    """Return list of clipped sub-polylines (lat/lon)."""
    out, cur = [], []
    for a, b in zip(pts, pts[1:]):
        c = clip_segment(a, b)
        if c is None:
            if len(cur) > 1:
                out.append(cur)
            cur = []
            continue
        if not cur or cur[-1] != c[0]:
            if len(cur) > 1:
                out.append(cur)
            cur = [c[0]]
        cur.append(c[1])
    if len(cur) > 1:
        out.append(cur)
    return out


def clip_polygon(pts):
    """Sutherland-Hodgman clip of a lat/lon polygon to BBOX."""
    s, w, n, e = BBOX
    poly = pts[:]
    for inside, cut in (
            (lambda p: p[0] >= s, lambda a, b: _lerp(a, b, (s - a[0]) / (b[0] - a[0]))),
            (lambda p: p[0] <= n, lambda a, b: _lerp(a, b, (n - a[0]) / (b[0] - a[0]))),
            (lambda p: p[1] >= w, lambda a, b: _lerp(a, b, (w - a[1]) / (b[1] - a[1]))),
            (lambda p: p[1] <= e, lambda a, b: _lerp(a, b, (e - a[1]) / (b[1] - a[1])))):
        if not poly:
            break
        nxt = []
        for a, b in zip(poly, poly[1:] + poly[:1]):
            if inside(b):
                if not inside(a):
                    nxt.append(cut(a, b))
                nxt.append(b)
            elif inside(a):
                nxt.append(cut(a, b))
        poly = nxt
    return poly


def _lerp(a, b, t):
    return [a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1])]


def in_polygon(pt, poly_xy):
    x, y, inside = pt[0], pt[1], False
    for (x1, y1), (x2, y2) in zip(poly_xy, poly_xy[1:] + poly_xy[:1]):
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            inside = not inside
    return inside


def main(out):
    osm = json.loads((ROOT / "data/cumilla_osm_core.json").read_text())
    entities = []

    waters_xy = []
    for wtr in osm["waters"]:
        poly = clip_polygon(wtr["points_latlon"])
        if len(poly) < 3:
            continue
        pts = [xy(lat, lon) for lat, lon in poly]
        waters_xy.append(pts)
        entities.append({"type": "water", "name": wtr["name"] or "pond",
                         "osm_id": wtr["osm_id"], "water_kind": wtr["water_kind"],
                         "polygon_xy": pts, "material": "water"})

    for riv in osm["rivers"]:
        for part in clip_polyline(riv["points_latlon"]):
            entities.append({"type": "river", "name": riv["name"] or "Gomti River",
                             "osm_id": riv["osm_id"],
                             "polyline_xy": [xy(*p) for p in part],
                             "width_m": 90, "material": "water"})

    road_segments = []  # (a_xy, b_xy, width, class, name)
    for kind in ("roads", "bridges"):
        for rd in osm[kind]:
            width = ROAD_WIDTH.get(rd["class"], 6)
            for part in clip_polyline(rd["points_latlon"]):
                pts = [xy(*p) for p in part]
                entities.append({
                    "type": "bridge" if kind == "bridges" else "road",
                    "name": rd["name"], "osm_id": rd["osm_id"],
                    "road_class": rd["class"], "width_m": width,
                    "polyline_xy": pts, "material": "asphalt"})
                for a, b in zip(pts, pts[1:]):
                    road_segments.append((a, b, width, rd["class"], rd["name"]))

    for lm in osm["landmarks"]:
        entities.append({"type": "landmark", "name": lm["name"],
                         "lat": lm["lat"], "lon": lm["lon"],
                         "pos_xy": xy(lm["lat"], lm["lon"])})

    # Generic shops/houses along the real streets (owner: alada banale cholbe)
    seg_grid = {}
    for a, b, width, cls, name in road_segments:
        key = (int((a[0] + b[0]) / 2 // 60), int((a[1] + b[1]) / 2 // 60))
        seg_grid.setdefault(key, []).append((a, b, width))

    def clear_of_roads(pt, need):
        gx, gy = int(pt[0] // 60), int(pt[1] // 60)
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                for a, b, width in seg_grid.get((gx + i, gy + j), []):
                    vx, vy = b[0] - a[0], b[1] - a[1]
                    t = max(0, min(1, ((pt[0] - a[0]) * vx + (pt[1] - a[1]) * vy)
                                   / max(vx * vx + vy * vy, 1e-6)))
                    d = math.hypot(pt[0] - (a[0] + t * vx), pt[1] - (a[1] + t * vy))
                    if d < width / 2 + need:
                        return False
        return True

    placed, bid = set(), 0
    for a, b, width, cls, name in road_segments:
        seg_len = math.hypot(b[0] - a[0], b[1] - a[1])
        if seg_len < 25:
            continue
        ux, uy = (b[0] - a[0]) / seg_len, (b[1] - a[1]) / seg_len
        angle = round(math.degrees(math.atan2(uy, ux)), 1)
        step = 42 if cls in ("trunk", "primary", "secondary") else 52
        d = step / 2
        while d < seg_len:
            for side in (-1, 1):
                if random.random() > 0.72:
                    continue
                off = width / 2 + random.uniform(11, 19)
                pt = [a[0] + ux * d - uy * off * side,
                      a[1] + uy * d + ux * off * side]
                cell = (int(pt[0] // 30), int(pt[1] // 30))
                if cell in placed:
                    continue
                if any(in_polygon(pt, w) for w in waters_xy):
                    continue
                if not clear_of_roads(pt, 8):
                    continue
                placed.add(cell)
                floors = (random.randint(3, 10) if cls in ("trunk", "primary")
                          else random.randint(2, 7) if cls in ("secondary", "tertiary")
                          else random.randint(1, 5))
                entities.append({
                    "type": "building", "name": f"Generic_{bid}",
                    "frontage_road": name, "frontage_class": cls,
                    "pos": [round(pt[0], 1), round(pt[1], 1), floors * 1.6],
                    "size": [round(random.uniform(13, 26), 1),
                             round(random.uniform(13, 24), 1), floors * 3.2],
                    "rotation_deg": angle, "floors": floors,
                    "material": "greybox_concrete"})
                bid += 1
            d += step

    counts = {}
    for e in entities:
        counts[e["type"]] = counts.get(e["type"], 0) + 1
    scene = {
        "level": "CumillaGreybox", "version": "0.2.0", "units": "metres",
        "origin": "Kandirpar (23.4608, 91.1816)", "axes": "+X east, +Y north",
        "map_source": "OpenStreetMap (c) contributors, ODbL 1.0 - real road/river/"
                      "bridge/water geometry; buildings generic along real streets",
        "bbox_south_west_north_east": list(BBOX),
        "entity_count": len(entities), "counts": counts,
        "landmarks": [lm["name"] for lm in osm["landmarks"]],
        "entities": entities,
        "note": "Greybox only. Location-accurate, not photorealistic. "
                "Real models/textures/lighting come later.",
    }
    Path(out).parent.mkdir(parents=True, exist_ok=True)
    Path(out).write_text(json.dumps(scene, indent=1, ensure_ascii=False))
    print(f"entities={len(entities)} counts={counts} -> {out}")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1
         else str(ROOT / "Levels/CumillaGreybox/cumilla_greybox.json"))
