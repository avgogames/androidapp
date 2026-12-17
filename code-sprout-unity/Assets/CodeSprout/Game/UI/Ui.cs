using System;
using CodeSprout.Core.Model;
using CodeSprout.Game.Art;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game.UI
{
    public enum Weight
    {
        SemiBold,
        Bold,
        ExtraBold,
        Black,
    }

    /// <summary>
    /// Small builders and style helpers. All styling is set from code, so the compiler checks it and
    /// the look lives next to the layout it belongs to. Sizes are in panel units (about 1 dp).
    /// </summary>
    public static class Ui
    {
        private static readonly Font[] fonts = new Font[4];

        public static Font FontFor(Weight weight)
        {
            int i = (int)weight;
            if (fonts[i] == null)
            {
                fonts[i] = Resources.Load<Font>("Fonts/Nunito-" + weight);
            }
            return fonts[i];
        }

        public static Label Text(string text, float size, Weight weight, Color color, bool wrap = false)
        {
            var label = new Label(text);
            label.Style(size, weight, color);
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0;
            label.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }

        public static T Style<T>(this T label, float size, Weight weight, Color color) where T : TextElement
        {
            var font = FontFor(weight);
            if (font != null) label.style.unityFontDefinition = FontDefinition.FromFont(font);
            label.style.fontSize = size;
            label.style.color = color;
            return label;
        }

        public static VisualElement Row(float gap = 0)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            if (gap > 0) row.AddToClassList("gap");
            return row;
        }

        public static VisualElement Column()
        {
            var column = new VisualElement();
            column.style.flexDirection = FlexDirection.Column;
            return column;
        }

        public static VisualElement Spacer(float size)
        {
            var spacer = new VisualElement();
            spacer.style.width = size;
            spacer.style.height = size;
            spacer.style.flexShrink = 0;
            spacer.pickingMode = PickingMode.Ignore;
            return spacer;
        }

        public static VisualElement Flex()
        {
            var flex = new VisualElement();
            flex.style.flexGrow = 1;
            flex.pickingMode = PickingMode.Ignore;
            return flex;
        }

        public static T Pad<T>(this T e, float all) where T : VisualElement => e.Pad(all, all, all, all);

        public static T Pad<T>(this T e, float horizontal, float vertical) where T : VisualElement =>
            e.Pad(horizontal, vertical, horizontal, vertical);

        public static T Pad<T>(this T e, float left, float top, float right, float bottom) where T : VisualElement
        {
            e.style.paddingLeft = left;
            e.style.paddingTop = top;
            e.style.paddingRight = right;
            e.style.paddingBottom = bottom;
            return e;
        }

        public static T Margin<T>(this T e, float left, float top, float right, float bottom) where T : VisualElement
        {
            e.style.marginLeft = left;
            e.style.marginTop = top;
            e.style.marginRight = right;
            e.style.marginBottom = bottom;
            return e;
        }

        public static T Radius<T>(this T e, float r) where T : VisualElement => e.Radius(r, r, r, r);

        public static T Radius<T>(this T e, float topLeft, float topRight, float bottomRight, float bottomLeft) where T : VisualElement
        {
            e.style.borderTopLeftRadius = topLeft;
            e.style.borderTopRightRadius = topRight;
            e.style.borderBottomRightRadius = bottomRight;
            e.style.borderBottomLeftRadius = bottomLeft;
            return e;
        }

        public static T Border<T>(this T e, float width, Color color) where T : VisualElement
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = width;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = color;
            return e;
        }

        public static T Bg<T>(this T e, Color color) where T : VisualElement
        {
            e.style.backgroundColor = color;
            return e;
        }

        public static T Size<T>(this T e, float width, float height) where T : VisualElement
        {
            e.style.width = width;
            e.style.height = height;
            e.style.flexShrink = 0;
            return e;
        }

        public static T Gap<T>(this T row, float gap) where T : VisualElement
        {
            // UI Toolkit has no gap property: give every child but the first a leading margin.
            bool horizontal = row.resolvedStyle.flexDirection == FlexDirection.Row || row.style.flexDirection == FlexDirection.Row;
            for (int i = 1; i < row.childCount; i++)
            {
                if (horizontal) row[i].style.marginLeft = gap;
                else row[i].style.marginTop = gap;
            }
            return row;
        }

        /// <summary>Makes any element tappable.</summary>
        public static T OnTap<T>(this T e, Action action) where T : VisualElement
        {
            e.AddManipulator(new Clickable(action));
            return e;
        }

        public static Color Washed(Color c) => new Color(c.r * 0.35f + 0.6f, c.g * 0.35f + 0.6f, c.b * 0.35f + 0.6f, c.a);
    }

    /// <summary>An element that draws itself with a <see cref="Pen"/>, sized by layout.</summary>
    public class ArtElement : VisualElement
    {
        private Action<Pen, Rect> draw;

        public ArtElement(Action<Pen, Rect> draw)
        {
            this.draw = draw;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += ctx =>
            {
                var rect = contentRect;
                if (rect.width <= 0 || rect.height <= 0 || this.draw == null) return;
                this.draw(new Pen(ctx.painter2D), rect);
            };
        }

        public void SetDraw(Action<Pen, Rect> next)
        {
            draw = next;
            MarkDirtyRepaint();
        }
    }

    public static class Art
    {
        public static ArtElement Glyph(BlockType type, float size, Color color) =>
            new ArtElement((pen, r) => SproutArt.Glyph(pen, type, r.width, color)).Size(size, size);

        public static ArtElement Robot(float size, float rotation = 0) =>
            new ArtElement((pen, r) => SproutArt.Robot(pen, r.width / 2, r.height / 2, Mathf.Min(r.width, r.height), rotation)).Size(size, size);

        public static ArtElement Icon(Action<Pen, float, Color> icon, float size, Color color) =>
            new ArtElement((pen, r) => icon(pen, r.width, color)).Size(size, size);

        public static VisualElement Stars(int earned, float size, float gap = 1)
        {
            var row = Ui.Row();
            for (int i = 1; i <= 3; i++)
            {
                var star = Icon(Icons.Star, size, i <= earned ? Palette.Gold : Palette.StarEmpty);
                if (i > 1) star.style.marginLeft = gap;
                row.Add(star);
            }
            return row;
        }
    }

    /// <summary>UI icons drawn in a w×w box.</summary>
    public static class Icons
    {
        public static void Star(Pen pen, float w, Color color)
        {
            pen.Begin();
            float cx = w / 2, cy = w * 0.53f, outer = w * 0.5f, inner = w * 0.22f;
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? outer : inner;
                float a = (-90f + i * 36f) * Mathf.Deg2Rad;
                float x = cx + r * Mathf.Cos(a), y = cy + r * Mathf.Sin(a);
                if (i == 0) pen.MoveTo(x, y); else pen.LineTo(x, y);
            }
            pen.Close();
            pen.Fill(color);
        }

        public static void Back(Pen pen, float w, Color color)
        {
            float sw = w * 0.12f;
            pen.Line(w * 0.78f, w * 0.5f, w * 0.24f, w * 0.5f, color, sw);
            pen.Begin();
            pen.MoveTo(w * 0.46f, w * 0.26f);
            pen.LineTo(w * 0.22f, w * 0.5f);
            pen.LineTo(w * 0.46f, w * 0.74f);
            pen.Stroke(color, sw);
        }

        public static void Play(Pen pen, float w, Color color)
        {
            pen.Begin();
            pen.MoveTo(w * 0.32f, w * 0.2f);
            pen.LineTo(w * 0.82f, w * 0.5f);
            pen.LineTo(w * 0.32f, w * 0.8f);
            pen.Close();
            pen.Fill(color);
        }

        public static void Stop(Pen pen, float w, Color color) => pen.RoundRect(w * 0.25f, w * 0.25f, w * 0.5f, w * 0.5f, w * 0.08f, color);

        public static void Retry(Pen pen, float w, Color color)
        {
            float sw = w * 0.12f, c = w / 2, r = w * 0.3f;
            pen.Begin();
            for (int i = 0; i <= 20; i++)
            {
                float a = (-40f + 300f * i / 20f) * Mathf.Deg2Rad;
                float x = c + r * Mathf.Cos(a), y = c + r * Mathf.Sin(a);
                if (i == 0) pen.MoveTo(x, y); else pen.LineTo(x, y);
            }
            pen.Stroke(color, sw);
            float ex = c + r * Mathf.Cos(-40f * Mathf.Deg2Rad), ey = c + r * Mathf.Sin(-40f * Mathf.Deg2Rad);
            pen.Begin();
            pen.MoveTo(ex - w * 0.18f, ey - w * 0.02f);
            pen.LineTo(ex, ey);
            pen.LineTo(ex + w * 0.03f, ey - w * 0.19f);
            pen.Stroke(color, sw);
        }

        public static void Bulb(Pen pen, float w, Color color)
        {
            pen.Circle(w * 0.5f, w * 0.4f, w * 0.26f, color);
            pen.RoundRect(w * 0.37f, w * 0.58f, w * 0.26f, w * 0.18f, w * 0.04f, color);
            pen.RoundRect(w * 0.4f, w * 0.8f, w * 0.2f, w * 0.08f, w * 0.04f, color);
        }

        public static void Lock(Pen pen, float w, Color color)
        {
            pen.Begin();
            pen.RoundRectPath(w * 0.32f, w * 0.14f, w * 0.36f, w * 0.44f, w * 0.18f);
            pen.Stroke(color, w * 0.1f);
            pen.RoundRect(w * 0.2f, w * 0.42f, w * 0.6f, w * 0.44f, w * 0.1f, color);
        }

        public static void SoundOn(Pen pen, float w, Color color)
        {
            Speaker(pen, w, color);
            float sw = w * 0.08f;
            pen.Begin();
            pen.MoveTo(w * 0.62f, w * 0.38f);
            pen.QuadTo(w * 0.7f, w * 0.5f, w * 0.62f, w * 0.62f);
            pen.Stroke(color, sw);
            pen.Begin();
            pen.MoveTo(w * 0.72f, w * 0.28f);
            pen.QuadTo(w * 0.86f, w * 0.5f, w * 0.72f, w * 0.72f);
            pen.Stroke(color, sw);
        }

        public static void MusicOn(Pen pen, float w, Color color) => Note(pen, w, color);

        public static void MusicOff(Pen pen, float w, Color color)
        {
            Note(pen, w, color);
            pen.Line(w * 0.18f, w * 0.18f, w * 0.82f, w * 0.82f, color, w * 0.08f);
        }

        /// <summary>Two beamed eighth notes.</summary>
        private static void Note(Pen pen, float w, Color color)
        {
            pen.Ellipse(w * 0.33f, w * 0.72f, w * 0.12f, w * 0.09f, color);
            pen.Ellipse(w * 0.69f, w * 0.64f, w * 0.12f, w * 0.09f, color);
            float sw = w * 0.07f;
            pen.Line(w * 0.42f, w * 0.7f, w * 0.42f, w * 0.26f, color, sw);
            pen.Line(w * 0.78f, w * 0.62f, w * 0.78f, w * 0.18f, color, sw);
            pen.Line(w * 0.42f, w * 0.26f, w * 0.78f, w * 0.18f, color, w * 0.11f);
        }

        public static void SoundOff(Pen pen, float w, Color color)
        {
            Speaker(pen, w, color);
            float sw = w * 0.08f;
            pen.Line(w * 0.64f, w * 0.38f, w * 0.84f, w * 0.62f, color, sw);
            pen.Line(w * 0.84f, w * 0.38f, w * 0.64f, w * 0.62f, color, sw);
        }

        private static void Speaker(Pen pen, float w, Color color)
        {
            pen.RoundRect(w * 0.14f, w * 0.38f, w * 0.16f, w * 0.24f, w * 0.03f, color);
            pen.Begin();
            pen.MoveTo(w * 0.26f, w * 0.38f);
            pen.LineTo(w * 0.5f, w * 0.2f);
            pen.LineTo(w * 0.5f, w * 0.8f);
            pen.LineTo(w * 0.26f, w * 0.62f);
            pen.Fill(color);
        }

        public static void Close(Pen pen, float w, Color color)
        {
            float sw = w * 0.14f;
            pen.Line(w * 0.28f, w * 0.28f, w * 0.72f, w * 0.72f, color, sw);
            pen.Line(w * 0.72f, w * 0.28f, w * 0.28f, w * 0.72f, color, sw);
        }
    }

    /// <summary>
    /// The signature control: a toy-like button with a solid underside that presses down when
    /// tapped. The face sinks into the underside while a finger is on it.
    /// </summary>
    public class Chunky : VisualElement
    {
        public VisualElement Face { get; }
        private readonly float depth;
        private Color face;
        private Color underside;
        private bool enabled = true;
        private bool pressed;
        private Action onTap;

        /// <summary>Played on every tap; null for buttons whose action makes its own sound.</summary>
        public CodeSprout.Core.Sound.Sfx? Sound { get; set; } = CodeSprout.Core.Sound.Sfx.Tap;

        public Chunky(Color face, Color underside, Action onTap, float radius = 18, float depth = 5)
        {
            this.depth = depth;
            this.onTap = onTap;
            Face = new VisualElement();
            Face.style.marginBottom = depth;
            Face.style.alignItems = Align.Center;
            Face.style.justifyContent = Justify.Center;
            Face.pickingMode = PickingMode.Ignore;
            Face.Radius(radius);
            this.Radius(radius);
            style.flexShrink = 0;
            Add(Face);
            SetColors(face, underside);

            RegisterCallback<PointerDownEvent>(_ => SetPressed(true), TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(_ => SetPressed(false));
            RegisterCallback<PointerLeaveEvent>(_ => SetPressed(false));
            RegisterCallback<PointerCancelEvent>(_ => SetPressed(false));
            this.AddManipulator(new Clickable(() =>
            {
                if (!this.enabled) return;
                if (Sound.HasValue) CodeSprout.Game.Audio.Sounds.Play(Sound.Value, 0.8f);
                this.onTap?.Invoke();
            }));
        }

        public Chunky Content(params VisualElement[] children)
        {
            foreach (var child in children) Face.Add(child);
            return this;
        }

        public void SetColors(Color nextFace, Color nextUnderside)
        {
            face = nextFace;
            underside = nextUnderside;
            Apply();
        }

        public void SetUsable(bool value)
        {
            enabled = value;
            Apply();
        }

        public void SetAction(Action action) => onTap = action;

        public void SetOutline(Color? color, float width = 3)
        {
            Face.Border(color.HasValue ? width : 0, color ?? Color.clear);
        }

        private void SetPressed(bool value)
        {
            pressed = value && enabled;
            Face.style.translate = new Translate(0, pressed ? depth - 1 : 0);
        }

        private void Apply()
        {
            Face.style.backgroundColor = enabled ? face : Ui.Washed(face);
            style.backgroundColor = enabled ? underside : Ui.Washed(underside);
        }
    }
}
