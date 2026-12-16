using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game.Art
{
    /// <summary>
    /// A thin layer over <see cref="Painter2D"/> that adds a transform stack (translate, rotate,
    /// scale) and the shapes the art needs: circles, ellipses and rounded rectangles. All drawing
    /// code works in its own local units and lets the pen place it.
    /// </summary>
    public sealed class Pen
    {
        private readonly Painter2D p;
        private Matrix4x4 m = Matrix4x4.identity;
        private readonly Stack<Matrix4x4> saved = new Stack<Matrix4x4>();

        public Pen(Painter2D painter)
        {
            p = painter;
        }

        public void Save() => saved.Push(m);

        public void Restore() => m = saved.Pop();

        public void Translate(float x, float y) => m *= Matrix4x4.Translate(new Vector3(x, y, 0));

        public void Rotate(float degrees) => m *= Matrix4x4.Rotate(Quaternion.Euler(0, 0, degrees));

        public void Scale(float sx, float sy) => m *= Matrix4x4.Scale(new Vector3(sx, sy, 1));

        private Vector2 T(float x, float y)
        {
            var v = m.MultiplyPoint3x4(new Vector3(x, y, 0));
            return new Vector2(v.x, v.y);
        }

        private float S => new Vector2(m.m00, m.m10).magnitude;

        public void Begin() => p.BeginPath();

        public void MoveTo(float x, float y) => p.MoveTo(T(x, y));

        public void LineTo(float x, float y) => p.LineTo(T(x, y));

        public void QuadTo(float cx, float cy, float x, float y) => p.QuadraticCurveTo(T(cx, cy), T(x, y));

        public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) =>
            p.BezierCurveTo(T(c1x, c1y), T(c2x, c2y), T(x, y));

        public void Close() => p.ClosePath();

        public void Fill(Color color)
        {
            p.fillColor = color;
            p.Fill(FillRule.NonZero);
        }

        public void Stroke(Color color, float width, LineCap cap = LineCap.Round)
        {
            p.strokeColor = color;
            p.lineWidth = width * S;
            p.lineCap = cap;
            p.lineJoin = LineJoin.Round;
            p.Stroke();
        }

        /// <summary>An ellipse path made of four cubic curves, so it rotates and scales correctly.</summary>
        public void EllipsePath(float cx, float cy, float rx, float ry)
        {
            const float k = 0.5522848f;
            MoveTo(cx + rx, cy);
            CubicTo(cx + rx, cy + ry * k, cx + rx * k, cy + ry, cx, cy + ry);
            CubicTo(cx - rx * k, cy + ry, cx - rx, cy + ry * k, cx - rx, cy);
            CubicTo(cx - rx, cy - ry * k, cx - rx * k, cy - ry, cx, cy - ry);
            CubicTo(cx + rx * k, cy - ry, cx + rx, cy - ry * k, cx + rx, cy);
            Close();
        }

        public void Circle(float cx, float cy, float r, Color color)
        {
            Begin();
            EllipsePath(cx, cy, r, r);
            Fill(color);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color color)
        {
            Begin();
            EllipsePath(cx, cy, rx, ry);
            Fill(color);
        }

        public void RoundRectPath(float x, float y, float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2);
            const float k = 0.5522848f;
            MoveTo(x + r, y);
            LineTo(x + w - r, y);
            CubicTo(x + w - r + r * k, y, x + w, y + r - r * k, x + w, y + r);
            LineTo(x + w, y + h - r);
            CubicTo(x + w, y + h - r + r * k, x + w - r + r * k, y + h, x + w - r, y + h);
            LineTo(x + r, y + h);
            CubicTo(x + r - r * k, y + h, x, y + h - r + r * k, x, y + h - r);
            LineTo(x, y + r);
            CubicTo(x, y + r - r * k, x + r - r * k, y, x + r, y);
            Close();
        }

        public void RoundRect(float x, float y, float w, float h, float r, Color color)
        {
            Begin();
            RoundRectPath(x, y, w, h, r);
            Fill(color);
        }

        public void Line(float x1, float y1, float x2, float y2, Color color, float width)
        {
            Begin();
            MoveTo(x1, y1);
            LineTo(x2, y2);
            Stroke(color, width);
        }
    }
}
