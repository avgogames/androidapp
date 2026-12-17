using System.Collections.Generic;
using CodeSprout.Core.Model;

namespace CodeSprout.Core.Engine
{
    /// <summary>Where Sprout is, and what it has done so far.</summary>
    public sealed class RobotState
    {
        public Cell Cell { get; }
        public Direction Facing { get; }

        /// <summary>Net quarter turns since the start (right +1, left −1), so the UI turns the short way.</summary>
        public int Heading { get; }

        public IReadOnlyCollection<Cell> Collected => collected;
        public IReadOnlyCollection<Cell> Watered => watered;

        /// <summary>The value of the counter variable.</summary>
        public int Counter { get; }

        private readonly HashSet<Cell> collected;
        private readonly HashSet<Cell> watered;

        public RobotState(Cell cell, Direction facing, int heading, HashSet<Cell> collected, HashSet<Cell> watered, int counter)
        {
            Cell = cell;
            Facing = facing;
            Heading = heading;
            this.collected = collected;
            this.watered = watered;
            Counter = counter;
        }

        public bool HasCollected(Cell c) => collected.Contains(c);

        public bool HasWatered(Cell c) => watered.Contains(c);

        internal RobotState MoveTo(Cell cell, Cell? seed)
        {
            var nextCollected = collected;
            if (seed.HasValue)
            {
                nextCollected = new HashSet<Cell>(collected) { seed.Value };
            }
            return new RobotState(cell, Facing, Heading, nextCollected, watered, Counter);
        }

        internal RobotState Turn(bool right) =>
            new RobotState(Cell, right ? Facing.TurnRight() : Facing.TurnLeft(), Heading + (right ? 1 : -1), collected, watered, Counter);

        internal RobotState WaterHere() =>
            new RobotState(Cell, Facing, Heading, collected, new HashSet<Cell>(watered) { Cell }, Counter);

        internal RobotState WithCounter(int value) =>
            new RobotState(Cell, Facing, Heading, collected, watered, value);
    }

    public enum StepKind
    {
        Move,
        TurnLeft,
        TurnRight,
        Water,
        /// <summary>An If or While block looked around; see <see cref="Step.PathFound"/>.</summary>
        Check,
        /// <summary>A Magic block was called.</summary>
        Call,
        /// <summary>The counter changed.</summary>
        Counter,
        /// <summary>Stepping on a dry sprout started the event handler.</summary>
        Event,
        /// <summary>Sprout tried to walk into a hedge or water and stayed put.</summary>
        Bump,
    }

    /// <summary>One visible thing that happened, for the player to animate.</summary>
    public sealed class Step
    {
        public long BlockId { get; }
        public StepKind Kind { get; }
        public RobotState State { get; }
        public bool PickedSeed { get; }
        public bool PathFound { get; }

        public Step(long blockId, StepKind kind, RobotState state, bool pickedSeed = false, bool pathFound = false)
        {
            BlockId = blockId;
            Kind = kind;
            State = state;
            PickedSeed = pickedSeed;
            PathFound = pathFound;
        }
    }

    public enum OutcomeKind
    {
        Success,
        Bumped,
        /// <summary>Ended on the flower pot, but seeds or dry sprouts are left.</summary>
        AtGoalUnfinished,
        /// <summary>Ended somewhere other than the flower pot.</summary>
        NotAtGoal,
        /// <summary>Watered a square with no dry sprout on it.</summary>
        WastedWater,
        /// <summary>A loop or Magic block kept going too long.</summary>
        TooManySteps,
        EmptyProgram,
    }

    public sealed class Outcome
    {
        public OutcomeKind Kind { get; }
        public Tile BumpedInto { get; }
        public int SeedsLeft { get; }
        public int SproutsLeft { get; }

        public Outcome(OutcomeKind kind, Tile bumpedInto = Tile.Hedge, int seedsLeft = 0, int sproutsLeft = 0)
        {
            Kind = kind;
            BumpedInto = bumpedInto;
            SeedsLeft = seedsLeft;
            SproutsLeft = sproutsLeft;
        }

        public bool IsSuccess => Kind == OutcomeKind.Success;

        public override string ToString() => $"{Kind} (seeds left {SeedsLeft}, sprouts left {SproutsLeft})";
    }

    public sealed class RunResult
    {
        public RobotState Initial { get; }
        public IReadOnlyList<Step> Steps { get; }
        public Outcome Outcome { get; }

        public RunResult(RobotState initial, IReadOnlyList<Step> steps, Outcome outcome)
        {
            Initial = initial;
            Steps = steps;
            Outcome = outcome;
        }

        public RobotState Final => Steps.Count > 0 ? Steps[Steps.Count - 1].State : Initial;
    }

    /// <summary>
    /// Runs a <see cref="Program"/> on a <see cref="Board"/> and records every step. A run is pure and
    /// finishes instantly; the game replays the steps at a child-friendly pace.
    ///
    /// Every block, loop pass, check and call costs a tick, so a loop that never ends stops with
    /// <see cref="OutcomeKind.TooManySteps"/> instead of hanging.
    /// </summary>
    public sealed class Interpreter
    {
        public const int MaxTicks = 3000;
        public const int MaxCallDepth = 64;

        private readonly Board board;

        public Interpreter(Board board)
        {
            this.board = board;
        }

        public RobotState InitialState() =>
            new RobotState(board.Start, board.StartFacing, 0, new HashSet<Cell>(), new HashSet<Cell>(), 0);

        public RunResult Run(Program program)
        {
            var initial = InitialState();
            if (program.IsEmpty) return new RunResult(initial, new List<Step>(), new Outcome(OutcomeKind.EmptyProgram));
            var machine = new Machine(board, program, initial);
            machine.RunList(program.Main, 0, 0);
            var state = machine.State;
            int seedsLeft = board.Seeds.Count - state.Collected.Count;
            int sproutsLeft = board.DrySprouts.Count - state.Watered.Count;
            var outcome = machine.Outcome ?? new Outcome(
                state.Cell == board.Goal ? OutcomeKind.AtGoalUnfinished : OutcomeKind.NotAtGoal,
                seedsLeft: seedsLeft,
                sproutsLeft: sproutsLeft);
            return new RunResult(initial, machine.Steps, outcome);
        }

        private sealed class Machine
        {
            private readonly Board board;
            private readonly Program program;
            private int ticks;
            private bool inHandler;

            public RobotState State;
            public readonly List<Step> Steps = new List<Step>();
            public Outcome Outcome;

            public Machine(Board board, Program program, RobotState initial)
            {
                this.board = board;
                this.program = program;
                State = initial;
            }

            private bool Halted => Outcome != null;

            private bool Tick()
            {
                ticks++;
                if (ticks > MaxTicks && Outcome == null) Outcome = new Outcome(OutcomeKind.TooManySteps);
                return !Halted;
            }

            /// <param name="input">The number passed to the innermost Magic call (0 outside Magic).</param>
            public void RunList(IReadOnlyList<Block> list, int depth, int input)
            {
                foreach (var block in list)
                {
                    if (Halted) return;
                    Run(block, depth, input);
                }
            }

            private void Run(Block block, int depth, int input)
            {
                if (!Tick()) return;
                switch (block.Type)
                {
                    case BlockType.Move:
                        Move(block, depth, input);
                        break;
                    case BlockType.TurnLeft:
                        State = State.Turn(right: false);
                        Steps.Add(new Step(block.Id, StepKind.TurnLeft, State));
                        break;
                    case BlockType.TurnRight:
                        State = State.Turn(right: true);
                        Steps.Add(new Step(block.Id, StepKind.TurnRight, State));
                        break;
                    case BlockType.Water:
                        Water(block);
                        break;
                    case BlockType.Repeat:
                        Loop(block.Body, block.Number, depth, input);
                        break;
                    case BlockType.RepeatInput:
                        Loop(block.Body, input, depth, input);
                        break;
                    case BlockType.RepeatCounter:
                        Loop(block.Body, State.Counter, depth, input);
                        break;
                    case BlockType.RepeatUntilGoal:
                        while (!Halted)
                        {
                            if (!Tick()) return;
                            RunList(block.Body, depth, input);
                        }
                        break;
                    case BlockType.RepeatWhile:
                        while (!Halted && Check(block))
                        {
                            if (!Tick()) return;
                            RunList(block.Body, depth, input);
                        }
                        break;
                    case BlockType.IfPath:
                        RunList(Check(block) ? block.Body : block.Otherwise, depth, input);
                        break;
                    case BlockType.CallMagic:
                        if (depth >= MaxCallDepth)
                        {
                            Outcome = new Outcome(OutcomeKind.TooManySteps);
                            return;
                        }
                        Steps.Add(new Step(block.Id, StepKind.Call, State));
                        RunList(program.Magic, depth + 1, block.Number);
                        break;
                    case BlockType.SetCounter:
                        State = State.WithCounter(block.Number);
                        Steps.Add(new Step(block.Id, StepKind.Counter, State));
                        break;
                    case BlockType.AddCounter:
                        State = State.WithCounter(System.Math.Max(0, State.Counter + block.Number));
                        Steps.Add(new Step(block.Id, StepKind.Counter, State));
                        break;
                }
            }

            private void Loop(IReadOnlyList<Block> body, int times, int depth, int input)
            {
                for (int i = 0; i < times; i++)
                {
                    if (!Tick()) return;
                    RunList(body, depth, input);
                }
            }

            private bool Check(Block block)
            {
                var looked = State.Cell.Step(block.Look.Resolve(State.Facing));
                bool open = board.IsWalkable(looked);
                Steps.Add(new Step(block.Id, StepKind.Check, State, pathFound: open));
                return open;
            }

            private void Move(Block block, int depth, int input)
            {
                var target = State.Cell.Step(State.Facing);
                if (!board.IsWalkable(target))
                {
                    Steps.Add(new Step(block.Id, StepKind.Bump, State));
                    Outcome = new Outcome(OutcomeKind.Bumped, board.TileAt(target));
                    return;
                }
                bool seed = board.HasSeed(target) && !State.HasCollected(target);
                State = State.MoveTo(target, seed ? target : (Cell?)null);
                Steps.Add(new Step(block.Id, StepKind.Move, State, pickedSeed: seed));
                if (CheckDone()) return;

                // Event: arriving on a dry sprout runs the handler, once per arrival, never re-entrant.
                if (!inHandler && program.OnSprout.Count > 0 && board.HasDrySprout(target) && !State.HasWatered(target))
                {
                    inHandler = true;
                    Steps.Add(new Step(block.Id, StepKind.Event, State));
                    RunList(program.OnSprout, depth, input);
                    inHandler = false;
                }
            }

            private void Water(Block block)
            {
                var here = State.Cell;
                if (!board.HasDrySprout(here) || State.HasWatered(here))
                {
                    Steps.Add(new Step(block.Id, StepKind.Water, State));
                    Outcome = new Outcome(OutcomeKind.WastedWater);
                    return;
                }
                State = State.WaterHere();
                Steps.Add(new Step(block.Id, StepKind.Water, State));
                CheckDone();
            }

            private bool CheckDone()
            {
                if (State.Cell == board.Goal &&
                    State.Collected.Count == board.Seeds.Count &&
                    State.Watered.Count == board.DrySprouts.Count)
                {
                    Outcome = new Outcome(OutcomeKind.Success);
                    return true;
                }
                return false;
            }
        }
    }
}
