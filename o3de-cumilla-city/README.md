# CUMILLA CITY — O3DE base (v0.1 greybox)

Original open-world Android game of Cumilla, built on Open 3D Engine (O3DE).
O3DE is Open 3D Foundation code under Apache License 2.0 (MIT optional);
it is NOT XENO original code. XENO layer = this project, city data, tools,
game code. Fork: https://github.com/mrxman9495-ctrl/o3de

## Status (honest)
- Greybox city data only: 467 entities (438 buildings, roads, Gomti river,
  Tomsom Bridge, Dharmasagar lake). Districts: Kandirpar, Rajganj,
  Chawkbazar, Dharmasagar, Jhautala, Tomsom Bridge approach.
- NOT photorealistic, NOT GTA-like yet, NO APK yet.
- APK only when fully complete (owner instruction), unless a test build is asked.
- O3DE editor/build needs a PC-class toolchain; phone is export target only.

## Layout
- `project.json` — O3DE project manifest (regenerate/confirm with
  `o3de create-project` on the build PC before first build)
- `Levels/CumillaGreybox/cumilla_greybox.json` — generated city plan
- `tools/generate_greybox.py` — regenerates the city plan
- `docs/ANDROID-EXPORT.md` — exact Android APK export steps + current block
- `docs/REALISM-ROADMAP.md` — greybox -> realistic steps
- `NOTICE` — attribution

Regenerate: `python3 tools/generate_greybox.py Levels/CumillaGreybox/cumilla_greybox.json`
