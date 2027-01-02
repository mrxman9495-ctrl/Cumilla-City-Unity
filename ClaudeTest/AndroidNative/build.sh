#!/bin/bash
set -e
cd "$(dirname "$0")"
UNITY=~/Unity/Hub/Editor/2022.3.40f1/Editor/Data/PlaybackEngines/AndroidPlayer
SDK=$UNITY/SDK; BT=$SDK/build-tools/32.0.0; JAVA=$UNITY/OpenJDK/bin
export JAVA_HOME=$UNITY/OpenJDK
export PATH=$JAVA_HOME/bin:$PATH
rm -rf build && mkdir -p build/classes build/dex
$BT/aapt2 compile --dir res -o build/res.zip
$BT/aapt2 link -o build/base.apk -I $SDK/platforms/android-34/android.jar --manifest AndroidManifest.xml build/res.zip --min-sdk-version 24 --target-sdk-version 34
$JAVA/javac -source 8 -target 8 -cp $SDK/platforms/android-34/android.jar -d build/classes src/com/xeno/cumillacitytest/MainActivity.java
$BT/d8 --lib $SDK/platforms/android-34/android.jar --min-api 24 --output build/dex build/classes/com/xeno/cumillacitytest/*.class
cd build && zip -q base.apk dex/classes.dex && cd ..
$BT/zipalign -f 4 build/base.apk build/aligned.apk
if [ ! -f debug.keystore ]; then
  $JAVA/keytool -genkeypair -keystore debug.keystore -storepass android -keypass android -alias androiddebugkey -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Android Debug,O=XENO,C=BD" >/dev/null 2>&1
fi
$BT/apksigner sign --ks debug.keystore --ks-pass pass:android --key-pass pass:android --out CumillaCity-ClaudeTest-v0.1.apk build/aligned.apk
$BT/apksigner verify --print-certs CumillaCity-ClaudeTest-v0.1.apk | head -3
$BT/aapt dump badging CumillaCity-ClaudeTest-v0.1.apk | head -5
ls -lh CumillaCity-ClaudeTest-v0.1.apk
