using System;
using System.Collections.Generic;
using System.Linq;
using CodeSprout.Core.Model;

namespace CodeSprout.Core.Levels
{
    /// <summary>The big idea a world teaches, shown on its intro card.</summary>
    public sealed class Concept
    {
        public string Name { get; }
        public string Explanation { get; }
        public IReadOnlyList<BlockType> NewBlocks { get; }

        public Concept(string name, string explanation, params BlockType[] newBlocks)
        {
            Name = name;
            Explanation = explanation;
            NewBlocks = newBlocks;
        }
    }

    public sealed class World
    {
        public int Index { get; }
        public string Slug { get; }
        public string Title { get; }
        public string Tagline { get; }
        public Concept Concept { get; }
        public IReadOnlyList<Level> Levels { get; }

        public World(int index, string slug, string title, string tagline, Concept concept, IReadOnlyList<Level> levels)
        {
            Index = index;
            Slug = slug;
            Title = title;
            Tagline = tagline;
            Concept = concept;
            Levels = levels;
        }
    }

    /// <summary>
    /// One puzzle. <see cref="Solution"/> is a known-good program the tests use to prove the level
    /// is solvable in exactly <see cref="Par"/> blocks; it is never shown to the child.
    /// </summary>
    public sealed class Level
    {
        public string Id { get; }
        public int WorldIndex { get; }
        public int Number { get; }
        public string Title { get; }

        /// <summary>What Sprout says when the level opens.</summary>
        public string Story { get; }
        public string Hint { get; }
        public Board Board { get; }
        public IReadOnlyList<BlockType> Palette { get; }

        /// <summary>Block count for three stars.</summary>
        public int Par { get; }

        /// <summary>A hard limit that nudges toward the world's idea, or null.</summary>
        public int? MaxBlocks { get; }
        public Program Solution { get; }

        /// <summary>A buggy program the level opens with (Bug Hunt), or null to start empty.</summary>
        public Program Starter { get; }

        public Level(string id, int worldIndex, int number, string title, string story, string hint, Board board,
            IReadOnlyList<BlockType> palette, int par, int? maxBlocks, Program solution, Program starter, bool usesEvents)
        {
            Id = id;
            WorldIndex = worldIndex;
            Number = number;
            Title = title;
            Story = story;
            Hint = hint;
            Board = board;
            Palette = palette;
            Par = par;
            MaxBlocks = maxBlocks;
            Solution = solution;
            Starter = starter;
            UsesEvents = usesEvents;
        }

        public string Label => $"{WorldIndex + 1}-{Number}";

        public bool UsesMagic => Palette.Contains(BlockType.CallMagic);

        /// <summary>Whether the editor shows the "When on a dry sprout" event tab.</summary>
        public bool UsesEvents { get; }

        /// <summary>Stars for a successful program: 3 at par, 2 a little over, otherwise 1.</summary>
        public int StarsFor(int blockCount)
        {
            if (blockCount <= Par) return 3;
            if (blockCount <= Par + Math.Max(2, Par / 3)) return 2;
            return 1;
        }
    }
}
