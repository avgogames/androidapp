using CodeSprout.Core.Engine;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Model;
using CodeSprout.Core.Play;
using NUnit.Framework;

namespace CodeSprout.Tests
{
    public class PuzzleSessionTests
    {
        private static void RunToEnd(PuzzleSession session)
        {
            for (int i = 0; i < 10000 && session.Phase == Phase.Running; i++) session.Tick(0.1f);
        }

        [Test]
        public void PlayingTheSolutionSucceedsWithThreeStars()
        {
            var level = LevelCatalog.Find("loops-1");
            var session = new PuzzleSession(level, level.Solution);
            int earned = 0;
            session.Succeeded += s => earned = s;
            session.Primary();
            Assert.AreEqual(Phase.Running, session.Phase);
            RunToEnd(session);
            Assert.AreEqual(Phase.Finished, session.Phase);
            Assert.IsTrue(session.Outcome.IsSuccess);
            Assert.AreEqual(3, earned);
        }

        [Test]
        public void LoadingTheSolutionOverABuggyStarterSolves()
        {
            // The screenshot tour does exactly this for every level it shows.
            foreach (var id in new[] { "loops-6", "vars-2", "events-5", "smart-5" })
            {
                var level = LevelCatalog.Find(id);
                var session = new PuzzleSession(level, null);
                Program saved = null;
                session.ProgramEdited += p => saved = p;
                session.Load(level.Solution);
                Assert.AreSame(level.Solution, saved, id);
                session.Primary();
                RunToEnd(session);
                Assert.IsTrue(session.Outcome.IsSuccess, id);
            }
            Assert.IsNotNull(LevelCatalog.Find("bugs-4").Starter);
        }

        [Test]
        public void ActiveBlockFollowsTheRun()
        {
            var level = LevelCatalog.Find("steps-1");
            var session = new PuzzleSession(level, level.Solution);
            session.Primary();
            Assert.AreEqual(level.Solution.Main[0].Id, session.ActiveBlockId);
            session.Tick(PuzzleSession.StepSeconds + 0.01f);
            Assert.AreEqual(level.Solution.Main[1].Id, session.ActiveBlockId);
        }

        [Test]
        public void EditsAreIgnoredWhileRunningAndResetTheBoardAfterwards()
        {
            var level = LevelCatalog.Find("steps-1");
            var session = new PuzzleSession(level, null);
            session.Add(BlockType.Move);
            session.Primary();
            session.Add(BlockType.Move);
            Assert.AreEqual(1, session.BlockCount);
            RunToEnd(session);
            Assert.AreEqual(OutcomeKind.NotAtGoal, session.Outcome.Kind);
            session.Add(BlockType.Move);
            Assert.AreEqual(Phase.Editing, session.Phase);
            Assert.AreEqual(level.Board.Start, session.Robot.Cell);
        }

        [Test]
        public void BlockLimitStopsAdding()
        {
            var level = LevelCatalog.Find("loops-1");
            var session = new PuzzleSession(level, null);
            session.Add(BlockType.Move);
            session.Add(BlockType.Move);
            session.Add(BlockType.Move);
            Assert.AreEqual(2, session.BlockCount);
            Assert.IsTrue(session.AtLimit);
        }

        [Test]
        public void BugHuntOpensWithTheStarterAndClearRestoresIt()
        {
            var level = LevelCatalog.Find("bugs-1");
            var session = new PuzzleSession(level, null);
            Assert.AreEqual(level.Starter.BlockCount, session.BlockCount);
            session.Delete(session.Editor.Program.Main[0].Id);
            session.Clear();
            Assert.AreEqual(level.Starter.BlockCount, session.BlockCount);
        }

        [Test]
        public void EditsReportTheNewProgramForSaving()
        {
            var session = new PuzzleSession(LevelCatalog.Levels[0], null);
            Program saved = null;
            session.ProgramEdited += p => saved = p;
            session.Add(BlockType.Move);
            Assert.AreEqual(1, saved.BlockCount);
            saved = null;
            session.Select(session.Editor.Program.Main[0].Id);
            Assert.IsNull(saved, "selection alone does not save");
        }
    }
}
