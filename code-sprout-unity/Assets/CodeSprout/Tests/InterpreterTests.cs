using System.Linq;
using CodeSprout.Core.Engine;
using CodeSprout.Core.Model;
using NUnit.Framework;

namespace CodeSprout.Tests
{
    public class InterpreterTests
    {
        private static Board Corridor => Board.Parse(new[] { "S.*.G" }, Direction.Right);

        private static RunResult Run(Board board, System.Action<ProgramBuilder> build) =>
            new Interpreter(board).Run(ProgramBuilder.Build(build));

        [Test]
        public void ReachingTheGoalWithEverythingDoneSucceedsAndStops()
        {
            var result = Run(Corridor, p => p.Move(4).Left());
            Assert.AreEqual(OutcomeKind.Success, result.Outcome.Kind);
            Assert.AreEqual(4, result.Steps.Count);
            Assert.IsTrue(result.Steps[1].PickedSeed);
        }

        [Test]
        public void WalkingOffTheBoardBumps()
        {
            var result = Run(Corridor, p => p.Left().Move());
            Assert.AreEqual(OutcomeKind.Bumped, result.Outcome.Kind);
            Assert.AreEqual(Tile.Hedge, result.Outcome.BumpedInto);
            Assert.AreEqual(StepKind.Bump, result.Steps.Last().Kind);
        }

        [Test]
        public void WaterIsReportedAsTheBumpedTile()
        {
            var board = Board.Parse(new[] { "S~G" }, Direction.Right);
            Assert.AreEqual(Tile.Water, Run(board, p => p.Move()).Outcome.BumpedInto);
        }

        [Test]
        public void EndingOnTheGoalWithSeedsLeftIsUnfinished()
        {
            var board = Board.Parse(new[] { "*S.G" }, Direction.Right);
            var outcome = Run(board, p => p.Move(2)).Outcome;
            Assert.AreEqual(OutcomeKind.AtGoalUnfinished, outcome.Kind);
            Assert.AreEqual(1, outcome.SeedsLeft);
        }

        [Test]
        public void StoppingShortIsNotAtGoal()
        {
            var outcome = Run(Corridor, p => p.Move()).Outcome;
            Assert.AreEqual(OutcomeKind.NotAtGoal, outcome.Kind);
            Assert.AreEqual(1, outcome.SeedsLeft);
        }

        [Test]
        public void EmptyProgram() =>
            Assert.AreEqual(OutcomeKind.EmptyProgram, new Interpreter(Corridor).Run(Program.Empty).Outcome.Kind);

        [Test]
        public void ForeverLoopsEndAsTooManySteps()
        {
            Assert.AreEqual(OutcomeKind.TooManySteps, Run(Corridor, p => p.RepeatUntilGoal(r => { })).Outcome.Kind);
            Assert.AreEqual(OutcomeKind.TooManySteps, Run(Corridor, p => p.RepeatUntilGoal(r => r.Left())).Outcome.Kind);
            Assert.AreEqual(OutcomeKind.TooManySteps, Run(Corridor, p => { p.Magic(m => m.CallMagic()); p.CallMagic(); }).Outcome.Kind);
        }

        [Test]
        public void IfLooksRelativeToFacing()
        {
            var board = Board.Parse(new[] { "#G#", "#S#" }, Direction.Right);
            var result = Run(board, p => p.IfPath(Look.Left, t => t.Left().Move(), e => e.Right()));
            Assert.AreEqual(OutcomeKind.Success, result.Outcome.Kind);
            Assert.IsTrue(result.Steps[0].PathFound);
        }

        [Test]
        public void WhileStopsWhenThePathEnds()
        {
            var board = Board.Parse(new[] { "S...#", "###.G" }, Direction.Right);
            var result = Run(board, p => p.RepeatWhile(Look.Ahead, r => r.Move()));
            Assert.AreEqual(new Cell(3, 0), result.Final.Cell);
            Assert.AreEqual(OutcomeKind.NotAtGoal, result.Outcome.Kind);
        }

        [Test]
        public void WhileWithAFalseConditionRunsZeroTimes()
        {
            var board = Board.Parse(new[] { "S#G" }, Direction.Right);
            var result = Run(board, p => p.RepeatWhile(Look.Ahead, r => r.Move()));
            Assert.AreEqual(1, result.Steps.Count);
            Assert.AreEqual(StepKind.Check, result.Steps[0].Kind);
        }

        [Test]
        public void MagicInputDrivesRepeatInput()
        {
            var board = Board.Parse(new[] { "S....G" }, Direction.Right);
            var result = Run(board, p => { p.Magic(m => m.RepeatInput(r => r.Move())); p.CallMagic(2).CallMagic(3); });
            Assert.AreEqual(OutcomeKind.Success, result.Outcome.Kind);
        }

        [Test]
        public void RepeatInputOutsideMagicRunsZeroTimes()
        {
            var result = Run(Corridor, p => p.RepeatInput(r => r.Move()));
            Assert.AreEqual(new Cell(0, 0), result.Final.Cell);
        }

        [Test]
        public void CounterCanBeSetChangedAndUsed()
        {
            var board = Board.Parse(new[] { "S.....G" }, Direction.Right);
            var result = Run(board, p => p.SetCounter(2).RepeatCounter(r => r.Move()).AddCounter(2).RepeatCounter(r => r.Move()));
            Assert.AreEqual(OutcomeKind.Success, result.Outcome.Kind);
            Assert.AreEqual(4, result.Final.Counter);
        }

        [Test]
        public void CounterNeverGoesBelowZero()
        {
            var result = Run(Corridor, p => p.SetCounter(1).AddCounter(-3));
            Assert.AreEqual(0, result.Final.Counter);
        }

        [Test]
        public void WateringADrySproutCountsAndWateringPathIsWasted()
        {
            var board = Board.Parse(new[] { "SdG" }, Direction.Right);
            Assert.AreEqual(OutcomeKind.Success, Run(board, p => p.Move().Water().Move()).Outcome.Kind);
            Assert.AreEqual(OutcomeKind.WastedWater, Run(board, p => p.Water()).Outcome.Kind);
            var unfinished = Run(board, p => p.Move(2)).Outcome;
            Assert.AreEqual(OutcomeKind.AtGoalUnfinished, unfinished.Kind);
            Assert.AreEqual(1, unfinished.SproutsLeft);
        }

        [Test]
        public void EventRunsOnArrivalAtEachDrySprout()
        {
            var board = Board.Parse(new[] { "Sd.dG" }, Direction.Right);
            var result = Run(board, p => { p.OnSprout(e => e.Water()); p.Repeat(4, r => r.Move()); });
            Assert.AreEqual(OutcomeKind.Success, result.Outcome.Kind);
            Assert.AreEqual(2, result.Steps.Count(s => s.Kind == StepKind.Event));
        }

        [Test]
        public void EventHandlerIsNotReentrant()
        {
            // The handler moves onto another sprout; that arrival must not start a second handler.
            var board = Board.Parse(new[] { "SddG" }, Direction.Right);
            var result = Run(board, p => { p.OnSprout(e => e.Water().Move()); p.Move(); });
            Assert.AreEqual(1, result.Steps.Count(s => s.Kind == StepKind.Event));
        }

        [Test]
        public void HeadingCountsNetQuarterTurns()
        {
            var result = Run(Corridor, p => p.Left().Left().Left());
            Assert.AreEqual(-3, result.Final.Heading);
            Assert.AreEqual(Direction.Down, result.Final.Facing);
        }
    }
}
