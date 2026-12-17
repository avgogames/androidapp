using System;
using System.Collections.Generic;
using System.Linq;
using CodeSprout.Core.Model;
using static CodeSprout.Core.Model.BlockType;

namespace CodeSprout.Core.Levels
{
    /// <summary>
    /// Every world and level. Each world teaches one programming idea, in this order: sequences,
    /// loops, debugging, functions, functions with inputs, conditions, while loops, variables,
    /// events. Maps use the legend in <see cref="Board.Parse"/>.
    /// </summary>
    public static class LevelCatalog
    {
        private static readonly Lazy<IReadOnlyList<World>> worlds = new Lazy<IReadOnlyList<World>>(BuildWorlds);
        private static readonly Lazy<IReadOnlyList<Level>> levels =
            new Lazy<IReadOnlyList<Level>>(() => worlds.Value.SelectMany(w => w.Levels).ToList());
        private static readonly Lazy<Dictionary<string, Level>> byId =
            new Lazy<Dictionary<string, Level>>(() => levels.Value.ToDictionary(l => l.Id));

        public static IReadOnlyList<World> Worlds => worlds.Value;

        public static IReadOnlyList<Level> Levels => levels.Value;

        public static Level Find(string id) => id != null && byId.Value.TryGetValue(id, out var level) ? level : null;

        public static Level Next(Level level)
        {
            int index = IndexOf(level);
            return index >= 0 && index + 1 < Levels.Count ? Levels[index + 1] : null;
        }

        public static int IndexOf(Level level)
        {
            for (int i = 0; i < Levels.Count; i++) if (Levels[i] == level) return i;
            return -1;
        }

        private static Program P(Action<ProgramBuilder> build) => ProgramBuilder.Build(build);

        private sealed class WorldBuilder
        {
            private readonly int index;
            private readonly string slug;
            private readonly bool events;
            public readonly List<Level> Levels = new List<Level>();

            public WorldBuilder(int index, string slug, bool events)
            {
                this.index = index;
                this.slug = slug;
                this.events = events;
            }

            public void Add(string title, string story, string hint, Direction facing, BlockType[] palette, int par,
                string[] map, Program solution, int? maxBlocks = null, Program starter = null, bool? usesEvents = null)
            {
                int number = Levels.Count + 1;
                Levels.Add(new Level($"{slug}-{number}", index, number, title, story, hint, Board.Parse(map, facing),
                    palette, par, maxBlocks, solution, starter, usesEvents ?? events));
            }
        }

        private static World MakeWorld(int index, string slug, string title, string tagline, Concept concept,
            Action<WorldBuilder> build, bool events = false)
        {
            var builder = new WorldBuilder(index, slug, events);
            build(builder);
            return new World(index, slug, title, tagline, concept, builder.Levels);
        }

        private static readonly BlockType[] Basic = { Move, TurnLeft, TurnRight };
        private static readonly BlockType[] Loops = { Move, TurnLeft, TurnRight, Repeat };
        private static readonly BlockType[] Magic = { Move, TurnLeft, TurnRight, CallMagic };
        private static readonly BlockType[] MagicLoops = { Move, TurnLeft, TurnRight, Repeat, CallMagic };
        private static readonly BlockType[] MagicInput = { Move, TurnLeft, TurnRight, Repeat, CallMagic, RepeatInput };
        private static readonly BlockType[] SmartBasic = { Move, RepeatUntilGoal };
        private static readonly BlockType[] Smart = { Move, TurnLeft, TurnRight, RepeatUntilGoal, IfPath };
        private static readonly BlockType[] While = { Move, TurnLeft, TurnRight, RepeatWhile };
        private static readonly BlockType[] WhileLoops = { Move, TurnLeft, TurnRight, Repeat, RepeatWhile };
        private static readonly BlockType[] WhileUntil = { Move, TurnLeft, TurnRight, RepeatWhile, RepeatUntilGoal };
        private static readonly BlockType[] Vars = { Move, TurnLeft, TurnRight, SetCounter, AddCounter, RepeatCounter, RepeatUntilGoal };
        private static readonly BlockType[] Helpers = { Move, TurnLeft, TurnRight, Water };
        private static readonly BlockType[] HelpersLoops = { Move, TurnLeft, TurnRight, Water, Repeat };
        private static readonly BlockType[] HelpersSmart = { Move, TurnLeft, TurnRight, Water, RepeatUntilGoal, IfPath };

        /// <summary>Follows any path without forks: straight when possible, else turn toward the path.</summary>
        private static void SmartWalker(BlockListBuilder p) =>
            p.RepeatUntilGoal(r => r.IfPath(Look.Ahead, t => t.Move(), e => e.IfPath(Look.Left, l => l.Left(), rr => rr.Right())));

        private static IReadOnlyList<World> BuildWorlds() => new List<World>
        {
            FirstSteps(), LoopGarden(), BugHunt(), MagicBlocks(), MagicNumbers(),
            SmartSprout(), WhileWalk(), CountingGarden(), GardenHelpers(),
        };

        // ------------------------------------------------------------ 1. Sequences

        private static World FirstSteps() => MakeWorld(0, "steps", "First Steps", "Give Sprout instructions, one at a time.",
            new Concept("Sequences",
                "A program is a list of instructions. Sprout follows them from top to bottom, one at a time, exactly as you wrote them.",
                Move, TurnLeft, TurnRight),
            w =>
            {
                w.Add("Hello, Sprout!", "Hi! I'm Sprout. Can you help me walk to my flower?",
                    "Tap Move four times, then press Play.", Direction.Right, Basic, 4,
                    new[] { "#####", "S...G", "#####" },
                    P(p => p.Move(4)));
                w.Add("Turn the Corner", "The path bends. I need to turn!",
                    "Move twice, turn right, then move twice more.", Direction.Right, Basic, 5,
                    new[] { "#####", "#S..#", "###.#", "###G#", "#####" },
                    P(p => p.Move(2).Right().Move(2)));
                w.Add("Seed Snack", "Yum, seeds! Pick up every seed before you reach the flower.",
                    "Walking over a seed picks it up.", Direction.Right, Basic, 5,
                    new[] { "#####", "#S*.#", "###*#", "###G#", "#####" },
                    P(p => p.Move(2).Right().Move(2)));
                w.Add("Left Is Right Here", "This time the path turns the other way.",
                    "Turn left makes me face up when I'm facing right.", Direction.Right, Basic, 5,
                    new[] { "#####", "###G#", "###.#", "#S.*#", "#####" },
                    P(p => p.Move(2).Left().Move(2)));
                w.Add("Wiggle Walk", "A wiggly path! Right, left, right, left…",
                    "Turns don't move me. They only change the way I face.", Direction.Right, Basic, 11,
                    new[] { "######", "#S.###", "##..##", "###.*#", "####G#", "######" },
                    P(p => p.Move().Right().Move().Left().Move().Right().Move().Left().Move().Right().Move()));
                w.Add("Around the Pond", "I can't swim! Let's walk around the pond.",
                    "Water is like a hedge: I can't walk on it.", Direction.Right, Basic, 10,
                    new[] { "######", "#S..*#", "#~~~.#", "#G...#", "######" },
                    P(p => p.Move(3).Right().Move(2).Right().Move(3)));
                w.Add("Look Up", "Oops, I'm facing the wrong way. Turn me first!",
                    "Look at my eyes to see which way I'm facing.", Direction.Up, Basic, 9,
                    new[] { "#####", "#G*.#", "###.#", "#S..#", "#####" },
                    P(p => p.Right().Move(2).Left().Move(2).Left().Move(2)));
                w.Add("Turn Around", "There's a seed behind a corner. Go get it, then come back!",
                    "Two turns in a row make me face the other way.", Direction.Right, Basic, 8,
                    new[] { "#####", "#*###", "#S.G#", "#####" },
                    P(p => p.Left().Move().Left().Left().Move().Left().Move(2)));
            });

        // ------------------------------------------------------------ 2. Loops

        private static World LoopGarden() => MakeWorld(1, "loops", "Loop Garden", "Do it again, and again, and again.",
            new Concept("Loops",
                "A Repeat block runs the blocks inside it again and again. Instead of seven Move blocks, use one Move inside a Repeat 7.",
                Repeat),
            w =>
            {
                w.Add("The Long Road", "Such a long road! You only have two blocks.",
                    "Put Move inside Repeat, then tap the number until it says 7.", Direction.Right, Loops, 2,
                    new[] { "########", "S......G", "########" },
                    P(p => p.Repeat(7, r => r.Move())), maxBlocks: 2);
                w.Add("Seed Row", "Seeds in a row. A loop can pick them all up.",
                    "Count the squares between me and the flower.", Direction.Right, Loops, 2,
                    new[] { "#######", "S*.*.*G", "#######" },
                    P(p => p.Repeat(6, r => r.Move())), maxBlocks: 3);
                w.Add("Big Steps", "Two straight roads. Two loops!",
                    "One loop for the first road, a turn, then a loop for the second road.", Direction.Right, Loops, 5,
                    new[] { "#######", "#S.*..#", "#####.#", "#####*#", "#####G#", "#######" },
                    P(p => p.Repeat(4, r => r.Move()).Right().Repeat(3, r => r.Move())), maxBlocks: 6);
                w.Add("Down the Stairs", "Step, turn, step, turn… do you see a pattern?",
                    "Find the part that repeats. Put it inside a loop.", Direction.Right, Loops, 6,
                    new[] { "#######", "#S.####", "##..###", "###*.##", "####.G#", "#######" },
                    P(p => p.Repeat(3, r => r.Move().Right().Move().Left()).Move()), maxBlocks: 7);
                w.Add("Up the Hill", "Let's climb! Seeds on every step.",
                    "Move, turn left, move, turn right. Then do it again!", Direction.Right, Loops, 5,
                    new[] { "#######", "#####G#", "####*.#", "###*.##", "##*.###", "#S.####", "#######" },
                    P(p => p.Repeat(4, r => r.Move().Left().Move().Right())), maxBlocks: 6);
                w.Add("Loop in a Loop", "Each step is two squares long now.",
                    "A loop can go inside another loop.", Direction.Right, Loops, 7,
                    new[] { "#######", "#S.*###", "###.###", "###.*.#", "#####.#", "#####G#", "#######" },
                    P(p => p.Repeat(2, r => r.Repeat(2, i => i.Move()).Right().Repeat(2, i => i.Move()).Left())), maxBlocks: 8);
                w.Add("Garden Fence", "Walk along the fence. Every side is the same!",
                    "Walk one side and turn. Repeat that.", Direction.Right, Loops, 4,
                    new[] { "#######", "#S...*#", "#.###.#", "#.###.#", "#.###.#", "#G...*#", "#######" },
                    P(p => p.Repeat(3, r => r.Repeat(4, i => i.Move()).Right())), maxBlocks: 8);
                w.Add("Rows of Seeds", "Time to collect the whole garden, row by row.",
                    "Use a loop for each long row.", Direction.Right, Loops, 12,
                    new[] { "#######", "#S.*.*#", "#*.*..#", "#..*.G#", "#######" },
                    P(p => p.Repeat(4, r => r.Move()).Right().Move().Right()
                        .Repeat(4, r => r.Move()).Left().Move().Left()
                        .Repeat(4, r => r.Move())), maxBlocks: 14);
            });

        // ------------------------------------------------------------ 3. Debugging (new)

        private static World BugHunt() => MakeWorld(2, "bugs", "Bug Hunt", "Find the mistake and fix it.",
            new Concept("Debugging",
                "Even real programmers make mistakes, called bugs. Each puzzle starts with a program that almost works. Press Play, watch where Sprout goes wrong, then fix that block.",
                Repeat),
            w =>
            {
                w.Add("Wrong Turn", "My program has a bug! Press Play and watch where I go wrong.",
                    "One turn is the wrong way. Remove it and add the other turn.", Direction.Right, Loops, 5,
                    new[] { "#####", "#S..#", "###.#", "###G#", "#####" },
                    P(p => p.Move(2).Right().Move(2)),
                    starter: P(p => p.Move(2).Left().Move(2)));
                w.Add("One Step Short", "I stop just before my flower. So close!",
                    "Tap the loop's number to change how many times it repeats.", Direction.Right, Loops, 2,
                    new[] { "######", "S.*..G", "######" },
                    P(p => p.Repeat(5, r => r.Move())),
                    starter: P(p => p.Repeat(4, r => r.Move())));
                w.Add("Out of Order", "All the right blocks, but in the wrong order.",
                    "Should I turn before walking, or after? Tap the turn, remove it, and add it in the right place.",
                    Direction.Down, Loops, 5,
                    new[] { "#####", "#S###", "#.###", "#..*G", "#####" },
                    P(p => p.Repeat(2, r => r.Move()).Left().Repeat(3, r => r.Move())),
                    starter: P(p => p.Left().Repeat(2, r => r.Move()).Repeat(3, r => r.Move())));
                w.Add("Bug in the Loop", "The first step works, then everything goes wrong.",
                    "Look inside the loop. Does every step turn the right way?", Direction.Right, Loops, 6,
                    new[] { "#######", "#S.####", "##..###", "###*.##", "####.G#", "#######" },
                    P(p => p.Repeat(3, r => r.Move().Right().Move().Left()).Move()),
                    starter: P(p => p.Repeat(3, r => r.Move().Right().Move().Right()).Move()));
                w.Add("Too Far", "Bonk! I walk too far and hit a bush.",
                    "Count the squares on the short side of the pond.", Direction.Right, Loops, 8,
                    new[] { "######", "#S..*#", "#~~~.#", "#G...#", "######" },
                    P(p => p.Repeat(3, r => r.Move()).Right().Repeat(2, r => r.Move()).Right().Repeat(3, r => r.Move())),
                    starter: P(p => p.Repeat(3, r => r.Move()).Right().Repeat(3, r => r.Move()).Right().Repeat(3, r => r.Move())));
            });

        // ------------------------------------------------------------ 4. Functions

        private static World MagicBlocks() => MakeWorld(3, "magic", "Magic Blocks", "Teach Sprout a new trick, then use it again.",
            new Concept("Functions",
                "The Magic block is a trick you invent. Put blocks inside it once, then use Magic anywhere to run them all. Programmers call this a function.",
                CallMagic),
            w =>
            {
                w.Add("Your First Trick", "Teach me a trick: walk two squares and turn right.",
                    "Open the Magic tab and build: Move, Move, Turn right. Then use Magic three times.", Direction.Right, Magic, 7,
                    new[] { "#####", "#S.*#", "#G#.#", "#*..#", "#####" },
                    P(p => { p.Magic(m => m.Move(2).Right()); p.CallMagic().CallMagic().CallMagic().Move(); }), maxBlocks: 8);
                w.Add("Step Trick", "Every stair is the same. Make it a trick!",
                    "Magic: Move, Turn left, Move, Turn right.", Direction.Right, Magic, 8,
                    new[] { "#######", "#####G#", "####..#", "###*.##", "##..###", "#S*####", "#######" },
                    P(p => { p.Magic(m => m.Move().Left().Move().Right()); p.CallMagic().CallMagic().CallMagic().CallMagic(); }), maxBlocks: 9);
                w.Add("Hop the Rocks", "Rocks on the road! Teach me how to hop around one.",
                    "Magic: go up, over two squares, and back down. Use it at each rock.", Direction.Right, Magic, 14,
                    new[] { "###########", "##...#...##", "#S.#..*#.G#", "###########" },
                    P(p => { p.Magic(m => m.Left().Move().Right().Move(2).Right().Move().Left()); p.Move().CallMagic().Move(2).CallMagic().Move(); }),
                    maxBlocks: 16);
                w.Add("Flower Beds", "A seed at the end of each path. Fetch them!",
                    "Magic: walk to the end, turn around, walk back. Turn left between trips.", Direction.Up, MagicLoops, 11,
                    new[] { "#######", "###*###", "###.###", "#G.S.*#", "###.###", "###*###", "#######" },
                    P(p =>
                    {
                        p.Magic(m => m.Repeat(2, r => r.Move()).Right().Right().Repeat(2, r => r.Move()));
                        p.Repeat(3, r => r.CallMagic().Left()).Move(2);
                    }), maxBlocks: 16);
                w.Add("Big Flower", "My flower is right here! But first, fetch all four seeds.",
                    "Use your fetching trick inside a loop.", Direction.Up, MagicLoops, 9,
                    new[] { "#########", "####*####", "####.####", "####.####", "#*..@..*#", "####.####", "####.####", "####*####", "#########" },
                    P(p =>
                    {
                        p.Magic(m => m.Repeat(3, r => r.Move()).Right().Right().Repeat(3, r => r.Move()));
                        p.Repeat(4, r => r.CallMagic().Left());
                    }), maxBlocks: 12);
            });

        // ------------------------------------------------------------ 5. Functions with inputs (new)

        private static World MagicNumbers() => MakeWorld(4, "inputs", "Magic Numbers", "Give your trick a number.",
            new Concept("Functions with inputs",
                "A Magic block can take a number, called an input. Inside the trick, \"Repeat input\" repeats as many times as that number. One trick, many sizes!",
                RepeatInput),
            w =>
            {
                w.Add("Shrinking Snail", "Each side is one square shorter: 4, 3, 2, 1.",
                    "Magic: Repeat input { Move }, Turn right. Then use Magic with 4, 3, 2 and 1.", Direction.Right, MagicInput, 7,
                    new[] { "#######", "#S...*#", "#####.#", "###G#.#", "###..*#", "#######" },
                    P(p =>
                    {
                        p.Magic(m => m.RepeatInput(r => r.Move()).Right());
                        p.CallMagic(4).CallMagic(3).CallMagic(2).CallMagic(1);
                    }), maxBlocks: 8);
                w.Add("Long and Short", "A long side, a short side, a long side…",
                    "Magic 4, then Magic 2. Put both inside a Repeat.", Direction.Right, MagicInput, 6,
                    new[] { "#######", "#S...*#", "#G###.#", "#*....#", "#######" },
                    P(p =>
                    {
                        p.Magic(m => m.RepeatInput(r => r.Move()).Right());
                        p.Repeat(2, r => r.CallMagic(4).CallMagic(2));
                    }), maxBlocks: 8);
                w.Add("Big Rock, Small Rock", "One small rock and one big rock. Can one hop trick do both?",
                    "Make the hop go over \"input\" squares. Small rock: 2. Big rock: 3.", Direction.Right, MagicInput, 14,
                    new[] { "############", "##...#....##", "#S.#.*.##.G#", "############" },
                    P(p =>
                    {
                        p.Magic(m => m.Left().Move().Right().RepeatInput(r => r.Move()).Right().Move().Left());
                        p.Move().CallMagic(2).Move(2).CallMagic(3).Move();
                    }), maxBlocks: 16);
                w.Add("Growing Steps", "Steps of 1, then 2, then 3 squares.",
                    "Magic: Repeat input { Move }, Turn right, Repeat input { Move }, Turn left.", Direction.Right, MagicInput, 9,
                    new[] { "#########", "#S.######", "##...####", "####.####", "####.*..#", "#######.#", "#######*#", "#######G#", "#########" },
                    P(p =>
                    {
                        p.Magic(m => m.RepeatInput(r => r.Move()).Right().RepeatInput(r => r.Move()).Left());
                        p.CallMagic(1).CallMagic(2).CallMagic(3);
                    }), maxBlocks: 11);
            });

        // ------------------------------------------------------------ 6. Conditions

        private static World SmartSprout() => MakeWorld(5, "smart", "Smart Sprout", "Sprout looks around and decides.",
            new Concept("Conditions",
                "\"Repeat until flower\" keeps going until Sprout gets there. \"If path\" lets Sprout look first: if there is a path, do one thing, else do another.",
                RepeatUntilGoal, IfPath),
            w =>
            {
                w.Add("Until the Flower", "No counting needed! Keep moving until we get there.",
                    "Put Move inside Repeat until flower.", Direction.Right, SmartBasic, 2,
                    new[] { "#########", "S*..*..*G", "#########" },
                    P(p => p.RepeatUntilGoal(r => r.Move())), maxBlocks: 2);
                w.Add("Snail Shell", "A twisty path. I'll look before I walk.",
                    "If path ahead: Move. Else: Turn right. Put that inside Repeat until flower.", Direction.Right, Smart, 4,
                    new[] { "#######", "#S....#", "#####.#", "#..G#.#", "#.###.#", "#.....#", "#######" },
                    P(p => p.RepeatUntilGoal(r => r.IfPath(Look.Ahead, t => t.Move(), e => e.Right()))), maxBlocks: 5);
                w.Add("Other Way Round", "This shell twists the other way.",
                    "Same idea, but turn left when there is no path ahead.", Direction.Left, Smart, 4,
                    new[] { "#######", "#....S#", "#.#####", "#*#G..#", "#.###.#", "#....*#", "#######" },
                    P(p => p.RepeatUntilGoal(r => r.IfPath(Look.Ahead, t => t.Move(), e => e.Left()))), maxBlocks: 5);
                w.Add("Left or Right?", "Sometimes the path goes left, sometimes right!",
                    "Put an If inside the Else part. Tap \"ahead\" on an If block to make it look left.", Direction.Right, Smart, 6,
                    new[] { "#######", "#S..###", "###.###", "###.*.#", "#####.#", "##G...#", "#######" },
                    P(SmartWalker), maxBlocks: 7);
                w.Add("Hedge Maze", "A maze! Will your smart program still work?",
                    "Your program from the last puzzle might already solve it.", Direction.Down, Smart, 6,
                    new[] { "#######", "#S#G..#", "#.###*#", "#.#...#", "#*#.###", "#...###", "#######" },
                    P(SmartWalker), maxBlocks: 7);
                w.Add("The Grand Maze", "The biggest garden yet. You can do it!",
                    "One smart program can follow any path that has no forks.", Direction.Right, Smart, 6,
                    new[] { "#########", "#S.....*#", "#######.#", "#*......#", "#.#######", "#.....*.#", "#######.#", "#G......#", "#########" },
                    P(SmartWalker), maxBlocks: 7);
            });

        // ------------------------------------------------------------ 7. While loops (new)

        private static World WhileWalk() => MakeWorld(6, "while", "While Walk", "Keep going while something is true.",
            new Concept("While loops",
                "\"Repeat while path\" checks first, then repeats, and stops as soon as the path ends. You don't need to count the squares!",
                RepeatWhile),
            w =>
            {
                w.Add("Walk to the Wall", "Walk until the path ends, turn, and walk again.",
                    "Repeat while path ahead { Move }, Turn right, then the same loop again.", Direction.Right, While, 5,
                    new[] { "########", "#S....*#", "######.#", "######.#", "######G#", "########" },
                    P(p => p.RepeatWhile(Look.Ahead, r => r.Move()).Right().RepeatWhile(Look.Ahead, r => r.Move())), maxBlocks: 5);
                w.Add("Uneven Stairs", "These stairs are all different sizes. Counting won't work!",
                    "Inside a Repeat: walk while you can, turn right, walk while you can, turn left.", Direction.Right, WhileLoops, 7,
                    new[] { "#########", "#S.*#####", "###.#####", "###...*##", "######..#", "#######.#", "#######G#", "#########" },
                    P(p => p.Repeat(3, r => r.RepeatWhile(Look.Ahead, i => i.Move()).Right().RepeatWhile(Look.Ahead, i => i.Move()).Left())),
                    maxBlocks: 8);
                w.Add("Spiral In", "Walk to the end, turn right, and keep doing that until the flower.",
                    "A While loop inside Repeat until flower.", Direction.Right, WhileUntil, 4,
                    new[] { "#########", "#S......#", "#######.#", "#.....#.#", "#.###.#*#", "#*#G..#.#", "#.#####.#", "#.......#", "#########" },
                    P(p => p.RepeatUntilGoal(r => r.RepeatWhile(Look.Ahead, i => i.Move()).Right())), maxBlocks: 5);
                w.Add("Fetch!", "Run to the seed at the end, then run all the way back.",
                    "Walk while you can, turn around, walk while you can.", Direction.Right, While, 6,
                    new[] { "########", "#G.S..*#", "########" },
                    P(p => p.RepeatWhile(Look.Ahead, r => r.Move()).Right().Right().RepeatWhile(Look.Ahead, r => r.Move())), maxBlocks: 7);
            });

        // ------------------------------------------------------------ 8. Variables (new)

        private static World CountingGarden() => MakeWorld(7, "vars", "Counting Garden", "Sprout remembers a number.",
            new Concept("Variables",
                "A variable is a box that holds a number. \"Set n\" puts a number in the box, \"Change n\" makes it bigger or smaller, and \"Repeat n\" uses whatever is in the box right now.",
                SetCounter, AddCounter, RepeatCounter),
            w =>
            {
                w.Add("Count Your Steps", "Both roads are 3 squares long. Remember the 3!",
                    "Set n to 3. Then use Repeat n for both roads.", Direction.Right, Vars, 6,
                    new[] { "######", "#S..*#", "####.#", "####.#", "####G#", "######" },
                    P(p => p.SetCounter(3).RepeatCounter(r => r.Move()).Right().RepeatCounter(r => r.Move())), maxBlocks: 6);
                w.Add("Snail Grows", "Each side is one longer than the last: 1, 2, 3, 4, 5.",
                    "Set n to 1. Repeat until flower { Repeat n { Move }, Turn right, Change n by 1 }.", Direction.Right, Vars, 6,
                    new[] { "########", "#...*.G#", "#.######", "#.#S.###", "#.##.###", "#*...###", "########" },
                    P(p => p.SetCounter(1).RepeatUntilGoal(r => r.RepeatCounter(i => i.Move()).Right().AddCounter(1))), maxBlocks: 8);
                w.Add("Count Down", "Now each side gets shorter: 5, 4, 3, 2, 1.",
                    "Start n at 5 and change it by −1 each time.", Direction.Right, Vars, 6,
                    new[] { "########", "#S....*#", "######.#", "###.G#.#", "###.##.#", "###*...#", "########" },
                    P(p => p.SetCounter(5).RepeatUntilGoal(r => r.RepeatCounter(i => i.Move()).Right().AddCounter(-1))), maxBlocks: 8);
                w.Add("Growing Stairs", "Each step is bigger than the one before.",
                    "Inside the loop: Repeat n { Move }, Turn right, Repeat n { Move }, Turn left, Change n by 1.", Direction.Right, Vars, 9,
                    new[] { "#########", "#S.######", "##.*.####", "####.####", "####....#", "#######*#", "#######.#", "#######G#", "#########" },
                    P(p => p.SetCounter(1).RepeatUntilGoal(r => r.RepeatCounter(i => i.Move()).Right().RepeatCounter(i => i.Move()).Left().AddCounter(1))),
                    maxBlocks: 10);
            });

        // ------------------------------------------------------------ 9. Events (new)

        private static World GardenHelpers() => MakeWorld(8, "events", "Garden Helpers", "Do something whenever it happens.",
            new Concept("Events",
                "An event is something that happens, like stepping on a thirsty sprout. Put blocks under \"When on a sprout\" and they run by themselves every time it happens.",
                Water),
            w =>
            {
                w.Add("Thirsty Sprout", "That little sprout is thirsty! Stand on it and water it.",
                    "Move onto the sprout, use Water, then walk to the flower. Watering the path makes mud!",
                    Direction.Right, Helpers, 5,
                    new[] { "#######", "#S.d.G#", "#######" },
                    P(p => p.Move(2).Water().Move(2)), usesEvents: false);
                w.Add("Sprinkler Walk", "Sprouts here and there. Water each one, but not the path!",
                    "Open the \"When on a sprout\" tab and put Water there. Then just walk.", Direction.Right, HelpersLoops, 3,
                    new[] { "#########", "S.d..dd.G", "#########" },
                    P(p => { p.OnSprout(e => e.Water()); p.Repeat(8, r => r.Move()); }), maxBlocks: 4);
                w.Add("Helpful Climb", "Seeds and sprouts on the stairs.",
                    "Your event waters the sprouts. Your loop climbs the stairs.", Direction.Right, HelpersLoops, 6,
                    new[] { "#######", "#####G#", "####d.#", "###*.##", "##d.###", "#S.####", "#######" },
                    P(p => { p.OnSprout(e => e.Water()); p.Repeat(4, r => r.Move().Left().Move().Right()); }), maxBlocks: 6);
                w.Add("Maze Gardener", "A maze full of thirsty sprouts.",
                    "A smart walking program plus a watering event.", Direction.Down, HelpersSmart, 7,
                    new[] { "#######", "#S#G..#", "#.###d#", "#.#...#", "#d#.###", "#.d.###", "#######" },
                    P(p => { p.OnSprout(e => e.Water()); SmartWalker(p); }), maxBlocks: 8);
                w.Add("The Great Garden", "The whole garden needs us. Let's go, helper!",
                    "Everything you've learned: a smart walker and a watering event.", Direction.Right, HelpersSmart, 7,
                    new[] { "#########", "#S..d..*#", "#######.#", "#*...d..#", "#.#######", "#..d..*.#", "#######.#", "#G...d..#", "#########" },
                    P(p => { p.OnSprout(e => e.Water()); SmartWalker(p); }), maxBlocks: 8);
            }, events: true);
    }
}
