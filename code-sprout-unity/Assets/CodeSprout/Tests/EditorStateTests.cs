using System.Linq;
using CodeSprout.Core.Editing;
using CodeSprout.Core.Model;
using NUnit.Framework;

namespace CodeSprout.Tests
{
    public class EditorStateTests
    {
        private static BlockType[] Types(System.Collections.Generic.IReadOnlyList<Block> list) => list.Select(b => b.Type).ToArray();

        [Test]
        public void AddingAppendsAtTheCursor()
        {
            var s = EditorState.Empty.Add(BlockType.Move).Add(BlockType.TurnLeft);
            CollectionAssert.AreEqual(new[] { BlockType.Move, BlockType.TurnLeft }, Types(s.Program.Main));
            Assert.AreEqual(new Cursor(Slot.Main, 2), s.Cursor);
        }

        [Test]
        public void NewContainerMovesTheCursorInside()
        {
            var s = EditorState.Empty.Add(BlockType.RepeatWhile).Add(BlockType.Move);
            var loop = s.Program.Main.Single();
            Assert.AreEqual(1, loop.Body.Count);
            Assert.AreEqual(new Cursor(Slot.Body(loop.Id), 1), s.Cursor);
        }

        [Test]
        public void SelectingPutsTheCursorAfterTheBlock()
        {
            var s = EditorState.Empty.Add(BlockType.Move).Add(BlockType.Move);
            s = s.Select(s.Program.Main[0].Id).Add(BlockType.TurnRight);
            CollectionAssert.AreEqual(new[] { BlockType.Move, BlockType.TurnRight, BlockType.Move }, Types(s.Program.Main));
        }

        [Test]
        public void SelectInsideAimsAtTheTopOfTheBody()
        {
            var s = EditorState.Empty.Add(BlockType.Repeat).Add(BlockType.Move).Focus(Slot.Main);
            long id = s.Program.Main[0].Id;
            s = s.SelectInside(id).Add(BlockType.TurnLeft);
            CollectionAssert.AreEqual(new[] { BlockType.TurnLeft, BlockType.Move }, Types(s.Program.Main[0].Body));
        }

        [Test]
        public void DeletingAContainerHoldingTheCursorMovesItOut()
        {
            var s = EditorState.Empty.Add(BlockType.Move).Add(BlockType.Repeat).Add(BlockType.Move);
            s = s.Delete(s.Program.Main[1].Id);
            Assert.AreEqual(1, s.Program.Main.Count);
            Assert.AreEqual(new Cursor(Slot.Main, 1), s.Cursor);
            Assert.AreEqual(0, s.SelectedId);
        }

        [Test]
        public void DeletingBeforeTheCursorShiftsIt()
        {
            var s = EditorState.Empty.Add(BlockType.Move).Add(BlockType.TurnLeft);
            s = s.Delete(s.Program.Main[0].Id);
            Assert.AreEqual(new Cursor(Slot.Main, 1), s.Cursor);
        }

        [Test]
        public void NumbersCycleThroughTheirChoices()
        {
            var s = EditorState.Empty.Add(BlockType.Repeat);
            long id = s.Program.Main[0].Id;
            var seen = Enumerable.Range(0, 8).Select(_ => (s = s.CycleNumber(id)).Program.Main[0].Number).ToArray();
            CollectionAssert.AreEqual(new[] { 4, 5, 6, 7, 8, 9, 2, 3 }, seen);

            var add = EditorState.Empty.Add(BlockType.AddCounter);
            long addId = add.Program.Main[0].Id;
            var changes = Enumerable.Range(0, 6).Select(_ => (add = add.CycleNumber(addId)).Program.Main[0].Number).ToArray();
            CollectionAssert.AreEqual(new[] { 2, 3, -1, -2, -3, 1 }, changes);
        }

        [Test]
        public void IfCyclesLookAndTakesElseBlocks()
        {
            var s = EditorState.Empty.Add(BlockType.IfPath);
            long id = s.Program.Main[0].Id;
            s = s.CycleLook(id).Focus(Slot.Otherwise(id)).Add(BlockType.TurnRight);
            var block = s.Program.Main[0];
            Assert.AreEqual(Look.Left, block.Look);
            Assert.AreEqual(0, block.Body.Count);
            Assert.AreEqual(BlockType.TurnRight, block.Otherwise.Single().Type);
        }

        [Test]
        public void EachRootIsEditedSeparately()
        {
            var s = EditorState.Empty.Focus(Slot.Magic).Add(BlockType.Repeat).Add(BlockType.Move);
            Assert.AreEqual(Slot.Magic, s.Root);
            s = s.Focus(Slot.OnSprout).Add(BlockType.Water);
            Assert.AreEqual(Slot.OnSprout, s.Root);
            s = s.Focus(Slot.Main).Add(BlockType.CallMagic);
            Assert.AreEqual(Slot.Main, s.Root);
            Assert.AreEqual(4, s.BlockCount);
            s = s.Focus(Slot.Magic).ClearRoot();
            Assert.AreEqual(0, s.Program.Magic.Count);
            Assert.AreEqual(1, s.Program.Main.Count);
            Assert.AreEqual(1, s.Program.OnSprout.Count);
        }

        [Test]
        public void IdsStayUniqueAfterDeletes()
        {
            var s = EditorState.Empty.Add(BlockType.Move).Add(BlockType.Move);
            s = s.Delete(s.Program.Main[0].Id).Add(BlockType.Move).Add(BlockType.Move);
            var ids = s.Program.AllBlocks().Select(b => b.Id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
        }
    }
}
