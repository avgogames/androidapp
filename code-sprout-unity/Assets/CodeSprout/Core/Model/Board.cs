using System;
using System.Collections.Generic;

namespace CodeSprout.Core.Model
{
    /// <summary>What a square of the garden is made of. Only <see cref="Path"/> can be walked on.</summary>
    public enum Tile
    {
        Path,
        Hedge,
        Water,
    }

    /// <summary>
    /// An immutable puzzle board. Everything outside the grid counts as hedge, so maps need no
    /// border row.
    /// </summary>
    public sealed class Board
    {
        private readonly Tile[] tiles;

        public int Width { get; }
        public int Height { get; }
        public Cell Start { get; }
        public Direction StartFacing { get; }
        public Cell Goal { get; }

        /// <summary>Seeds Sprout picks up by walking over them.</summary>
        public IReadOnlyCollection<Cell> Seeds { get; }

        /// <summary>Dry sprouts that need a Water block while Sprout stands on them.</summary>
        public IReadOnlyCollection<Cell> DrySprouts { get; }

        private readonly HashSet<Cell> seedSet;
        private readonly HashSet<Cell> sproutSet;

        private Board(int width, int height, Tile[] tiles, Cell start, Direction facing, Cell goal,
            HashSet<Cell> seeds, HashSet<Cell> sprouts)
        {
            Width = width;
            Height = height;
            this.tiles = tiles;
            Start = start;
            StartFacing = facing;
            Goal = goal;
            seedSet = seeds;
            sproutSet = sprouts;
            Seeds = seeds;
            DrySprouts = sprouts;
        }

        public bool Contains(Cell c) => c.X >= 0 && c.X < Width && c.Y >= 0 && c.Y < Height;

        public Tile TileAt(Cell c) => Contains(c) ? tiles[c.Y * Width + c.X] : Tile.Hedge;

        public bool IsWalkable(Cell c) => TileAt(c) == Tile.Path;

        public bool HasSeed(Cell c) => seedSet.Contains(c);

        public bool HasDrySprout(Cell c) => sproutSet.Contains(c);

        /// <summary>
        /// Parses a text map, one string per row, all the same length:
        /// <c>.</c> path, <c>#</c> hedge, <c>~</c> water, <c>S</c> start, <c>G</c> goal (flower pot),
        /// <c>*</c> seed, <c>d</c> dry sprout, <c>@</c> start and goal on the same square.
        /// </summary>
        public static Board Parse(IReadOnlyList<string> rows, Direction facing)
        {
            if (rows == null || rows.Count == 0) throw new ArgumentException("Map has no rows");
            int width = rows[0].Length;
            Cell? start = null;
            Cell? goal = null;
            var seeds = new HashSet<Cell>();
            var sprouts = new HashSet<Cell>();
            var tiles = new Tile[width * rows.Count];
            for (int y = 0; y < rows.Count; y++)
            {
                if (rows[y].Length != width) throw new ArgumentException("All map rows must have the same length");
                for (int x = 0; x < width; x++)
                {
                    var cell = new Cell(x, y);
                    Tile tile;
                    switch (rows[y][x])
                    {
                        case '#': tile = Tile.Hedge; break;
                        case '~': tile = Tile.Water; break;
                        case '.': tile = Tile.Path; break;
                        case 'S': tile = Tile.Path; start = cell; break;
                        case 'G': tile = Tile.Path; goal = cell; break;
                        case '@': tile = Tile.Path; start = cell; goal = cell; break;
                        case '*': tile = Tile.Path; seeds.Add(cell); break;
                        case 'd': tile = Tile.Path; sprouts.Add(cell); break;
                        default: throw new ArgumentException($"Unknown map character '{rows[y][x]}' at {cell}");
                    }
                    tiles[y * width + x] = tile;
                }
            }
            if (start == null) throw new ArgumentException("Map has no start (S or @)");
            if (goal == null) throw new ArgumentException("Map has no goal (G or @)");
            return new Board(width, rows.Count, tiles, start.Value, facing, goal.Value, seeds, sprouts);
        }
    }
}
