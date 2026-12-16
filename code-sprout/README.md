# CodeSprout

An Android app that teaches programming to kids (about ages 5 to 10) through puzzles. Children
snap together blocks to guide Sprout, a little garden robot, across the board to its flower
pot, picking up seeds on the way. Built with Kotlin and Jetpack Compose.

## What children learn

| World | Idea | New blocks | Puzzles |
|---|---|---|---|
| 1. First Steps | **Sequences**: instructions run in order | Move, Turn left, Turn right | 8 |
| 2. Loop Garden | **Loops**: do it again without more blocks | Repeat *n* times | 8 |
| 3. Magic Blocks | **Functions**: name a trick, reuse it | Magic (a function with its own editor tab) | 5 |
| 4. Smart Sprout | **Conditions**: look, then decide | Repeat until flower, If path ahead/left/right … else | 6 |

Each world opens with a short concept card. Every puzzle has a story line, a hint, and a star
score: three stars for solving it in the fewest blocks (par). Puzzles that teach loops or
functions set a block limit, so the new idea is the way through. Bumping into a bush, stopping
short, leaving seeds behind, or looping forever each get a friendly message instead of a bare
"wrong".

## How it plays

- **Tap to build.** Tap a palette block to drop it where the green cursor blinks. A new loop or
  If moves the cursor inside it. Tap a block to select it (and remove it with ×), tap a loop's
  header to add at its top, tap its closing cap to add after it.
- **Tap to tune.** Tap a Repeat's number to cycle 2 to 9; tap an If's "ahead" to look left or
  right.
- **Watch it run.** Play animates Sprout step by step and lights up the running block, so
  children can see which instruction did what. Stop and Try again reset the board.
- **Progress saves automatically**: stars per puzzle and the last program for each puzzle.
  Puzzles unlock in order.

## Build

Requirements: JDK 17 and the Android SDK (API 36).

```sh
cd code-sprout
./gradlew :core:test          # interpreter, all 27 levels, editor, saving
./gradlew :app:assembleDebug  # app/build/outputs/apk/debug/app-debug.apk
```

GitHub Actions (`.github/workflows/code-sprout.yml`) runs both on every pull request that touches
this folder and attaches the debug APK to the run.

## Docs

- [Architecture and file layout](docs/ARCHITECTURE.md)
- [Build and deploy](docs/BUILD_AND_DEPLOY.md): local builds, CI, signing, releases, Google Play

## Modules

| Module | Contents |
|---|---|
| `:core` | Pure Kotlin. `model` (board, blocks, program DSL), `engine` (interpreter that records every step), `level` (the 27 puzzles), `editor` (tap-to-build editing rules), `progress` (stars, saved programs, unlocking). |
| `:app` | Compose UI: home with world map, world screen with concept card and puzzle grid, puzzle screen with animated board, program editor and palette. |

Every level ships with a reference solution, and the tests prove each one solves its level in
exactly par blocks within the limit, using only the blocks the level offers. To add a level,
add a `level { … }` entry in `LevelCatalog.kt` with its map, palette, par and solution; the
tests check the rest.

## Design notes

- All art (Sprout, hedges, water, seeds, flower pot, block pictograms) is drawn in code, so
  there are no image assets and it stays sharp at any size.
- Block colors group blocks by idea and stay the same everywhere: blue moves, orange loops,
  purple magic, pink decisions. Each world uses the color of the block it introduces.
- Text uses Nunito (SIL Open Font License, see `licenses/Nunito-OFL.txt`).
