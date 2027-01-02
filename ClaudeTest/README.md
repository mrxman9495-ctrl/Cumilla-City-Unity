# CUMILLA CITY — Claude script test

Exact `CumillaCity.cs` script supplied by the owner (written with Claude),
placed in a separate Unity project folder so the main project is untouched.

- Scene: procedural Cumilla street, CUMILLA gate, CNG/car traffic,
  player "Yasin", left-half touch joystick, HUD.
- This is a box-primitive prototype test, not realistic/GTA graphics.
- Build: Unity 2022.3.40f1, Android. CI needs UNITY_LICENSE / UNITY_EMAIL /
  UNITY_PASSWORD secrets (Unity Personal licence activation); without them
  the Unity build cannot run.
- Editor: open this folder as a Unity project, empty GameObject +
  CumillaCity script + Main Camera, press Play. Or run
  BuildClaudeTest.BuildAndroid in batchmode.
