using System;
using CodeSprout.Core.Model;
using CodeSprout.Game.Art;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game.UI
{
    /// <summary>Shared pieces used by more than one screen.</summary>
    public static class Widgets
    {
        public static Chunky RoundIcon(Action<Pen, float, Color> icon, Color tint, Action onTap, float size = 44)
        {
            var button = new Chunky(Palette.Card, Palette.Line, onTap, size / 2, 3);
            button.Face.Size(size, size);
            button.Content(Art.Icon(icon, size * 0.55f, tint));
            return button;
        }

        /// <summary>A wide toy button with a centered label.</summary>
        public static Chunky Wide(string text, Color face, Color underside, Color textColor, Action onTap, float height = 52)
        {
            var button = new Chunky(face, underside, onTap, 18, 5);
            button.Face.style.height = height;
            button.Face.style.alignSelf = Align.Stretch;
            button.Content(Ui.Text(text, 18, Weight.ExtraBold, textColor));
            return button;
        }

        public static VisualElement Card(float radius = 28, float padding = 20)
        {
            var card = Ui.Column().Bg(Palette.Card).Radius(radius).Pad(padding);
            return card;
        }

        /// <summary>A block chip in a concept card or palette preview.</summary>
        public static VisualElement BlockChip(BlockType type, Color? background = null)
        {
            var colors = Palette.ForBlock(type);
            var chip = Ui.Row().Bg(background ?? colors.Face).Radius(12).Pad(10, 7);
            chip.Add(Art.Glyph(type, 16, Color.white));
            var label = Ui.Text(Words.Long(type), 13, Weight.ExtraBold, Color.white);
            label.style.marginLeft = 6;
            chip.Add(label);
            return chip;
        }

        /// <summary>A yes/no card for the overlay.</summary>
        public static VisualElement Confirm(string title, string body, string confirm, Color confirmColor, Color confirmDark, Action onConfirm, Action onCancel)
        {
            var card = Card(32, 24);
            card.Add(Ui.Text(title, 24, Weight.Black, Palette.Ink));
            var text = Ui.Text(body, 16, Weight.SemiBold, Palette.InkSoft, wrap: true);
            text.style.marginTop = 8;
            card.Add(text);
            var yes = Wide(confirm, confirmColor, confirmDark, Color.white, onConfirm);
            yes.style.marginTop = 22;
            card.Add(yes);
            var no = Wide(Words.Cancel, Palette.CreamDeep, Palette.Line, Palette.Ink, onCancel, 46);
            no.style.marginTop = 10;
            card.Add(no);
            return card;
        }
    }
}
