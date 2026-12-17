# GTA V-style Third-Person Character Animation — Unity 6

This is an additive character animation bridge for **Cumilla City Unity**. It uses the existing `CumillaPlayerController`, `CharacterController`, `PlayerActions`, camera and mobile HUD. It does not replace or edit Muse's map/scene files.

## File
- `Assets/Scripts/Player/GTAVThirdPersonAnimatorBridge.cs`

## What it provides
- Animator blend values for idle / walk / run
- Grounded and free-fall states
- Crouch and prone booleans from the existing PlayerActions stance
- Configurable Animator parameter names and smoothing
- Root motion off by default so the existing CharacterController remains authoritative

## Import a realistic model
1. Import a rigged humanoid FBX (for example a properly licensed Mixamo character) into `Assets/Characters/`.
2. Select the model FBX > **Rig** > Animation Type **Humanoid** > Apply. Verify Avatar is valid.
3. Place the model as a child of the existing runtime player object `Yasin_XENO_Hero`. Reset child local position to (0,0,0); adjust model scale/rotation so feet sit at ground level and face the player's forward direction.
4. Add `GTAVThirdPersonAnimatorBridge` to the player root; assign the existing `CumillaPlayerController`, `CharacterController`, `PlayerActions` and the child model's `Animator`.
5. Create an Animator Controller with these parameters (names are defaults in the bridge):
   - Float `Speed`
   - Float `MotionSpeed`
   - Bool `Grounded`
   - Trigger `Jump`
   - Bool `FreeFall`
   - Bool `Crouch`
   - Bool `Prone`
6. Make a locomotion blend tree using `Speed`: Idle at 0, Walk at 0.45, Run at 1.0. Add jump/fall states driven by Grounded, Jump and FreeFall; crouch/prone states driven by their bools.
7. Keep the existing player root CharacterController and colliders. Remove/disable primitive body meshes only after the rigged model is correctly placed. Do not remove the player root, HUD references, or controller.
8. For jump animation, call `PlayJump()` on the bridge from the existing Jump button event if desired. Movement jump already works through `JumpQueued`; this bridge intentionally does not create another jump physics system.

## Mobile / Android
- Existing joystick, touch look, run and jump systems stay in use.
- Use one Animator, Humanoid rig, compressed textures and modest bone count for mobile.
- Prefer baked animation clips and avoid heavy real-time cloth/physics.
- Test in Unity 6 on device; repository scripts have not been Unity-compiled or device-tested here.

## Important
This code drives animation parameters; it does **not** include a custom photorealistic 3D mesh or animation clips. Import a licensed rigged character and clips to get the GTA V-like visual result.