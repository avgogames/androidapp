# CodeSprout Unity: architecture

## The big picture

```
┌─────────────────────────── CodeSprout.Game (Unity) ───────────────────────────┐
│  GameApp (MonoBehaviour)  ─ boots itself, owns the UI Toolkit panel and screens │
│     HomeScreen · WorldScreen · PuzzleScreen (+ hint and result cards)          │
│     BoardElement / Art / Pen  ─ every picture is drawn with Painter2D          │
└───────────────┬───────────────────────────────────────────────▲───────────────┘
                │ taps: Add, Select, Delete, Play …              │ Changed / Succeeded events
┌───────────────▼────────────── CodeSprout.Core (plain C#) ──────┴───────────────┐
│  PuzzleSession ─ one puzzle being played: editor state + playback clock        │
│     EditorState / ProgramEditor   Interpreter        LevelCatalog              │
│     (tap-to-build program tree)   (step trace)       (9 worlds, 49 levels)     │
│  ProgressStore + ProgramCodec ─ stars and saved programs as small text files   │
└────────────────────────────────────────────────────────────────────────────────┘
```

The rule that shapes everything: **Core knows nothing about Unity.** Its assembly definition sets
`noEngineReferences`, so it compiles with plain .NET and is tested with `dotnet test` in about a
second. The Game layer only draws state and forwards taps.

## Core (`Assets/CodeSprout/Core`)

| Area | Files | What it does |
|------|-------|--------------|
| Model | `Geometry.cs`, `Board.cs`, `Blocks.cs`, `ProgramBuilder.cs` | Directions and cells; boards parsed from ASCII maps; immutable `Block` trees; a fluent builder for solutions and tests |
| Engine | `Interpreter.cs` | Runs a `Program` on a `Board` and returns every step (move, turn, water, check, call, counter, event, bump) plus an `Outcome` |
| Levels | `Level.cs`, `LevelCatalog.cs` | Worlds, levels, star rules; all 49 puzzles with maps, hints, palettes and reference solutions |
| Editing | `ProgramEditor.cs`, `EditorState.cs` | Slots (Main, Magic, On sprout, block bodies, else) and a cursor; insert, select, delete, cycle numbers and directions |
| Play | `PuzzleSession.cs` | Editing → Running → Finished; turns the step trace into timed animation frames |
| Progress | `ProgressStore.cs`, `ProgramCodec.cs` | Saves stars and each puzzle's program; unlock rules |

### How a program runs

1. The child presses Play. `PuzzleSession` asks the `Interpreter` for the full trace up front.
2. The interpreter walks the block tree. Loops, Magic calls, conditions and counters each emit a
   short "check" step, so kids can see the block light up even when Sprout doesn't move.
3. Runs stop on success (on the pot with every seed collected and every sprout watered), on a
   bump, on wasted water, or after 3,000 ticks (infinite loops end politely).
4. `Tick(dt)` advances one step every 0.42 s (quick steps 0.26 s). The board eases Sprout between
   the previous and current state; the active block is highlighted in the program.

### The five new ideas, in rules

- **Debugging**: a level may carry a `Starter` program with a bug. Clear becomes Restart, which
  restores it. Tests check every starter fails and every fix succeeds.
- **Functions with inputs**: `CallMagic` carries a number; inside Magic, `RepeatInput` repeats by
  the innermost call's input.
- **While loops**: `RepeatWhile(look)` checks the path before each pass, so it may run zero times.
- **Variables**: one counter `n`. `SetCounter`, `AddCounter` (never below 0) and `RepeatCounter`,
  which reads `n` when the loop starts. The puzzle shows `n` live in a teal badge.
- **Events**: the On sprout handler runs each time Sprout steps onto a thirsty sprout. It is not
  re-entrant, and watering anything already wet is a mistake, so brute force can't win.

## Game (`Assets/CodeSprout/Game`)

- `GameApp` creates itself with `[RuntimeInitializeOnLoadMethod]`, adds a camera, makes
  `PanelSettings` at runtime (reference size 400 × 860, match width), and keeps a screen stack.
  It pads for the safe area and maps Android Back to the top screen, then the stack.
- Screens subclass `GameScreen` and build their `VisualElement` trees in code with the small
  helpers in `Ui.cs` (`Row`, `Column`, `Text`, `Pad`, `Radius`, `OnTap` …).
- `Chunky` is the tactile button used everywhere: a coloured face over a darker underside that
  presses down on touch.
- Art (`Pen.cs`, `SproutArt.cs`) is vector drawing through `Painter2D`, so it is sharp on any
  screen and needs no textures. Block colours follow the idea: blue moves, orange loops, purple
  Magic, pink conditions, teal variables, green water and events.
- `PuzzleScreen` subscribes to `PuzzleSession.Changed` and re-renders the program only when the
  editor state or highlighted block changes. `ProgramEdited` saves the program; `Succeeded`
  records stars and shows the result card.

## Saves

`Application.persistentDataPath/codesprout/` holds `stars.txt` (`level-id=stars`) and
`programs/<level-id>.txt`, written atomically. Programs use a compact text form, for example
`P4[MR] | MM | W` (main | magic | on sprout). Unknown ids or broken files are ignored, never fatal.

## File layout

```
code-sprout-unity/
├── Assets/CodeSprout/
│   ├── Core/                    Plain C# game rules (CodeSprout.Core.asmdef, no UnityEngine)
│   │   ├── Model/               Geometry, Board, Blocks, ProgramBuilder
│   │   ├── Engine/              Interpreter
│   │   ├── Levels/              Level, LevelCatalog (all 49 puzzles)
│   │   ├── Editing/             ProgramEditor, EditorState
│   │   ├── Play/                PuzzleSession
│   │   └── Progress/            ProgressStore, ProgramCodec
│   ├── Game/                    Unity layer (CodeSprout.Game.asmdef)
│   │   ├── GameApp.cs           Bootstrap, panel, navigation, overlays
│   │   ├── Palette.cs           Colours
│   │   ├── Art/                 Pen (Painter2D wrapper), SproutArt (robot, tiles, block glyphs)
│   │   └── UI/                  Ui helpers, Widgets, Words, BoardElement, Home/World/Puzzle screens
│   ├── Editor/                  BuildScript (command-line and menu Android build)
│   ├── Tests/                   NUnit tests, run by Unity's Test Runner and by CoreTests
│   └── Resources/               Nunito fonts, CodeSproutTheme.tss
├── CoreTests/                   .NET 8 test project that compiles Core + Tests without Unity
├── Tools/CompileCheck/          Compiles Core/Game/Editor against real Unity DLLs (CI)
├── Packages/manifest.json       Built-in modules + Test Framework only
├── ProjectSettings/             ProjectVersion.txt (Unity creates the rest on first open)
├── docs/                        This file and BUILD_AND_DEPLOY.md
└── licenses/                    Nunito OFL
```

## Adding a puzzle

1. Add a `Level` in `LevelCatalog.cs`: an ASCII map (`.` path, `#` hedge, `~` water, `S` start,
   `G` goal, `*` seed, `d` thirsty sprout), a palette, par, and a reference solution.
2. Run `dotnet test CoreTests`. It fails if the solution doesn't solve the map at exactly par,
   exceeds the block limit, or uses a block missing from the palette.
