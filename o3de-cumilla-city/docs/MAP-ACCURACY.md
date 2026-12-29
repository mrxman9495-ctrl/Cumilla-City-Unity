# Map accuracy — real location, generic buildings

Owner rule: location perfect, dokan/bari alada banale cholbe.

## Source
OpenStreetMap via Overpass API (`tools/fetch_osm.py`), committed as
`data/cumilla_osm_core.json` so CI needs no network. (c) OpenStreetMap
contributors, ODbL 1.0 — attribution must ship with the game; derived map
data stays ODbL.

Core bbox: 23.442–23.482 N, 91.158–91.205 E. Roads trunk..living_street,
bridges, Gomti river line, water polygons >= 1,000 m2.

## Projection
Origin Kandirpar 23.4608, 91.1816 = (0, 0). +X east, +Y north, metres.
Equirectangular: x = (lon-91.1816) * 111320 * cos(23.4608 deg),
y = (lat-23.4608) * 110540. Scale error over the core is well under 1 m.
Roads/river are clipped to the bbox; water polygons are clipped too.

## Checks done for v0.2
- Dharmasagar OSM polygon (way 149069041) sits x -339..-105 m, y 248..619 m
  from Kandirpar (north-west, as in real Cumilla); landmark point
  23.4647, 91.1795 falls inside it. v0.1 had the lake north-east and the
  river along the south edge — both wrong, both fixed.
- Tomsom Bridge landmark 23.44949, 91.17871 = (-295, -1250) m, on the
  north-south road south of Kandirpar, as in real Cumilla.
- Gomti river runs along the north/east edge of the core, with the real
  Gomati Bridge (N114) crossing it.
- 110 named road sections keep their real names (Kandirpar Road, Grand
  Trunk Road, Cumilla-Kotbari Highway, ...).

## Limits (honest)
- Accuracy = OSM accuracy. Missing/new roads in OSM are missing here;
  road width is estimated by class, not measured per street.
- Buildings are generic generated boxes along real streets, kept off roads
  and out of water. They are NOT real shop/house footprints or heights.
- Outside the core bbox nothing is mapped yet; expanding means a bigger
  fetch + streaming/LOD before phone use.
