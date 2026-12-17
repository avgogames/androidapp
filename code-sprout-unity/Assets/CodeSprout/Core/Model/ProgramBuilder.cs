using System;
using System.Collections.Generic;

namespace CodeSprout.Core.Model
{
    /// <summary>
    /// A small builder for writing programs in code, used for level solutions and tests:
    /// <code>ProgramBuilder.Build(p => { p.Repeat(3, b => b.Move()); p.Magic(m => m.Move(2)); })</code>
    /// </summary>
    public class BlockListBuilder
    {
        protected readonly Func<long> NextId;
        internal readonly List<Block> Blocks = new List<Block>();

        internal BlockListBuilder(Func<long> nextId)
        {
            NextId = nextId;
        }

        private List<Block> Nested(Action<BlockListBuilder> build)
        {
            var builder = new BlockListBuilder(NextId);
            build?.Invoke(builder);
            return builder.Blocks;
        }

        /// <summary>Adds <paramref name="steps"/> separate Move blocks.</summary>
        public BlockListBuilder Move(int steps = 1)
        {
            for (int i = 0; i < steps; i++) Blocks.Add(new Block(NextId(), BlockType.Move));
            return this;
        }

        public BlockListBuilder Left() { Blocks.Add(new Block(NextId(), BlockType.TurnLeft)); return this; }

        public BlockListBuilder Right() { Blocks.Add(new Block(NextId(), BlockType.TurnRight)); return this; }

        public BlockListBuilder Water() { Blocks.Add(new Block(NextId(), BlockType.Water)); return this; }

        public BlockListBuilder Repeat(int times, Action<BlockListBuilder> body)
        {
            long id = NextId();
            Blocks.Add(new Block(id, BlockType.Repeat, times, body: Nested(body)));
            return this;
        }

        public BlockListBuilder RepeatUntilGoal(Action<BlockListBuilder> body)
        {
            long id = NextId();
            Blocks.Add(new Block(id, BlockType.RepeatUntilGoal, body: Nested(body)));
            return this;
        }

        public BlockListBuilder RepeatWhile(Look look, Action<BlockListBuilder> body)
        {
            long id = NextId();
            Blocks.Add(new Block(id, BlockType.RepeatWhile, look: look, body: Nested(body)));
            return this;
        }

        public BlockListBuilder IfPath(Look look, Action<BlockListBuilder> then, Action<BlockListBuilder> otherwise = null)
        {
            long id = NextId();
            Blocks.Add(new Block(id, BlockType.IfPath, look: look, body: Nested(then), otherwise: Nested(otherwise)));
            return this;
        }

        public BlockListBuilder CallMagic(int input = 2)
        {
            Blocks.Add(new Block(NextId(), BlockType.CallMagic, input));
            return this;
        }

        public BlockListBuilder RepeatInput(Action<BlockListBuilder> body)
        {
            long id = NextId();
            Blocks.Add(new Block(id, BlockType.RepeatInput, body: Nested(body)));
            return this;
        }

        public BlockListBuilder SetCounter(int value)
        {
            Blocks.Add(new Block(NextId(), BlockType.SetCounter, value));
            return this;
        }

        public BlockListBuilder AddCounter(int delta)
        {
            Blocks.Add(new Block(NextId(), BlockType.AddCounter, delta));
            return this;
        }

        public BlockListBuilder RepeatCounter(Action<BlockListBuilder> body)
        {
            long id = NextId();
            Blocks.Add(new Block(id, BlockType.RepeatCounter, body: Nested(body)));
            return this;
        }
    }

    public sealed class ProgramBuilder : BlockListBuilder
    {
        private List<Block> magic = new List<Block>();
        private List<Block> onSprout = new List<Block>();

        private ProgramBuilder(Func<long> nextId) : base(nextId) { }

        /// <summary>Defines the Magic block (function) body.</summary>
        public ProgramBuilder Magic(Action<BlockListBuilder> body)
        {
            var builder = new BlockListBuilder(NextId);
            body(builder);
            magic = builder.Blocks;
            return this;
        }

        /// <summary>Defines what runs whenever Sprout steps onto a dry sprout.</summary>
        public ProgramBuilder OnSprout(Action<BlockListBuilder> body)
        {
            var builder = new BlockListBuilder(NextId);
            body(builder);
            onSprout = builder.Blocks;
            return this;
        }

        public static Program Build(Action<ProgramBuilder> build)
        {
            long next = 1;
            var builder = new ProgramBuilder(() => next++);
            build(builder);
            return new Program(builder.Blocks, builder.magic, builder.onSprout);
        }
    }
}
