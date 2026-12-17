using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeSprout.Core.Model
{
    /// <summary>Every kind of block a child can place, in palette order.</summary>
    public enum BlockType
    {
        Move,
        TurnLeft,
        TurnRight,
        Water,
        Repeat,
        RepeatUntilGoal,
        RepeatWhile,
        IfPath,
        CallMagic,
        RepeatInput,
        SetCounter,
        AddCounter,
        RepeatCounter,
    }

    /// <summary>Which way an If or While block looks.</summary>
    public enum Look
    {
        Ahead,
        Left,
        Right,
    }

    public static class BlockTypeExtensions
    {
        public static bool IsContainer(this BlockType t) =>
            t == BlockType.Repeat || t == BlockType.RepeatUntilGoal || t == BlockType.RepeatWhile ||
            t == BlockType.IfPath || t == BlockType.RepeatInput || t == BlockType.RepeatCounter;

        public static bool HasElse(this BlockType t) => t == BlockType.IfPath;

        public static bool HasLook(this BlockType t) => t == BlockType.IfPath || t == BlockType.RepeatWhile;

        /// <summary>Default number for blocks that carry one, or 0.</summary>
        public static int DefaultNumber(this BlockType t)
        {
            switch (t)
            {
                case BlockType.Repeat: return 3;
                case BlockType.CallMagic: return 2;
                case BlockType.SetCounter: return 1;
                case BlockType.AddCounter: return 1;
                default: return 0;
            }
        }

        /// <summary>The values a block's number cycles through when tapped, or null if it has none.</summary>
        public static int[] NumberChoices(this BlockType t)
        {
            switch (t)
            {
                case BlockType.Repeat: return new[] { 2, 3, 4, 5, 6, 7, 8, 9 };
                case BlockType.CallMagic: return new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
                case BlockType.SetCounter: return new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
                case BlockType.AddCounter: return new[] { 1, 2, 3, -1, -2, -3 };
                default: return null;
            }
        }

        public static Look Next(this Look look) => (Look)(((int)look + 1) % 3);

        public static Direction Resolve(this Look look, Direction facing) =>
            look == Look.Ahead ? facing : look == Look.Left ? facing.TurnLeft() : facing.TurnRight();
    }

    /// <summary>
    /// One instruction. A single immutable shape covers every kind: <see cref="Number"/> is the repeat
    /// count, magic input, counter value or counter change; <see cref="Look"/> is used by If and While;
    /// <see cref="Body"/> and <see cref="Otherwise"/> hold nested blocks. Ids are unique within a
    /// program so the editor can find a block and the player can highlight it.
    /// </summary>
    public sealed class Block
    {
        private static readonly IReadOnlyList<Block> None = Array.Empty<Block>();

        public long Id { get; }
        public BlockType Type { get; }
        public int Number { get; }
        public Look Look { get; }
        public IReadOnlyList<Block> Body { get; }
        public IReadOnlyList<Block> Otherwise { get; }

        public Block(long id, BlockType type, int number = int.MinValue, Look look = Look.Ahead,
            IReadOnlyList<Block> body = null, IReadOnlyList<Block> otherwise = null)
        {
            Id = id;
            Type = type;
            Number = number == int.MinValue ? type.DefaultNumber() : number;
            var choices = type.NumberChoices();
            if (choices != null && Array.IndexOf(choices, Number) < 0)
                throw new ArgumentException($"{type} cannot hold the number {Number}");
            Look = look;
            Body = body ?? None;
            Otherwise = otherwise ?? None;
        }

        public Block WithNumber(int number) => new Block(Id, Type, number, Look, Body, Otherwise);

        public Block WithLook(Look look) => new Block(Id, Type, Number, look, Body, Otherwise);

        public Block WithBody(IReadOnlyList<Block> body) => new Block(Id, Type, Number, Look, body, Otherwise);

        public Block WithOtherwise(IReadOnlyList<Block> otherwise) => new Block(Id, Type, Number, Look, Body, otherwise);

        /// <summary>The block's number advanced to the next choice, wrapping around.</summary>
        public Block CycleNumber()
        {
            var choices = Type.NumberChoices();
            if (choices == null) return this;
            int index = Array.IndexOf(choices, Number);
            return WithNumber(choices[(index + 1) % choices.Length]);
        }
    }

    /// <summary>
    /// A child's whole program: the main list, the Magic block body (a function), and the
    /// "When on a dry sprout" event handler.
    /// </summary>
    public sealed class Program
    {
        private static readonly IReadOnlyList<Block> None = Array.Empty<Block>();

        public IReadOnlyList<Block> Main { get; }
        public IReadOnlyList<Block> Magic { get; }
        public IReadOnlyList<Block> OnSprout { get; }

        public Program(IReadOnlyList<Block> main = null, IReadOnlyList<Block> magic = null, IReadOnlyList<Block> onSprout = null)
        {
            Main = main ?? None;
            Magic = magic ?? None;
            OnSprout = onSprout ?? None;
        }

        public static readonly Program Empty = new Program();

        public bool IsEmpty => Main.Count == 0;

        /// <summary>Every block counts once, containers included. Stars are scored on this.</summary>
        public int BlockCount => AllBlocks().Count();

        /// <summary>All blocks depth first: main, then magic, then the event handler.</summary>
        public IEnumerable<Block> AllBlocks() => Walk(Main).Concat(Walk(Magic)).Concat(Walk(OnSprout));

        public long MaxId() => AllBlocks().Select(b => b.Id).DefaultIfEmpty(0).Max();

        private static IEnumerable<Block> Walk(IReadOnlyList<Block> list)
        {
            foreach (var block in list)
            {
                yield return block;
                foreach (var child in Walk(block.Body)) yield return child;
                foreach (var child in Walk(block.Otherwise)) yield return child;
            }
        }

        public Program WithMain(IReadOnlyList<Block> main) => new Program(main, Magic, OnSprout);

        public Program WithMagic(IReadOnlyList<Block> magic) => new Program(Main, magic, OnSprout);

        public Program WithOnSprout(IReadOnlyList<Block> onSprout) => new Program(Main, Magic, onSprout);
    }
}
