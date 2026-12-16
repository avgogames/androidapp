# CodeSprout: build and deploy

How to build CodeSprout on your machine, how CI checks it, and how to ship it: a signed APK for
direct installs and an Android App Bundle (AAB) for Google Play. For how the code is organized,
see [ARCHITECTURE.md](ARCHITECTURE.md).

## 1. Requirements

| Tool | Version |
|---|---|
| JDK | 17 (Temurin is what CI uses) |
| Android SDK | Platform 36 and build tools; Android Studio installs both |
| Gradle | None needed; use the wrapper (`./gradlew`, Gradle 8.14.3) |
| Device | Android 8.0 (API 26) or newer, phone or emulator |

All commands run from the `code-sprout/` folder, which is its own Gradle project. Opening the
repository root in Android Studio opens Pixel Paint instead, so open `code-sprout/` directly.

## 2. Build and run locally

```sh
cd code-sprout

./gradlew :core:test                  # 39 unit tests: interpreter, levels, editor, saving
./gradlew :app:assembleDebug          # app/build/outputs/apk/debug/app-debug.apk
./gradlew :app:installDebug           # build and install on a connected device or emulator
```

In Android Studio: **File › Open › code-sprout**, wait for Gradle sync, pick the `app` run
configuration and press Run.

The core module has no Android dependencies, so `./gradlew :core:test` is the fast check while
changing rules or levels. Test reports are in `core/build/reports/tests/test/index.html`.

## 3. Continuous integration

| Workflow | Runs on | Does |
|---|---|---|
| `.github/workflows/code-sprout.yml` | Every PR and push to `main` that touches `code-sprout/` | Core tests, debug APK, unsigned release build (checks R8 shrinking). Uploads the debug APK as the `codesprout-debug` artifact. |
| `.github/workflows/code-sprout-release.yml` | Manual run, or a `codesprout-v*` tag | Tests, then a signed release APK and AAB, uploaded as an artifact. A tag also creates a GitHub Release with the APK. |

To try a PR on a phone: open the PR's **CodeSprout CI** run, download `codesprout-debug`, unzip
it, and install `app-debug.apk` (see section 6).

## 4. One-time setup: the signing key

Android only installs and updates apps signed with the same key, and Google Play needs every
upload signed. Create one upload key and keep it safe; if you lose it you need to ask Google
Play support to reset it.

1. Create the keystore (any machine with a JDK):

   ```sh
   keytool -genkeypair -v -keystore codesprout-upload.jks -alias codesprout \
     -keyalg RSA -keysize 4096 -validity 10000
   ```

   Keep `codesprout-upload.jks` and both passwords in a password manager. Never commit it: the
   project's `.gitignore` already ignores `*.jks` and `*.keystore`.

2. Add four repository secrets on GitHub (**Settings › Secrets and variables › Actions › New
   repository secret**):

   | Secret | Value |
   |---|---|
   | `CODESPROUT_KEYSTORE_BASE64` | Output of `base64 -w0 codesprout-upload.jks` (macOS: `base64 -i codesprout-upload.jks`) |
   | `CODESPROUT_KEYSTORE_PASSWORD` | The keystore password |
   | `CODESPROUT_KEY_ALIAS` | `codesprout` |
   | `CODESPROUT_KEY_PASSWORD` | The key password |

3. Optional, for signed builds on your own machine: put the same values in
   `~/.gradle/gradle.properties` (outside the repository):

   ```properties
   CODESPROUT_KEYSTORE_PATH=/absolute/path/to/codesprout-upload.jks
   CODESPROUT_KEYSTORE_PASSWORD=…
   CODESPROUT_KEY_ALIAS=codesprout
   CODESPROUT_KEY_PASSWORD=…
   ```

   `app/build.gradle.kts` reads these from environment variables first, then Gradle properties.
   Without them, release builds still work but come out unsigned.

## 5. Make a release

1. Merge the changes to `main` and check that **CodeSprout CI** is green.
2. Start the release one of two ways:
   - **Tag** (also publishes a GitHub Release):

     ```sh
     git tag codesprout-v1.1.0
     git push origin codesprout-v1.1.0
     ```

   - **By hand**: GitHub › **Actions › CodeSprout release › Run workflow**, and enter the
     version name, for example `1.1.0`.
3. When the run finishes, download the `codesprout-release-<version>` artifact. It contains:
   - `app-release.apk`: signed APK for direct installs
   - `app-release.aab`: the bundle to upload to Google Play
   - `mapping.txt`: R8 mapping; upload it with the bundle so crash reports are readable

**Versions.** `versionName` comes from the tag or the version you typed. `versionCode` is the
workflow's run number, so it rises on every run and Google Play always accepts the next upload.
Local builds use versionCode 1 and versionName 1.0.0 unless you set `CODESPROUT_VERSION_CODE`
and `CODESPROUT_VERSION_NAME`.

Signed release locally:

```sh
./gradlew :app:assembleRelease   # app/build/outputs/apk/release/app-release.apk
./gradlew :app:bundleRelease     # app/build/outputs/bundle/release/app-release.aab
```

## 6. Deploy

### Direct install (family, classroom, testers)

1. Copy the APK to the phone, or open the GitHub Release page on the phone.
2. Tap the APK. Android asks to allow installs from that app (Files, Chrome); allow it once.
3. Install. Later versions signed with the same key install over it and keep the child's
   progress.

With a computer: `adb install -r app-release.apk`.

### Google Play

First release:

1. Create a [Google Play Console](https://play.google.com/console) developer account.
2. **Create app**: name CodeSprout, type App, free.
3. Turn on **Play App Signing** (the default). Google keeps the app signing key; your keystore
   from section 4 becomes the upload key.
4. Fill in **App content**. Because this is a children's app, these matter:
   - **Target audience and content**: choose the child age groups (for example 5 and under,
     6 to 8, 9 to 12). This puts the app under Google Play's
     Families policy (search "Families policy" in the Play Console help).
     CodeSprout meets its main technical requirements as built: no ads, no network access, no
     accounts, no data leaves the device.
   - **Data safety**: declare that no data is collected or shared. Progress is stored only on
     the device (and in the user's own Android backup).
   - **Privacy policy**: required for apps aimed at children even when nothing is collected.
     Host a short page saying the app collects no personal data, and link it.
   - **Ads**: no. **Content rating**: complete the questionnaire.
5. **Store listing**: short and full description, 512×512 icon, 1024×500 feature graphic, and
   at least two phone screenshots (take them from the emulator).
6. **Testing › Internal testing › Create release**: upload `app-release.aab` and `mapping.txt`,
   add testers by email, roll out. Install from the opt-in link and check the app.
7. When it looks good, **promote** the release to Closed testing, then Production. Apps for
   children get a longer review.

Later releases: tag a new version (section 5), upload the new AAB to Internal testing, then
promote. Google Play rejects a versionCode it has already seen; the workflow avoids that.

## 7. Troubleshooting

| Problem | Fix |
|---|---|
| `SDK location not found` | Open the project once in Android Studio, or create `code-sprout/local.properties` with `sdk.dir=/path/to/Android/sdk`. |
| Release workflow warns "No signing secrets set" | Add the four secrets from section 4. The outputs are unsigned until then. |
| `keystore password was incorrect` | Re-check `CODESPROUT_KEYSTORE_PASSWORD`; re-encode the keystore with `base64 -w0` so the secret has no line breaks. |
| Play Console: "version code already used" | Run the release workflow again; each run gets a new number. |
| "App not installed" when updating | The installed copy was signed with another key (for example a debug build). Uninstall it first; this clears progress. |
