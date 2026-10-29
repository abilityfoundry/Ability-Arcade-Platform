# VR realtime speech dependency

The VR shell uses eSpeak NG 1.52.0 (`4870adfa25b1a32b4361592f1be8a40337c58d6c`)
for offline, real-time narration on Android ARM64 and in the Apple Silicon Unity
Editor. Source: https://github.com/espeak-ng/espeak-ng/tree/1.52.0 . Its GPLv3
license is copied in `COPYING`. Review distribution obligations before releasing
a headset build; this integration has not been tested on a Quest yet.

The Android library is `Assets/_VR/Plugins/Android/arm64-v8a/libespeak-ng.so`.
The Mac Editor library is `Assets/_VR/Plugins/macOS/libespeak-ng.dylib`. Both were
built from that tag with `BUILD_SHARED_LIBS=ON`, `USE_ASYNC=OFF`,
`USE_LIBPCAUDIO=OFF`, `USE_LIBSONIC=OFF`, `USE_MBROLA=OFF`, and
`USE_SPEECHPLAYER=OFF`. The Android library uses Unity 6000.3.24f1's NDK,
`arm64-v8a`, API 26, and was stripped after building. The Mac library is arm64.

`espeak-ng-data.zip` contains the upstream compiled voice data, with only the
`en`, `cmn`, `ja`, and `es` dictionaries retained. `zh-Hans` and `zh-Hant` both
use the `cmn` voice. Other upstream voice metadata is retained. The archive is
outside `Assets/` for Editor playback, and is also packaged in the Android-only
`ability-espeak-data.aar` alongside `EspeakData.java`. No speech library or
voice data should enter a WebGL build. On first run, the archive is extracted
under the application's persistent data directory.

The native library stays loaded across Unity Play Mode and script reloads.
`RealtimeSpeech` clears its native callback and terminates the engine on disable,
then initializes it on enable. It also terminates before initialization to recover
state left by older sessions. Reinitializing eSpeak without termination reloads
phoneme data while retaining cached pointers into the old data, which can cause
`Invalid instruction` errors and near-empty audio. Keep this lifecycle pairing.

The existing `OvertoneBuildExclusion` build hook moves the old 60 MB Overtone
voice into the Editor-only folder for both WebGL and Android builds, then
restores it. The two old Android Overtone libraries are disabled in their Unity
plugin import settings. The Overtone source/assets remain in this repository;
using the legacy Android rollback define again requires restoring those
libraries' Android import settings.

To check in the Mac Editor: open a VR scene, enter Play Mode, and move focus
among buttons or start the calibration tutorial. Switch Narrator off and on in
Settings. Change language there and verify speech changes; Japanese kanji
pronunciation is a known limitation of eSpeak NG. For a Quest release, measure
first-run extraction time, speech latency, and APK size on the device.
