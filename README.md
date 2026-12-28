# CUMILLA CITY — Unity

Original open-world Cumilla-inspired Android prototype by XENO.
Engine changed to Unity by owner decision on 2026-12-28. The separate
Unreal repository (Cumilla-City-Unreal) is untouched.

## Stage (honest)
Playable prototype slice, stylized primitive/original assets only.
Not photorealistic and not the full city yet.

## Included in v0.12
- Kandirpar-inspired street slice: Bangladeshi shop rows, signs,
  billboards, wires, trees, lamps, fruit cart, pedestrians
- Traffic: cars, green CNGs, bus, truck, motorcycles, rickshaws
- Third-person walk/run/jump, touch joystick + drag camera, HUD/minimap
- Parked car: walk near it, tap CAR to drive (joystick throttle/steer),
  tap CAR again to exit
- Outfit manager, graphics quality manager

## Build
Unity 2022.3.40f1, Android ARM64, IL2CPP, minSdk 24, targetSdk 34.
Local build: Unity -batchmode -executeMethod BuildCumilla.BuildAndroid
(exports Gradle project), then Gradle assembleRelease.
GitHub Actions workflow needs Unity license secrets; never paste in chat.
