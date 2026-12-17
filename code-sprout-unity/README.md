# CodeSprout (Unity)

CodeSprout teaches kids aged about 5 to 10 how to program. Each puzzle is a small garden: the child
snaps coding blocks together, presses **Play**, and watches Sprout the robot run the program step
by step, collecting seeds, watering sprouts and walking to the flower pot.

This folder is the **Unity 6** version of the game, written in C# and built for Android. The original
Kotlin/Jetpack Compose app in [`../code-sprout`](../code-sprout) is unchanged and still has its 4 worlds.

## What kids learn: 9 worlds, 49 puzzles

| # | World | Idea | New blocks |
|---|-------|------|------------|
| 1 | First Steps | Sequences | Move, Turn left, Turn right |
| 2 | Loop Garden | Loops | Repeat *n*, Water |
| 3 | **Bug Hunt** (new) | Debugging | Puzzles start with a broken program to fix |
| 4 | Magic Blocks | Functions | Magic (a block you define yourself) |
| 5 | **Magic Numbers** (new) | Functions with inputs | Magic *n*, Repeat input |
| 6 | Smart Sprout | Conditions | Repeat until flower, If path ahead/left/right … else |
| 7 | **While Walk** (new) | While loops | Repeat while path ahead/left/right |
| 8 | **Counting Garden** (new) | Variables | Set n, Change n by, Repeat n times |
| 9 | **Garden Helpers** (new) | Events | "When I step on a thirsty sprout" handler |

Sound effects and a calm background tune are synthesized in code, with separate on/off buttons.

Every puzzle has a reference solution, and the tests prove each one solves its puzzle in exactly
the par number of blocks. Stars: 3 at par, 2 when a little over, 1 for any working program.

## Screenshots

Captured from the real Unity build by CI (a Linux player at phone size, 1080 × 2340).

| Home | World map | A loop running | Stars |
|:---:|:---:|:---:|:---:|
| <img src="docs/screenshots/01-home.png" width="200" alt="Home screen with worlds and stars"> | <img src="docs/screenshots/02-world-map.png" width="200" alt="Loop Garden world with puzzle tiles"> | <img src="docs/screenshots/03-loops-running.png" width="200" alt="Sprout running a nested Repeat program"> | <img src="docs/screenshots/04-result.png" width="200" alt="Three-star result card"> |
| **Variables** | **Bug Hunt** | **Events** | **Conditions** |
| <img src="docs/screenshots/05-variables.png" width="200" alt="Counting Garden with the live n badge"> | <img src="docs/screenshots/06-bug-hunt.png" width="200" alt="A buggy starter program to fix"> | <img src="docs/screenshots/07-events.png" width="200" alt="Garden Helpers with Program and On sprout tabs"> | <img src="docs/screenshots/08-conditions.png" width="200" alt="Hedge Maze with Repeat until and If path blocks"> |

To refresh them, run the `CodeSprout Unity` workflow (it needs the Unity licence secrets) and
copy the `codesprout-unity-screenshots` artifact into [docs/screenshots](docs/screenshots).

## Quick start

```bash
# Game rules, no Unity needed (.NET 8 SDK)
dotnet test CoreTests

# Open in Unity Hub with Unity 6000.3.30f1 (Android Build Support), press Play in any scene,
# or build an APK from the menu: CodeSprout ▸ Build Android APK
```

The game builds its whole interface from code (UI Toolkit), so there are no scenes or prefabs to
set up. More detail:

- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): how the code fits together, and the file layout
- [docs/BUILD_AND_DEPLOY.md](docs/BUILD_AND_DEPLOY.md): building locally and in CI, [installing on your phone](docs/BUILD_AND_DEPLOY.md#4-install-on-your-phone), signing, Google Play

Fonts: Nunito, under the SIL Open Font License ([licenses/Nunito-OFL.txt](licenses/Nunito-OFL.txt)).
