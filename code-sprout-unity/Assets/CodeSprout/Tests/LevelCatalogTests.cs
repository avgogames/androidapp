using System.Linq;
using CodeSprout.Core.Engine;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Model;
using NUnit.Framework;

namespace CodeSprout.Tests
{
    public class LevelCatalogTests
    {
        [Test]
        public void NineWorldsAnd49Levels()
        {
            Assert.AreEqual(9, LevelCatalog.Worlds.Count);
            Assert.AreEqual(49, LevelCatalog.Levels.Count);
            CollectionAssert.AreEqual(
                new[] { "Sequences", "Loops", "Debugging", "Functions", "Functions with inputs", "Conditions", "While loops", "Variables", "Events" },
                LevelCatalog.Worlds.Select(w => w.Concept.Name).ToArray());
        }

        [Test]
        public void IdsAreUnique()
        {
            Assert.AreEqual(LevelCatalog.Levels.Count, LevelCatalog.Levels.Select(l => l.Id).Distinct().Count());
            Assert.AreEqual("steps-1", LevelCatalog.Levels[0].Id);
        }

        [Test]
        public void EveryReferenceSolutionSolvesItsLevel()
        {
            foreach (var level in LevelCatalog.Levels)
            {
                var result = new Interpreter(level.Board).Run(level.Solution);
                Assert.AreEqual(OutcomeKind.Success, result.Outcome.Kind, $"{level.Label} {level.Title}: {result.Outcome}");
            }
        }

        [Test]
        public void EverySolutionIsExactlyParAndWithinTheLimit()
        {
            foreach (var level in LevelCatalog.Levels)
            {
                int count = level.Solution.BlockCount;
                Assert.AreEqual(level.Par, count, $"{level.Label} par");
                Assert.AreEqual(3, level.StarsFor(count));
                if (level.MaxBlocks.HasValue) Assert.LessOrEqual(count, level.MaxBlocks.Value, $"{level.Label} limit");
            }
        }

        [Test]
        public void SolutionsOnlyUseThePalette()
        {
            foreach (var level in LevelCatalog.Levels)
            {
                foreach (var block in level.Solution.AllBlocks())
                    CollectionAssert.Contains(level.Palette, block.Type, $"{level.Label} uses {block.Type}");
            }
        }

        [Test]
        public void EventHandlersOnlyAppearInEventLevels()
        {
            foreach (var level in LevelCatalog.Levels)
            {
                if (level.Solution.OnSprout.Count > 0) Assert.IsTrue(level.UsesEvents, level.Label);
                if (level.Solution.Magic.Count > 0) Assert.IsTrue(level.UsesMagic, level.Label);
            }
        }

        [Test]
        public void BugHuntStartersAreBuggy()
        {
            var bugs = LevelCatalog.Worlds[2];
            foreach (var level in bugs.Levels)
            {
                Assert.IsNotNull(level.Starter, level.Label);
                var outcome = new Interpreter(level.Board).Run(level.Starter).Outcome;
                Assert.AreNotEqual(OutcomeKind.Success, outcome.Kind, $"{level.Label} starter should fail");
            }
            Assert.IsTrue(LevelCatalog.Levels.Where(l => l.WorldIndex != 2).All(l => l.Starter == null));
        }

        [Test]
        public void NextWalksEveryLevelInOrder()
        {
            var level = LevelCatalog.Levels[0];
            int count = 1;
            while ((level = LevelCatalog.Next(level)) != null) count++;
            Assert.AreEqual(LevelCatalog.Levels.Count, count);
        }

        [Test]
        public void WaterWithoutAnEventIsNotEnoughForEventLevels()
        {
            // "Sprinkler Walk": watering on every square makes mud, so the event is needed.
            var level = LevelCatalog.Find("events-2");
            var brute = ProgramBuilder.Build(p => p.Repeat(8, r => r.Move().Water()));
            Assert.AreEqual(OutcomeKind.WastedWater, new Interpreter(level.Board).Run(brute).Outcome.Kind);
        }
    }
}
