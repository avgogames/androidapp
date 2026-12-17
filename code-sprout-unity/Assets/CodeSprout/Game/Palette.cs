using CodeSprout.Core.Model;
using UnityEngine;

namespace CodeSprout.Game
{
    /// <summary>
    /// One warm garden palette. Block colors group blocks by idea so children learn to read them:
    /// sky for moving, sun for loops, grape for magic, berry for decisions, teal for variables,
    /// leaf for helping.
    /// </summary>
    public static class Palette
    {
        private static Color Hex(uint rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        public static readonly Color Cream = Hex(0xFFF7EA);
        public static readonly Color CreamDeep = Hex(0xF6EAD3);
        public static readonly Color Card = Hex(0xFFFFFF);
        public static readonly Color Ink = Hex(0x26233A);
        public static readonly Color InkSoft = Hex(0x6E6A86);
        public static readonly Color Line = Hex(0xEDE2CC);
        public static readonly Color Shade = Hex(0x26233A, 0.45f);

        public static readonly Color Leaf = Hex(0x2BB673);
        public static readonly Color LeafDark = Hex(0x168A55);
        public static readonly Color LeafPale = Hex(0xDDF5E6);
        public static readonly Color Sky = Hex(0x3D8BFD);
        public static readonly Color SkyDark = Hex(0x2465CC);
        public static readonly Color Sun = Hex(0xFFA62B);
        public static readonly Color SunDark = Hex(0xD97F00);
        public static readonly Color Grape = Hex(0x9B6BFF);
        public static readonly Color GrapeDark = Hex(0x6E43D6);
        public static readonly Color Berry = Hex(0xFF5D8F);
        public static readonly Color BerryDark = Hex(0xD63A6B);
        public static readonly Color Teal = Hex(0x14B8A6);
        public static readonly Color TealDark = Hex(0x0E8C7E);
        public static readonly Color Coral = Hex(0xFF7A59);
        public static readonly Color CoralDark = Hex(0xD9573A);
        public static readonly Color Stop = Hex(0xFF6B5B);
        public static readonly Color StopDark = Hex(0xD9493A);
        public static readonly Color Gold = Hex(0xFFC83D);
        public static readonly Color GoldDark = Hex(0xE0A100);
        public static readonly Color StarEmpty = Hex(0xE9DFCB);

        // Board
        public static readonly Color Grass = Hex(0xBFE8A8);
        public static readonly Color GrassDot = Hex(0xADDD94);
        public static readonly Color Soil = Hex(0xF5DCA8);
        public static readonly Color SoilEdge = Hex(0xE5C485);
        public static readonly Color Hedge = Hex(0x3E9E5C);
        public static readonly Color HedgeLight = Hex(0x5DBB76);
        public static readonly Color HedgeDark = Hex(0x2D7B45);
        public static readonly Color Water = Hex(0x6CC6F2);
        public static readonly Color WaterLight = Hex(0xB2E3FA);
        public static readonly Color Seed = Hex(0x9A6332);
        public static readonly Color SeedLight = Hex(0xC98E55);
        public static readonly Color Pot = Hex(0xE2725B);
        public static readonly Color PotDark = Hex(0xB9533F);
        public static readonly Color Petal = Hex(0xFF8FB1);
        public static readonly Color PetalCenter = Hex(0xFFD166);
        public static readonly Color DrySprout = Hex(0xC7A15A);
        public static readonly Color Mud = Hex(0x8B6A4E);
        public static readonly Color RobotBody = Hex(0xF7FBF9);
        public static readonly Color RobotShade = Hex(0xCFE3D9);
        public static readonly Color RobotScreen = Hex(0x1E6B47);
        public static readonly Color Shadow = new Color(0, 0, 0, 0.13f);

        public struct Pair
        {
            public Color Face;
            public Color Underside;

            public Pair(Color face, Color underside)
            {
                Face = face;
                Underside = underside;
            }
        }

        public static Pair ForBlock(BlockType type)
        {
            switch (type)
            {
                case BlockType.Move:
                case BlockType.TurnLeft:
                case BlockType.TurnRight:
                    return new Pair(Sky, SkyDark);
                case BlockType.Water:
                    return new Pair(Leaf, LeafDark);
                case BlockType.Repeat:
                case BlockType.RepeatUntilGoal:
                case BlockType.RepeatWhile:
                    return new Pair(Sun, SunDark);
                case BlockType.IfPath:
                    return new Pair(Berry, BerryDark);
                case BlockType.CallMagic:
                case BlockType.RepeatInput:
                    return new Pair(Grape, GrapeDark);
                default:
                    return new Pair(Teal, TealDark);
            }
        }

        /// <summary>Each world wears the color of the idea it introduces.</summary>
        public static Pair ForWorld(int index)
        {
            switch (index)
            {
                case 0: return new Pair(Sky, SkyDark);
                case 1: return new Pair(Sun, SunDark);
                case 2: return new Pair(Coral, CoralDark);
                case 3: return new Pair(Grape, GrapeDark);
                case 4: return new Pair(Grape, GrapeDark);
                case 5: return new Pair(Berry, BerryDark);
                case 6: return new Pair(Sun, SunDark);
                case 7: return new Pair(Teal, TealDark);
                default: return new Pair(Leaf, LeafDark);
            }
        }
    }
}
