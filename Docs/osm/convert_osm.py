#!/usr/bin/env python3
"""Trim raw OSM XML tiles (Docs/osm/*.osm.xml) into a compact JSON the game
loads at runtime (Assets/Resources/cumilla-osm.json.txt).
Data (c) OpenStreetMap contributors, ODbL. Origin: Kandirpar approx.
Local coords are metres east/north of origin; runtime applies scale+offset.
"""
import xml.etree.ElementTree as ET, glob, json, math, os, gzip
LAT0, LON0 = 23.4650, 91.1800
def xy(lat, lon):
    return [round((lon-LON0)*102000,1), round((lat-LAT0)*111000,1)]  # x east, z north (m)
nodes, ways = {}, {}
for f in sorted(glob.glob(os.path.join(os.path.dirname(__file__), '*.osm.xml*'))):
    opener = gzip.open if f.endswith('.gz') else open
    with opener(f, 'rb') as fh: root = ET.parse(fh).getroot()
    for n in root.iter('node'):
        nodes[n.get('id')] = (float(n.get('lat')), float(n.get('lon')),
                              {t.get('k'): t.get('v') for t in n.iter('tag')})
    for w in root.iter('way'):
        ways[w.get('id')] = ([nd.get('ref') for nd in w.iter('nd')],
                             {t.get('k'): t.get('v') for t in w.iter('tag')})
roads, buildings, water, landmarks = [], [], [], []
KEEP_ROAD = {'trunk','primary','secondary','tertiary','unclassified','residential','living_street'}
for refs, t in ways.values():
    pts = [xy(*nodes[r][:2]) for r in refs if r in nodes]
    if len(pts) < 2: continue
    if t.get('highway') in KEEP_ROAD:
        simp = [pts[0]]
        for p in pts[1:-1]:
            if math.dist(p, simp[-1]) >= 25: simp.append(p)
        simp.append(pts[-1])
        if len(simp) >= 2: roads.append([t['highway'], t.get('name',''), simp])
    xs = [p[0] for p in pts]; zs = [p[1] for p in pts]
    w_, d_ = max(xs)-min(xs), max(zs)-min(zs); area = w_*d_
    cx, cz = (max(xs)+min(xs))/2, (max(zs)+min(zs))/2
    if 'building' in t and area > 45 and w_ < 160 and d_ < 160:
        try: h = float(t.get('building:levels', 0)) * 3.1
        except ValueError: h = 0
        if h <= 0: h = 6.5 + (abs(hash((round(cx), round(cz)))) % 4) * 2.8
        buildings.append([round(cx,1), round(cz,1), round(w_,1), round(d_,1), round(h,1), t.get('name','')])
    if (t.get('natural') == 'water' or t.get('waterway') == 'river') and area > 250 and w_ < 380 and d_ < 380:
        water.append([round(cx,1), round(cz,1), round(w_,1), round(d_,1), t.get('name','')])
    if t.get('name') and any(k in t for k in ('amenity','leisure','tourism','office')):
        landmarks.append([t['name'], round(cx,1), round(cz,1)])
for lat, lon, t in nodes.values():
    if t.get('name') and any(k in t for k in ('amenity','leisure','tourism','historic')):
        x, z = xy(lat, lon); landmarks.append([t['name'], x, z])
PRIO={'trunk':0,'primary':1,'secondary':2,'tertiary':3,'unclassified':4,'residential':5,'living_street':6}
roads.sort(key=lambda r: PRIO.get(r[0],9))
kept, seg = [], 0
for r in roads:
    n=len(r[2])-1
    if seg+n > 1050 and PRIO.get(r[0],9) >= 5: continue
    kept.append(r); seg += n
roads = kept
buildings.sort(key=lambda b: -(b[2]*b[3])); buildings = buildings[:650]
water.sort(key=lambda b: -(b[2]*b[3])); water = water[:36]
seen, lm = set(), []
for name, x, z in landmarks:
    if name.lower() in seen: continue
    seen.add(name.lower()); lm.append([name, x, z])
landmarks = lm[:30]
out = {"attribution": "(c) OpenStreetMap contributors, ODbL",
       "originLatLon": [LAT0, LON0],
       "roads": [{"c": r[0], "n": r[1], "p": [v for pt in r[2] for v in pt]} for r in roads],
       "buildings": [{"x": b[0], "z": b[1], "w": b[2], "d": b[3], "h": b[4], "n": b[5]} for b in buildings],
       "water": [{"x": b[0], "z": b[1], "w": b[2], "d": b[3], "n": b[4]} for b in water],
       "landmarks": [{"n": l[0], "x": l[1], "z": l[2]} for l in landmarks]}
path = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Resources', 'cumilla-osm.json.txt')
with open(path, 'w') as fh: json.dump(out, fh, separators=(',', ':'))
print('roads', len(roads), 'segments', sum(len(r[2])-1 for r in roads),
      'buildings', len(buildings), 'water', len(water), 'landmarks', len(landmarks),
      'bytes', os.path.getsize(path))
print('landmarks:', [l[0] for l in landmarks])
