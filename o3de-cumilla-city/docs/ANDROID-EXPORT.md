# Android export plan (O3DE -> APK)

Source: O3DE docs, Project Export for Android
https://docs.o3de.org/docs/user-guide/packaging/project-export/project-export-android/

## Prerequisites (build machine)
1. O3DE engine built/registered (fork: mrxman9495-ctrl/o3de), project
   created with `o3de create-project`, opens in Editor, builds on host.
2. JDK, Gradle 6.7.1+, Android SDK + NDK, CMake 3.20.5+, Ninja.
3. Android keystore for signing (keytool). Passwords never in chat/repo.
4. Asset Processor run for Android platform (`--platforms=android`).
5. `o3de android-configure` values: sdk.root, platform.sdk.api,
   ndk.version, android.gradle.plugin, signconfig.*, asset.mode=PAK;
   then `android-configure --validate`.
6. Generate Gradle project: `o3de android-generate -p <project> -B <build>`
7. Build APK: `gradlew assembleProfile` (or assembleDebug for test).
8. Install on Galaxy A07 / Infinix NOTE 50S, screenshot, verify.

## Current block (2026-12-29, verified on this VM)
- This VM: ~7.8 GB RAM total, 4 cores. O3DE source build needs 16 GB+ RAM,
  Vulkan/DX12 GPU, 40 GB (prebuilt) to 100+ GB (source). Editor cannot run
  here; no O3DE toolchain installed; GitHub-hosted runners are also too
  small/short-lived for a full O3DE Android build.
- Therefore: no APK can be produced from here today. Needed: a PC (or
  large cloud VM) with the toolchain above, OR owner asks for a test build
  on the existing Unity/Godot path meanwhile.
- Owner rule: APK only when fully complete, unless test build asked.
