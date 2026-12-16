using System;
using System.IO;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Progress;
using NUnit.Framework;

namespace CodeSprout.Tests
{
    public class ProgressTests
    {
        private string dir;

        [SetUp]
        public void SetUp() => dir = Path.Combine(Path.GetTempPath(), "codesprout-tests-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void EverySolutionAndStarterSurvivesTheCodec()
        {
            foreach (var level in LevelCatalog.Levels)
            {
                foreach (var program in new[] { level.Solution, level.Starter })
                {
                    if (program == null) continue;
                    var text = ProgramCodec.Encode(program);
                    var decoded = ProgramCodec.Decode(text);
                    Assert.IsNotNull(decoded, $"{level.Label}: {text}");
                    Assert.AreEqual(text, ProgramCodec.Encode(decoded), level.Label);
                    Assert.AreEqual(program.BlockCount, decoded.BlockCount);
                }
            }
        }

        [Test]
        public void CorruptTextDecodesToNull()
        {
            Assert.IsNull(ProgramCodec.Decode("MMX |  | "));
            Assert.IsNull(ProgramCodec.Decode("P3[M |  | "));
            Assert.IsNull(ProgramCodec.Decode("P1[M] |  | "));
            Assert.IsNull(ProgramCodec.Decode("no separator"));
            Assert.IsNotNull(ProgramCodec.Decode("MM | "), "older two-part saves still load");
        }

        [Test]
        public void StarsKeepTheBestScoreAndPersist()
        {
            var store = new ProgressStore(dir);
            store.RecordSuccess("steps-1", 3);
            store.RecordSuccess("steps-1", 1);
            Assert.AreEqual(3, store.StarsFor("steps-1"));
            Assert.AreEqual(3, new ProgressStore(dir).StarsFor("steps-1"));
        }

        [Test]
        public void ProgramsAreSavedPerLevel()
        {
            var store = new ProgressStore(dir);
            var level = LevelCatalog.Find("events-4");
            store.SaveProgram(level.Id, level.Solution);
            Assert.AreEqual(ProgramCodec.Encode(level.Solution), ProgramCodec.Encode(store.LoadProgram(level.Id)));
            Assert.IsNull(store.LoadProgram("steps-2"));
        }

        [Test]
        public void BadLinesInTheStarsFileAreIgnored()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "stars.txt"), "steps-1=2\nghost=3\nsteps-2=9\ngarbage");
            var store = new ProgressStore(dir);
            Assert.AreEqual(1, store.Stars.Count);
            Assert.AreEqual(2, store.StarsFor("steps-1"));
        }

        [Test]
        public void ResetClearsEverything()
        {
            var store = new ProgressStore(dir);
            store.RecordSuccess("steps-1", 2);
            store.ResetAll();
            Assert.AreEqual(0, store.TotalStars);
            Assert.IsFalse(File.Exists(Path.Combine(dir, "stars.txt")));
        }

        [Test]
        public void LevelsUnlockInOrder()
        {
            var levels = LevelCatalog.Levels;
            var store = new ProgressStore(dir);
            Assert.IsTrue(Unlocks.IsUnlocked(levels[0], store.Stars));
            Assert.IsFalse(Unlocks.IsUnlocked(levels[1], store.Stars));
            store.RecordSuccess(levels[0].Id, 1);
            Assert.IsTrue(Unlocks.IsUnlocked(levels[1], store.Stars));
            Assert.AreEqual(levels[1], Unlocks.NextToPlay(store.Stars));
        }
    }
}
