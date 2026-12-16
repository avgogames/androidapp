using CodeSprout.Core.Model;
using UnityEngine;

namespace CodeSprout.Game.Art
{
    /// <summary>
    /// Hand-drawn vector art built from simple shapes, so it is crisp at any size and needs no
    /// image assets. Each function draws into a square of side <c>s</c> centered on (cx, cy).
    /// </summary>
    public static class SproutArt
    {
        /// <summary>
        /// Sprout from above, facing up before rotation: two treads, a round body, a face screen whose
        /// eyes look where Sprout is heading, and a two-leaf sprout on top.
        /// </summary>
        public static void Robot(Pen pen, float cx, float cy, float s, float rotationDegrees, bool blink = false)
        {
            pen.Ellipse(cx, cy + s * 0.05f, s * 0.36f, s * 0.31f, Palette.Shadow);
            pen.Save();
            pen.Translate(cx, cy);
            pen.Rotate(rotationDegrees);

            pen.RoundRect(-s * 0.40f, -s * 0.30f, s * 0.14f, s * 0.6f, s * 0.06f, Palette.Ink);
            pen.RoundRect(s * 0.26f, -s * 0.30f, s * 0.14f, s * 0.6f, s * 0.06f, Palette.Ink);

            pen.RoundRect(-s * 0.31f, -s * 0.28f, s * 0.62f, s * 0.62f, s * 0.2f, Palette.RobotShade);
            pen.RoundRect(-s * 0.31f, -s * 0.31f, s * 0.62f, s * 0.62f, s * 0.2f, Palette.RobotBody);

            pen.RoundRect(-s * 0.23f, -s * 0.25f, s * 0.46f, s * 0.24f, s * 0.09f, Palette.RobotScreen);
            float eyeY = -s * 0.13f;
            if (blink)
            {
                pen.Line(-s * 0.17f, eyeY, -s * 0.03f, eyeY, Color.white, s * 0.035f);
                pen.Line(s * 0.03f, eyeY, s * 0.17f, eyeY, Color.white, s * 0.035f);
            }
            else
            {
                pen.Circle(-s * 0.1f, eyeY, s * 0.055f, Color.white);
                pen.Circle(s * 0.1f, eyeY, s * 0.055f, Color.white);
            }

            float stemY = s * 0.12f;
            Leaf(pen, 0, stemY, s * 0.2f, -35f, Palette.Leaf);
            Leaf(pen, 0, stemY, s * 0.17f, 35f, Palette.LeafDark);
            pen.Circle(0, stemY, s * 0.03f, Palette.LeafDark);
            pen.Restore();
        }

        private static void Leaf(Pen pen, float bx, float by, float length, float angle, Color color)
        {
            pen.Save();
            pen.Translate(bx, by);
            pen.Rotate(angle);
            pen.Begin();
            pen.MoveTo(0, 0);
            pen.QuadTo(-length * 0.55f, -length * 0.55f, 0, -length);
            pen.QuadTo(length * 0.55f, -length * 0.55f, 0, 0);
            pen.Close();
            pen.Fill(color);
            pen.Restore();
        }

        public static void Seed(Pen pen, float cx, float cy, float s)
        {
            pen.Save();
            pen.Translate(cx, cy);
            pen.Rotate(-25f);
            pen.Ellipse(0, s * 0.03f, s * 0.14f, s * 0.19f, Palette.Shadow);
            pen.Ellipse(0, 0, s * 0.13f, s * 0.18f, Palette.Seed);
            pen.Ellipse(-s * 0.03f, -s * 0.05f, s * 0.04f, s * 0.07f, Palette.SeedLight);
            pen.Restore();
        }

        /// <summary>The goal: a terracotta pot with a flower; <paramref name="sway"/> in −1..1 tilts it.</summary>
        public static void FlowerPot(Pen pen, float cx, float cy, float s, float sway = 0f)
        {
            float top = cy + s * 0.02f;
            pen.Ellipse(cx, cy + s * 0.34f, s * 0.24f, s * 0.06f, Palette.Shadow);
            pen.Begin();
            pen.MoveTo(cx - s * 0.24f, top);
            pen.LineTo(cx + s * 0.24f, top);
            pen.LineTo(cx + s * 0.17f, cy + s * 0.34f);
            pen.LineTo(cx - s * 0.17f, cy + s * 0.34f);
            pen.Close();
            pen.Fill(Palette.Pot);
            pen.RoundRect(cx - s * 0.28f, top - s * 0.06f, s * 0.56f, s * 0.11f, s * 0.04f, Palette.PotDark);

            pen.Save();
            pen.Translate(cx, top);
            pen.Rotate(sway * 6f);
            float headY = -s * 0.22f;
            pen.Line(0, -s * 0.05f, 0, headY, Palette.LeafDark, s * 0.04f);
            Leaf(pen, 0, -s * 0.06f, s * 0.16f, 50f, Palette.Leaf);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                pen.Circle(Mathf.Sin(a) * s * 0.1f, headY - Mathf.Cos(a) * s * 0.1f, s * 0.085f, Palette.Petal);
            }
            pen.Circle(0, headY, s * 0.075f, Palette.PetalCenter);
            pen.Restore();
        }

        /// <summary>A thirsty sprout (drooping, sandy) or a happy watered one (green, upright).</summary>
        public static void Sprout(Pen pen, float cx, float cy, float s, bool watered)
        {
            if (!watered) pen.Ellipse(cx, cy + s * 0.2f, s * 0.28f, s * 0.1f, new Color(Palette.Mud.r, Palette.Mud.g, Palette.Mud.b, 0.25f));
            else pen.Ellipse(cx, cy + s * 0.2f, s * 0.3f, s * 0.11f, new Color(Palette.Water.r, Palette.Water.g, Palette.Water.b, 0.55f));
            var stem = watered ? Palette.LeafDark : Palette.DrySprout;
            var leaf = watered ? Palette.Leaf : Palette.DrySprout;
            float droop = watered ? 0f : 38f;
            pen.Line(cx, cy + s * 0.2f, cx, cy - s * 0.02f, stem, s * 0.05f);
            Leaf(pen, cx, cy - s * 0.0f, s * 0.24f, -55f - droop, leaf);
            Leaf(pen, cx, cy - s * 0.0f, s * 0.22f, 55f + droop, leaf);
            if (watered)
            {
                pen.Circle(cx + s * 0.22f, cy - s * 0.2f, s * 0.035f, Palette.WaterLight);
                pen.Circle(cx - s * 0.24f, cy - s * 0.12f, s * 0.03f, Palette.WaterLight);
            }
        }

        /// <summary>A bush of overlapping circles, lit from the top left. (x, y) is the cell's corner.</summary>
        public static void Hedge(Pen pen, float x, float y, float s)
        {
            pen.RoundRect(x + s * 0.06f, y + s * 0.12f, s * 0.88f, s * 0.84f, s * 0.3f, Palette.HedgeDark);
            pen.Circle(x + s * 0.34f, y + s * 0.42f, s * 0.27f, Palette.Hedge);
            pen.Circle(x + s * 0.66f, y + s * 0.40f, s * 0.25f, Palette.Hedge);
            pen.Circle(x + s * 0.50f, y + s * 0.62f, s * 0.26f, Palette.Hedge);
            pen.Circle(x + s * 0.30f, y + s * 0.32f, s * 0.09f, Palette.HedgeLight);
            pen.Circle(x + s * 0.62f, y + s * 0.30f, s * 0.06f, Palette.HedgeLight);
        }

        public static void Pond(Pen pen, float x, float y, float s)
        {
            pen.RoundRect(x + s * 0.03f, y + s * 0.03f, s * 0.94f, s * 0.94f, s * 0.18f, Palette.Water);
            foreach (var (wy, wx) in new[] { (0.38f, 0.2f), (0.62f, 0.42f) })
            {
                pen.Begin();
                pen.MoveTo(x + s * wx, y + s * wy);
                pen.QuadTo(x + s * (wx + 0.1f), y + s * (wy - 0.08f), x + s * (wx + 0.2f), y + s * wy);
                pen.QuadTo(x + s * (wx + 0.3f), y + s * (wy + 0.08f), x + s * (wx + 0.4f), y + s * wy);
                pen.Stroke(Palette.WaterLight, s * 0.05f);
            }
        }

        public static void Tile(Pen pen, float x, float y, float s)
        {
            float inset = s * 0.05f;
            pen.RoundRect(x + inset, y + inset + s * 0.04f, s - inset * 2, s - inset * 2, s * 0.2f, Palette.SoilEdge);
            pen.RoundRect(x + inset, y + inset, s - inset * 2, s - inset * 2, s * 0.2f, Palette.Soil);
        }

        // ------------------------------------------------------------ block pictograms

        /// <summary>A simple pictogram per block so pre-readers can tell blocks apart. Drawn in a w×w box.</summary>
        public static void Glyph(Pen pen, BlockType type, float w, Color color)
        {
            float sw = w * 0.13f;
            switch (type)
            {
                case BlockType.Move:
                    pen.Line(w * 0.5f, w * 0.86f, w * 0.5f, w * 0.2f, color, sw);
                    ArrowHead(pen, w * 0.5f, w * 0.16f, 0f, w, color, sw);
                    break;
                case BlockType.TurnLeft:
                    TurnArrow(pen, w, color, sw);
                    break;
                case BlockType.TurnRight:
                    pen.Save();
                    pen.Translate(w, 0);
                    pen.Scale(-1, 1);
                    TurnArrow(pen, w, color, sw);
                    pen.Restore();
                    break;
                case BlockType.Repeat:
                    LoopArrow(pen, w, color, sw);
                    break;
                case BlockType.RepeatUntilGoal:
                    LoopArrow(pen, w, color, sw);
                    pen.Circle(w * 0.5f, w * 0.5f, w * 0.1f, color);
                    break;
                case BlockType.RepeatWhile:
                    LoopArrow(pen, w, color, sw);
                    pen.Line(w * 0.5f, w * 0.62f, w * 0.5f, w * 0.38f, color, sw * 0.8f);
                    break;
                case BlockType.IfPath:
                    pen.Line(w * 0.5f, w * 0.88f, w * 0.5f, w * 0.55f, color, sw);
                    pen.Begin();
                    pen.MoveTo(w * 0.22f, w * 0.18f);
                    pen.LineTo(w * 0.5f, w * 0.55f);
                    pen.LineTo(w * 0.78f, w * 0.18f);
                    pen.Stroke(color, sw);
                    break;
                case BlockType.CallMagic:
                    Sparkle(pen, w * 0.46f, w * 0.54f, w * 0.4f, color);
                    pen.Circle(w * 0.84f, w * 0.18f, w * 0.08f, color);
                    break;
                case BlockType.RepeatInput:
                    LoopArrow(pen, w, color, sw);
                    Sparkle(pen, w * 0.5f, w * 0.5f, w * 0.17f, color);
                    break;
                case BlockType.Water:
                    pen.Begin();
                    pen.MoveTo(w * 0.5f, w * 0.12f);
                    pen.CubicTo(w * 0.62f, w * 0.34f, w * 0.8f, w * 0.5f, w * 0.8f, w * 0.64f);
                    pen.CubicTo(w * 0.8f, w * 0.82f, w * 0.66f, w * 0.92f, w * 0.5f, w * 0.92f);
                    pen.CubicTo(w * 0.34f, w * 0.92f, w * 0.2f, w * 0.82f, w * 0.2f, w * 0.64f);
                    pen.CubicTo(w * 0.2f, w * 0.5f, w * 0.38f, w * 0.34f, w * 0.5f, w * 0.12f);
                    pen.Close();
                    pen.Fill(color);
                    break;
                case BlockType.SetCounter:
                case BlockType.AddCounter:
                case BlockType.RepeatCounter:
                    // A little box: the variable.
                    pen.Begin();
                    pen.RoundRectPath(w * 0.18f, w * 0.28f, w * 0.64f, w * 0.56f, w * 0.1f);
                    pen.Stroke(color, sw);
                    pen.Line(w * 0.12f, w * 0.28f, w * 0.88f, w * 0.28f, color, sw);
                    if (type == BlockType.AddCounter)
                    {
                        pen.Line(w * 0.5f, w * 0.42f, w * 0.5f, w * 0.7f, color, sw * 0.8f);
                        pen.Line(w * 0.36f, w * 0.56f, w * 0.64f, w * 0.56f, color, sw * 0.8f);
                    }
                    else if (type == BlockType.RepeatCounter)
                    {
                        pen.Circle(w * 0.5f, w * 0.56f, w * 0.09f, color);
                    }
                    break;
            }
        }

        private static void Sparkle(Pen pen, float cx, float cy, float r, Color color)
        {
            pen.Begin();
            pen.MoveTo(cx, cy - r);
            pen.QuadTo(cx, cy, cx + r, cy);
            pen.QuadTo(cx, cy, cx, cy + r);
            pen.QuadTo(cx, cy, cx - r, cy);
            pen.QuadTo(cx, cy, cx, cy - r);
            pen.Close();
            pen.Fill(color);
        }

        private static void TurnArrow(Pen pen, float w, Color color, float sw)
        {
            pen.Begin();
            pen.MoveTo(w * 0.68f, w * 0.88f);
            pen.LineTo(w * 0.68f, w * 0.52f);
            pen.QuadTo(w * 0.68f, w * 0.3f, w * 0.46f, w * 0.3f);
            pen.LineTo(w * 0.24f, w * 0.3f);
            pen.Stroke(color, sw);
            ArrowHead(pen, w * 0.18f, w * 0.3f, -90f, w, color, sw);
        }

        private static void LoopArrow(Pen pen, float w, Color color, float sw)
        {
            float r = w * 0.34f;
            float c = w * 0.5f;
            pen.Begin();
            const int segments = 24;
            for (int i = 0; i <= segments; i++)
            {
                float a = (-60f + 290f * i / segments) * Mathf.Deg2Rad;
                float x = c + r * Mathf.Cos(a);
                float y = c + r * Mathf.Sin(a);
                if (i == 0) pen.MoveTo(x, y); else pen.LineTo(x, y);
            }
            pen.Stroke(color, sw);
            float end = 230f * Mathf.Deg2Rad;
            ArrowHead(pen, c + r * Mathf.Cos(end), c + r * Mathf.Sin(end), 50f, w, color, sw);
        }

        /// <summary>A "V" arrow head at the tip; <paramref name="pointing"/> is degrees clockwise from up.</summary>
        private static void ArrowHead(Pen pen, float tx, float ty, float pointing, float w, Color color, float sw)
        {
            float h = w * 0.2f;
            float rad = pointing * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            pen.Begin();
            pen.MoveTo(tx + (-h) * cos - h * sin, ty + (-h) * sin + h * cos);
            pen.LineTo(tx, ty);
            pen.MoveTo(tx, ty);
            pen.LineTo(tx + h * cos - h * sin, ty + h * sin + h * cos);
            pen.Stroke(color, sw);
        }
    }
}
