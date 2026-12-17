# CUMILLA CITY — Open World Map Starter

This branch includes a **procedural 3D Unity blockout**, not a final AAA art map. It creates real primitive geometry in Play mode to give Muse a city layout to expand and art-replace.

## File
- `Assets/Scripts/World/CumillaOpenWorldMapBuilder.cs`

## Use in Unity 6
1. Open the existing project and create a duplicate/test scene first.
2. Create an empty GameObject named `Cumilla Map Generator`.
3. Add component `CumillaOpenWorldMapBuilder`.
4. Press Play (or component context menu → Generate Cumilla Open World Blockout).
5. Start player near origin; ensure your player controller and camera are already configured.
6. Tune Map Size, Block Size, Building Density and Greenery in Inspector.

## Generated content
- Grid-connected road network and sidewalks
- Procedural mixed-height commercial/residential blocks
- Dharmasagar-inspired lake/park pocket
- City entrance gate/sign structure
- Streetlights, trees and simple shopfront/window bands

## Important limitations / next art pass
- This is a starter blockout using Unity primitive meshes and shared materials; it is not a photo-realistic final map.
- Bengali/English gate lettering, real Cumilla road geography, building models, road decals, detailed interiors, traffic/pedestrian placement, navmesh, streaming and LOD still need art/gameplay integration.
- For mobile, do not ship the whole primitive map without optimization. Convert repeated objects to prefabs, combine static meshes per district, bake lighting, use LOD Groups, occlusion culling, pooled traffic/NPCs, and district loading.
- Use URP and device-specific quality tiers; A07 should start on low/medium settings and 30 FPS target.
- Avoid replacing existing player/HUD/mission scripts. Integrate this map generator into a separate test scene first.
