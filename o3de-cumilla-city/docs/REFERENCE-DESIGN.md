# Cumilla reference design — original 3D models

Owner instruction (2026-12-29): look at online Cumilla photos and design the
3D models from them; locations must stay true to the real map, while houses
and shops may be designed differently.

## What public references show (observed, not copied)

- Kandirpar / Rajganj: dense 2–4 storey shop rows, roller shutters at street
  level, large coloured sign bands above them, awnings, AC units on facades,
  pastel painted walls (cream, yellow, pink, green), roof water tanks and
  unfinished brick roof rooms.
- Tomsom Bridge area: wide road over the Gomti, multi-storey residential and
  commercial buildings, some unfinished with exposed brick and concrete,
  rickshaws / CNG autos / motorcycles, billboards.
- Dharmasagar: large city-centre dighi, tree-lined walkway on the bank,
  evening food stalls (chotpoti, fuchka, tea), people strolling, apartment
  blocks across the water.
- Civic / older buildings: pink colonial-style facades with columned
  verandas; a white mosque with a tall minaret-like tower; yellow two-storey
  houses; tin-roofed single-storey homes with verandas.

Reference pages consulted (photos viewed for design traits only; no photo,
logo, brand, sign text or asset copied into the game):
- https://seoaisummit.com/explore-cumilla/
- https://ghurodesh.com/districts/cumilla
- https://www.takeyourbackpack.com/backpacking-in-bangladesh/visit-cumilla/
- https://en.banglapedia.org/index.php/Dharmasagar

## Models built from that (all original procedural code)

`tools/generate_models.py` generates `Assets/Models/*.obj` + `.mtl`:

| Model | Design |
|---|---|
| `shop_row_kandirpar` | 4-unit 3-storey shop row, shutters, invented sign colours, awnings, AC, roof tank |
| `apartment_block` | 6-storey pastel block, balconies + grilles, exposed-brick side, roof tanks |
| `tin_house` | tin gable roof, veranda, tube well |
| `tea_stall` | counter, kettle, bench, tin shade |
| `tomsom_bridge` | deck, piers, railings, lamps over river water |
| `dharmasagar_ghat` | stepped ghat, walkway, railing, trees, lamps, food stalls |
| `rickshaw` | seat, hood, painted back panel (original colours) |
| `mosque_generic` | white hall, green dome, single minaret |
| `town_hall_colonial` | pink civic facade, columns, pediment |

Preview: `docs/models-preview.png` (catalog render of the same model data —
prototype look, NOT game graphics, NOT photorealistic).

Regenerate: `python3 tools/generate_models.py`

## Honest limits

- Low-poly flat-colour prototype models. Realistic look still needs proper
  textures (brick, tin, signage), detailed meshes and O3DE Atom lighting.
- No real shop names/brands are used; signage is colour bands only.
- Placement on the real map comes from the greybox/OSM layout work, not from
  these models.
