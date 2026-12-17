# Cumilla City — Gameplay Systems (Unity 6 / Android)

Gameplay additions are isolated in new files under `Assets/Scripts/AI`, `Gameplay`, and `Vehicles`. Existing Muse/Xeno scripts and scenes were not replaced.

## Components
- `ArcadeCarController`: Rigidbody arcade driving; call `SetPlayerDriving(true)` when entering a car and `SetDriveInput(steer, throttle, brake)` from mobile touch controls. Use a Rigidbody + colliders on the car.
- `WaypointTrafficAI`: assign waypoint transforms in order; use a low number of active cars on budget devices.
- `PedestrianWanderAI`: local-radius wander, no NavMesh dependency; attach to pedestrian prefab.
- `MissionManager`: configure mission entries and TMP objective label. Put this component on a trigger volume (BoxCollider with Is Trigger) and tag player collider `Player`; call `AdvanceMission()` after completing a mission.
- `PoliceChaseAI`: assign player target; call `AddWanted()` when crime/mission events occur. Optional police light object.
- `CumillaSaveSystem`: call static Save/Load with player transform, money, health, mission index.

## Mobile HUD / Free Fire-style layout
Landscape Canvas (Screen Space Overlay), Canvas Scaler = Scale With Screen Size (reference 1920×1080):
- Left lower corner: floating joystick, movement + sprint.
- Right: fire/attack, jump, crouch, interact/enter car.
- Top: health/armor, minimap placeholder, wanted stars, cash and mission objective.
Connect button PointerDown/PointerUp to a small input bridge calling player action methods and car `SetDriveInput`. Use EventSystem + GraphicRaycaster; ensure HUD buttons have Raycast Target enabled.

## Android performance targets
- Android Player: GLES3, Landscape Left/Right, IL2CPP/ARM64 for release.
- Galaxy A07 / Infinix Note 50S: start with 30 FPS cap, URP, 1 shadow cascade or hard shadows, 1–2 shadowed directional lights, baked lighting, LOD Groups, occlusion culling, pooled traffic/NPCs, avoid realtime reflection probes and expensive post-processing.
- These scripts are code contributions, not a compiled/tested APK. Wire components into the current scene and profile on both physical devices before release.
