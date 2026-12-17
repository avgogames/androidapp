# CodeSprout Unity: build and deploy

## What you need

| Tool | Version | For |
|------|---------|-----|
| Unity Hub + Unity | **6000.3.30f1** with *Android Build Support* (OpenJDK, SDK & NDK) | Playing in the editor, building APK/AAB |
| .NET SDK | 8.0 | Running the game-rule tests without Unity |
| A Unity licence | Personal is fine for a free kids app under the revenue limit | Editor and CI builds |

## 1. Test the rules (no Unity)

```bash
cd code-sprout-unity
dotnet test CoreTests
```

This compiles `Assets/CodeSprout/Core` and `Assets/CodeSprout/Tests` with plain .NET and runs
the 55 tests: every puzzle solvable at par, interpreter edge cases, editor, saves, playback, sounds.

## 2. Run in the editor

1. Unity Hub ▸ **Add** ▸ select the `code-sprout-unity` folder. Unity fills in `ProjectSettings/`
   and `Library/` on first open (a few minutes).
2. Open any scene (or the empty default) and press **Play**. `GameApp` boots itself.
3. Use the Game view's *Simulator* with a phone such as Pixel 7 to see the portrait layout and
   safe areas.
4. *Window ▸ General ▸ Test Runner ▸ EditMode* runs the same tests inside Unity.

## 3. Build an APK locally

- Menu: **CodeSprout ▸ Build Android APK** → `Build/CodeSprout.apk`.
- Command line:

```bash
/path/to/Unity -batchmode -quit -projectPath code-sprout-unity \
  -buildTarget Android \
  -executeMethod CodeSprout.Editor.BuildScript.BuildAndroid \
  -customBuildPath Build/CodeSprout.apk -logFile -
```

`BuildScript` creates the empty `Main.unity` scene if needed and applies the player settings:
product *CodeSprout*, id `com.avgogames.codesprout`, portrait, Android 8.0+ (API 26), IL2CPP,
ARM64. To put it on a phone, see [Install on your phone](#4-install-on-your-phone).

Note: the Kotlin app in `code-sprout/` uses the same application id. Only one of them can be on a
device at a time, and only one can be the Play Store listing. Change the id in
`BuildScript.ApplyPlayerSettings` if you want both installed side by side.

## 4. Install on your phone

The quickest way needs no tools on your computer: let CI build the APK, then copy it to the phone.

### Option A: download the APK from GitHub (no cable)

1. On GitHub, open **Actions ▸ CodeSprout Unity** and pick the latest green run on `main`.
   To make a fresh one, press **Run workflow** (branch `main`).
2. Scroll to **Artifacts** and download **codesprout-unity-android**. GitHub gives you a `.zip`.
3. Unzip it. Inside is `CodeSprout.apk` (around 20 MB).
4. Get the APK onto the phone in any way you like: email it to yourself, put it in Google Drive,
   or open the GitHub run in the phone's browser and download it there (the phone can unzip it in
   the Files app).
5. On the phone, tap the APK in **Files ▸ Downloads**. Android asks to allow installs from that
   app (Files, Chrome or Drive): tap **Settings**, turn on **Allow from this source**, go back and
   tap **Install**.
6. Open **CodeSprout** from the app drawer. Sound and music are on by default. Use the two
   buttons at the top of the home screen to turn them off.

You only allow "install unknown apps" once per source app. You can turn it off again afterwards
in *Settings ▸ Apps ▸ Special app access ▸ Install unknown apps*.

### Option B: install over USB with adb

1. On the phone: *Settings ▸ About phone*, tap **Build number** 7 times to enable Developer
   options, then *Settings ▸ System ▸ Developer options ▸ USB debugging* on.
2. Install [Android platform-tools](https://developer.android.com/tools/releases/platform-tools)
   on your computer (Unity's Android module also includes `adb`, under
   `<Unity>/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools`).
3. Connect the phone, accept the "Allow USB debugging?" prompt, and check it is listed:
   `adb devices`.
4. Install (replacing any older copy): `adb install -r CodeSprout.apk`.

From Unity you can also use *File ▸ Build Profiles ▸ Android ▸ Build And Run* with the phone
connected. It builds and installs in one step.

### Requirements and common problems

| Problem | Fix |
|---------|-----|
| "App not installed" | The phone must run Android 8.0 or newer on a 64-bit (ARM64) processor, which covers almost every phone from 2017 on |
| "App not installed as package conflicts with an existing package" | Another CodeSprout with a different signature is installed, usually the Kotlin version (same id, `com.avgogames.codesprout`) or a build signed with another key. Uninstall it first. This also clears its saved stars |
| Installing a new build over an old one keeps failing | Builds from CI are signed with the release key when the keystore secrets exist, and with a debug key otherwise. Keep to one kind, or uninstall between them |
| Play Protect warns about an unknown app | Expected for an app that isn't from the Play Store. Choose **More details ▸ Install anyway** |
| No sound | Check the phone isn't on silent or vibrate, and that the speaker button on the home screen isn't crossed out |

## 5. Continuous integration

`.github/workflows/codesprout-unity.yml` runs on pull requests and pushes that touch
`code-sprout-unity/`:

| Job | Needs secrets? | What it does |
|-----|----------------|--------------|
| `check` | No | `dotnet test CoreTests`; then copies Unity's scripting DLLs out of the `unityci/editor` Docker image and compiles Core, Game and Editor scripts against them (`Tools/CompileCheck`). Catches Unity API mistakes without a licence. |
| `build` | Yes | Builds the Android player with [game-ci/unity-builder](https://game.ci/docs/github/builder) and uploads `codesprout-unity-android`. Skipped with a notice when no licence is set. |

| `screenshots` | Yes | Builds a Linux player, runs it under a virtual phone-sized display (1080 × 2340) with `-codesprout-screenshots`, and uploads `codesprout-unity-screenshots`: home, world map, a loop running, the result card, variables, Bug Hunt, events and conditions. Copy them into `docs/screenshots/` to refresh the README. |

To capture them on your own computer, run the build method
`CodeSprout.Editor.BuildScript.BuildLinuxForScreenshots` (or make any desktop build) and start the
player with `-codesprout-screenshots ./shots`. The tour uses a throwaway save, then quits.

### Turning on the Unity build

Add these repository secrets (*Settings ▸ Secrets and variables ▸ Actions*):

| Secret | Value |
|--------|-------|
| `UNITY_EMAIL` | Your Unity ID email |
| `UNITY_PASSWORD` | Your Unity ID password |
| `UNITY_LICENSE` | Contents of your `Unity_lic.ulf` (Personal): activate Unity Hub once on your computer, then copy the file from `~/.local/share/unity3d/Unity/` (Linux), `/Library/Application Support/Unity/` (macOS) or `C:\ProgramData\Unity\` (Windows) |

Follow game.ci's [activation guide](https://game.ci/docs/github/activation) if the file is missing.
A Pro/Plus licence uses `UNITY_SERIAL` instead.

## 6. Signing and releases

The Unity build reuses the Kotlin app's signing secrets:

| Secret | Value |
|--------|-------|
| `CODESPROUT_KEYSTORE_BASE64` | `base64 -w0 codesprout.jks` |
| `CODESPROUT_KEYSTORE_PASSWORD` | Keystore password |
| `CODESPROUT_KEY_ALIAS` | Key alias |
| `CODESPROUT_KEY_PASSWORD` | Key password |

Create a keystore once with
`keytool -genkeypair -v -keystore codesprout.jks -alias codesprout -keyalg RSA -keysize 2048 -validity 10000`
and keep it safe; never commit it (`*.jks` and `*.keystore` are git-ignored).

Push a tag such as `codesprout-unity-v1.0.0`. With the keystore secrets present, CI builds a
signed **app bundle** (`.aab`); otherwise it builds an APK signed with Unity's debug key. The
version code is the workflow run number, so every upload is higher than the last.

Locally, pass `-androidExportType androidAppBundle -androidKeystoreName codesprout.jks
-androidKeystorePass … -androidKeyaliasName codesprout -androidKeyaliasPass …` and optionally
`-versionName 1.0.0 -versionCode 7` to the command above.

## 7. Google Play

1. Create the app in Play Console (or reuse the CodeSprout listing if this build replaces the
   Kotlin one; the id is the same, so give it a higher version code).
2. Upload the signed `.aab` to *Internal testing* first. Use Play App Signing.
3. Target audience: ages 5–8 and 9–12, which puts the app under the **Families policy**:
   no ads SDKs, no analytics that collect identifiers, no external links without a parent gate.
   CodeSprout has none of these and stores progress only on the device.
4. Data safety form: *no data collected, no data shared*.
5. Content rating questionnaire: no violence, no user content, no purchases → Everyone / PEGI 3.
6. Unity apps must target a recent API level; Unity 6 targets the newest installed SDK by default,
   which meets Play's yearly target-API requirement.

## Troubleshooting

| Problem | Fix |
|---------|-----|
| `build` job skipped | Add the three Unity secrets above |
| Licence activation fails in CI | The `.ulf` must come from the same Unity major version; reactivate with 6000.x |
| Blank screen in editor | Check the Console; `GameApp` needs `Resources/CodeSproutTheme.tss` and the fonts |
| Text in the default font | The fonts must stay at `Resources/Fonts/Nunito-<Weight>.ttf` |
| "This build of Unity 6000 is part of an Extended LTS release" | Older Unity 6.0 patches need an Industry/Enterprise licence. Stay on a current LTS (6000.3.x) for Personal |
| Compile check fails but Unity compiles | Make sure the image tag in the workflow matches `ProjectVersion.txt` |
