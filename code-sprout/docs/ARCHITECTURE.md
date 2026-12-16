# CodeSprout: architecture

CodeSprout is an Android app that teaches programming to kids with block-coding puzzles. A child
builds a program from blocks, presses Play, and watches Sprout the robot follow it across a
garden to the flower pot. This document covers the goals behind the design, the system
architecture, how a run works from tap to animation, how data is stored, and the file layout.

For building, testing and releasing, see [BUILD_AND_DEPLOY.md](BUILD_AND_DEPLOY.md).

## 1. Goals and constraints

| Goal | Decision |
|---|---|
| Safe for children | No network permission, no accounts, no ads, no analytics. Everything stays on the device. |
| Rules are provably right | All game logic lives in a pure Kotlin `:core` module. Every level ships with a reference solution, and the tests prove each one is solvable in exactly par blocks with only the blocks that level offers. |
| A program can never hang the app | The interpreter runs the whole program up front with a tick budget, then the UI replays the recorded steps. An endless loop ends as a friendly "I'm tired" message. |
| Children see cause and effect | Each recorded step names the block that caused it, so the running block lights up while Sprout moves. |
| Crisp on every screen, tiny APK | All art (robot, hedges, water, seeds, pot, block pictograms) is drawn in code. The only binary assets are four Nunito font files. |
| Production shaped, no extra weight | MVVM with one-way data flow, manual DI, atomic file writes, R8 for release, CI that tests and builds every PR. |

## 2. System architecture

```mermaid
flowchart TB
    subgraph app [":app (Android, Jetpack Compose)"]
        direction TB
        Nav[CodeSproutNavHost]
        subgraph screens [Screens]
            H[Home<br/>world map]
            W[World<br/>concept card + puzzle grid]
            P[Puzzle<br/>board + editor + palette]
        end
        PVM[ProgressViewModel]
        ZVM[PuzzleViewModel]
        DI[AppContainer<br/>manual DI + appScope]
    end

    subgraph core [":core (pure Kotlin/JVM)"]
        direction TB
        Cat[LevelCatalog<br/>4 worlds, 27 levels]
        Int[Interpreter<br/>program → steps + outcome]
        Ed[EditorState + ProgramEditor<br/>tap-to-build rules]
        Repo[ProgressRepository<br/>stars + saved programs]
        Codec[ProgramCodec<br/>text form of a program]
        Model[Board · Block · Program · Direction]
    end

    Disk[(filesDir/codesprout<br/>stars.txt<br/>programs/*.txt)]

    Nav --> H & W & P
    H & W --> PVM --> Repo
    P --> ZVM
    ZVM --> Ed & Int & Repo & Cat
    PVM & ZVM -.factory.-> DI
    Repo --> Codec --> Disk
    Int & Ed & Cat --> Model
```

### Layers

**`:core`, the domain and data layer (no Android dependencies).**

- `model`: `Board` (parsed from a text map, out of bounds counts as hedge), `Direction`, `Cell`,
  the `Block` sealed interface (Move, TurnLeft, TurnRight, Repeat, RepeatUntilGoal, IfPath,
  CallMagic), and `Program` (a main list plus the Magic function body). `ProgramBuilder` is a
  small DSL used to write level solutions and tests.
- `engine`: `Interpreter` executes a program against a board and returns a `RunResult`: the list
  of `Step`s (each with the block id, what happened, and Sprout's state after it) and an
  `Outcome` (Success, Bumped, MissedSeeds, NotAtGoal, TooManySteps, EmptyProgram).
- `level`: `Level`, `World`, `Concept` and `LevelCatalog`, the single source of all puzzles.
- `editor`: `EditorState` is the immutable editor: program, insertion cursor and selection, with
  one pure function per gesture. `ProgramEditor` does the tree edits underneath.
- `progress`: `ProgressRepository` (best stars per level, last program per level), `ProgramCodec`
  (text form for saving), and `Unlocks` (levels open in order).

**`:app`, the presentation layer.**

- One ViewModel per screen exposes a `StateFlow` and plain intent functions. Screens are split
  into a `Route` (gets the ViewModel and collects state) and a stateless `Screen`.
- `AppContainer` builds the repository and an app-wide `CoroutineScope`, so a save started just
  before the child leaves a puzzle still finishes.
- `ui/components` holds the design system: `Chunky` (the press-down toy button used everywhere),
  block colors and pictograms, the drawn garden art, and stars.

## 3. How a run works

```mermaid
sequenceDiagram
    participant Child
    participant Screen as PuzzleScreen
    participant VM as PuzzleViewModel
    participant Int as Interpreter
    participant Board as BoardView

    Child->>Screen: taps Play
    Screen->>VM: onPrimaryAction()
    VM->>Int: run(program)
    Int-->>VM: RunResult(steps, outcome), instantly
    loop each step, 260 to 520 ms apart
        VM->>Screen: robot state + active block id
        Screen->>Board: animate Sprout, highlight block
    end
    VM->>Screen: Finished(outcome)
    alt Success
        VM->>VM: stars = level.starsFor(blockCount)
        VM-)VM: appScope: recordSuccess + saveProgram
        Screen->>Child: result card with stars
    else Miss
        Screen->>Child: Sprout explains in the speech bubble
    end
```

Rules the interpreter enforces:

- Moving into a hedge, water or the edge stops the run with `Bumped`. Sprout wobbles in place.
- Stepping onto the flower pot with every seed collected ends the run with `Success` right away,
  even in the middle of a loop.
- Every block, loop pass, If check and Magic call costs one tick. Past 2,000 ticks, or 64 nested
  Magic calls, the run ends with `TooManySteps`.
- `heading` counts net quarter turns, so the robot always turns the short way on screen.

Stars: three at or under par, two within `max(2, par / 3)` blocks over par, otherwise one.

## 4. Editing model

The editor is tap based, because small children find drag and drop hard. Blocks go where the
cursor is. A **slot** is any list that can hold blocks: `Main`, `Magic`, a container's `Body`,
or an If's `Otherwise`.

| Gesture | `EditorState` function | Effect |
|---|---|---|
| Tap a palette block | `add(type)` | Inserts at the cursor. A new container moves the cursor inside it. |
| Tap a block | `select(id)` | Selects it (shows ×) and puts the cursor after it. |
| Tap a loop or If header | `selectInside(id)` | Selects it and puts the cursor at the top of its body. |
| Tap a container's closing cap | `select(id)` | Cursor after the whole container. |
| Tap an empty slot or "else" | `focus(slot)` | Cursor at the end of that slot. |
| Tap a Repeat's number / an If's direction | `cycleTimes(id)` / `cycleLook(id)` | 2 to 9, then back to 2 / ahead, left, right. |
| Tap × | `delete(id)` | Removes the block and its contents; the cursor stays valid. |

Any edit returns Sprout to the start, so the board always matches the program. Blocks carry ids
unique within the program, which the run uses to highlight the active block.

## 5. Data and persistence

Files live in `filesDir/codesprout/` and are included in Android backup.

| File | Format | Example |
|---|---|---|
| `stars.txt` | One `levelId=stars` per line, best score kept | `w1-l1=3` |
| `programs/<levelId>.txt` | `ProgramCodec` text: main, ` \| `, Magic body | `P3[MR] \| ` |

Codec letters: `M` move, `L` and `R` turns, `P<n>[…]` repeat, `U[…]` repeat until flower,
`I<A|L|R>[…][…]` if path, `C` Magic call.

Writes go to a temp file and are renamed into place. Loading ignores unknown level ids,
out-of-range stars and programs that don't parse, so a removed level or a corrupt file never
crashes the app. Level ids (`w<world>-l<number>`) are part of saved data: append new levels at
the end of a world, or add a world, rather than renumbering.

## 6. File layout

```
code-sprout/
├── README.md                         What the app teaches, how it plays, quick build
├── docs/
│   ├── ARCHITECTURE.md               This document
│   └── BUILD_AND_DEPLOY.md           Build, test, sign, release, Play Store
├── settings.gradle.kts               Separate Gradle build: includes :core and :app
├── build.gradle.kts                  Plugin declarations only
├── gradle.properties                 JVM args, configuration cache, AndroidX
├── gradle/
│   ├── libs.versions.toml            Version catalog (AGP, Kotlin, Compose BOM, …)
│   └── wrapper/                      Gradle 8.14.3 wrapper
├── gradlew, gradlew.bat
├── licenses/Nunito-OFL.txt           Font license
│
├── core/                             Pure Kotlin, unit tested
│   ├── build.gradle.kts
│   └── src/
│       ├── main/kotlin/com/avgogames/codesprout/core/
│       │   ├── model/
│       │   │   ├── Geometry.kt         Direction (turns), Cell
│       │   │   ├── Board.kt            Tile, Board, text-map parser
│       │   │   ├── Blocks.kt           BlockType, Look, Block, Program
│       │   │   └── ProgramBuilder.kt   program { repeat(3) { move() } } DSL
│       │   ├── engine/
│       │   │   └── Interpreter.kt      RobotState, Step, Outcome, Interpreter
│       │   ├── level/
│       │   │   ├── Level.kt            Level, World, Concept, star rules
│       │   │   └── LevelCatalog.kt     All 27 puzzles with maps and solutions
│       │   ├── editor/
│       │   │   ├── ProgramEditor.kt    Slot, Cursor, pure tree edits
│       │   │   └── EditorState.kt      Tap-to-build editor state machine
│       │   └── progress/
│       │       ├── ProgramCodec.kt     Program ⇄ text
│       │       └── ProgressRepository.kt  Stars, saved programs, Unlocks
│       └── test/kotlin/com/avgogames/codesprout/core/
│           ├── InterpreterTest.kt      Movement, bumps, loops, recursion limits
│           ├── LevelCatalogTest.kt     Every level solvable at par with its palette
│           ├── EditorStateTest.kt      Cursor and selection rules
│           └── ProgressTest.kt         Codec round trips, saving, unlocking
│
└── app/                              Android app
    ├── build.gradle.kts              App id, SDK levels, R8, release signing from secrets
    ├── proguard-rules.pro
    └── src/main/
        ├── AndroidManifest.xml       One activity, portrait, no permissions
        ├── java/com/avgogames/codesprout/
        │   ├── CodeSproutApplication.kt  Holds the AppContainer
        │   ├── MainActivity.kt           Edge to edge, sets the Compose content
        │   ├── di/AppContainer.kt        ProgressRepository + appScope
        │   └── ui/
        │       ├── ViewModelSupport.kt   appContainer() for ViewModel factories
        │       ├── navigation/CodeSproutNavHost.kt  home → world/{i} → puzzle/{id}
        │       ├── theme/Theme.kt        Palette, Nunito type scale, shapes
        │       ├── components/
        │       │   ├── Chunky.kt         Press-down toy button
        │       │   ├── BlockVisuals.kt   Block colors, names, drawn pictograms
        │       │   ├── SproutArt.kt      Robot, seed, flower pot, hedge, water
        │       │   ├── SproutAvatar.kt   Sprout for the speech bubble and dialogs
        │       │   └── Stars.kt          Star row
        │       ├── home/
        │       │   ├── HomeScreen.kt     Title, hero garden, Continue, world cards
        │       │   └── ProgressViewModel.kt  Stars, reset
        │       ├── world/WorldScreen.kt  Concept card and puzzle grid
        │       └── puzzle/
        │           ├── PuzzleViewModel.kt  Editing, playback, scoring, saving
        │           ├── PuzzleScreen.kt     Top bar, speech, board, code panel, palette
        │           ├── BoardView.kt        Animated garden canvas
        │           ├── ProgramView.kt      Program as nested chunky blocks
        │           └── ResultDialog.kt     Stars and Next puzzle
        └── res/
            ├── font/nunito_*.ttf         600, 700, 800, 900 weights
            ├── drawable/ic_launcher_foreground.xml
            ├── mipmap-anydpi-v26/ic_launcher.xml  Adaptive icon
            ├── values/                   strings, colors, window theme
            └── xml/                      Backup rules for codesprout/

.github/workflows/                    (at the repository root)
├── code-sprout.yml                   PR check: tests, debug APK, release build
└── code-sprout-release.yml           Signed APK + AAB, GitHub Release on tags
```

## 7. Extending

- **New level**: add a `level { … }` entry in `LevelCatalog.kt` with the map, starting
  direction, palette, par, optional block limit and a reference solution. Run
  `./gradlew :core:test`; the catalog tests check solvability, par, the palette and the limit.
- **New block**: add it to `BlockType` and `Block`, then handle it in `Interpreter`,
  `ProgramEditor.newBlock`, `ProgramCodec`, `BlockVisuals` and `ProgramView`. The compiler
  points at every `when` that needs a branch.
- **New world**: add a builder function in `LevelCatalog` with its `Concept`, and a color in
  `worldColors`.
