using System;

namespace CodeSprout.Core.Model
{
    /// <summary>The four ways Sprout can face. Screen coordinates: x grows right, y grows down.</summary>
    public enum Direction
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3,
    }

    public static class DirectionExtensions
    {
        public static Direction TurnLeft(this Direction d) => (Direction)(((int)d + 3) % 4);

        public static Direction TurnRight(this Direction d) => (Direction)(((int)d + 1) % 4);

        public static int Dx(this Direction d) => d == Direction.Right ? 1 : d == Direction.Left ? -1 : 0;

        public static int Dy(this Direction d) => d == Direction.Down ? 1 : d == Direction.Up ? -1 : 0;

        /// <summary>Clockwise quarter turns from <see cref="Direction.Up"/>.</summary>
        public static int QuarterTurns(this Direction d) => (int)d;
    }

    /// <summary>A square on the board.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Step(Direction d) => new Cell(X + d.Dx(), Y + d.Dy());

        public bool Equals(Cell other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is Cell other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(Cell a, Cell b) => a.Equals(b);

        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        public override string ToString() => $"({X},{Y})";
    }
}
