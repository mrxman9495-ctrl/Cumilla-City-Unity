# CUMILLA CITY — O3DE base (v0.2 real-map greybox)

Original open-world Android game of Cumilla, built on Open 3D Engine (O3DE).
O3DE is Open 3D Foundation code under Apache License 2.0 (MIT optional);
it is NOT XENO original code. XENO layer = this project, city data, tools,
game code. Fork: https://github.com/mrxman9495-ctrl/o3de

## Map rule (owner, 2026-12-29)
Location must be perfect; shops/houses may be different. So road centrelines,
the Gomti river, bridges and lake/pond polygons are REAL OpenStreetMap
geometry in their real places. Buildings are generic boxes placed along the
real streets — not copies of real shops/houses.

## Status (honest)
- v0.2: 4,816 entities — 851 real roads, 20 bridges, 4 river sections,
  294 water polygons (incl. Dharmasagar), 3 landmarks (Kandirpar origin,
  Dharmasagar, Tomsom Bridge), 3,644 generic buildings.
- Core bbox 23.442–23.482 N, 91.158–91.205 E (~4.4 x 4.8 km). Outside the
  core is not mapped yet.
- OSM itself can be incomplete/outdated: a missing lane or new road in OSM
  will be missing here. "Perfect" = as accurate as OSM, checked against
  landmark coordinates, not survey-grade.
- NOT photorealistic, NOT GTA-like yet, NO APK yet. 3,644 buildings will
  need LOD/streaming on phone.
- APK only when fully complete (owner instruction), unless a test build is asked.
- O3DE editor/build needs a PC-class toolchain; phone is export target only.

## Layout
- `data/cumilla_osm_core.json` — committed OSM geometry (roads/bridges/
  river/water, OSM ids + names). Refresh: `python3 tools/fetch_osm.py`
- `Levels/CumillaGreybox/cumilla_greybox.json` — generated level, metres,
  origin Kandirpar (23.4608, 91.1816), +X east, +Y north
- `tools/generate_greybox.py` — OSM data -> level + generic buildings
- `docs/MAP-ACCURACY.md` — projection, checks, limits
- `docs/preview-realmap.png` — top-down plan (not game graphics)
- `docs/ANDROID-EXPORT.md`, `docs/REALISM-ROADMAP.md`, `NOTICE`

Regenerate: `python3 tools/generate_greybox.py`
Map data (c) OpenStreetMap contributors, ODbL 1.0.
