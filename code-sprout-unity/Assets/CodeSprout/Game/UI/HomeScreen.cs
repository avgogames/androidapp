using CodeSprout.Core.Levels;
using CodeSprout.Core.Progress;
using CodeSprout.Game.Art;
using CodeSprout.Game.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game.UI
{
    /// <summary>Title, a hero garden with Play/Continue, and one card per world.</summary>
    public sealed class HomeScreen : GameScreen
    {
        private ArtElement hero;

        public HomeScreen(GameApp app) : base(app) { }

        public override void OnShow() => Build();

        public override void Tick(float dt, float now) => hero?.MarkDirtyRepaint();

        private void Build()
        {
            Root.Clear();
            var stars = App.Progress.Stars;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.flexGrow = 1;
            scroll.contentContainer.Pad(20, 16, 20, 28);
            Root.Add(scroll);
            var content = scroll.contentContainer;

            // Header: wordmark and star total.
            var header = Ui.Row();
            header.Add(Ui.Text("Code", 30, Weight.Black, Palette.Ink));
            header.Add(Ui.Text("Sprout", 30, Weight.Black, Palette.Leaf));
            header.Add(Ui.Flex());
            header.Add(Toggle(() => Sounds.MusicEnabled, Sounds.ToggleMusic, Icons.MusicOn, Icons.MusicOff));
            header.Add(Toggle(() => Sounds.Enabled, Sounds.Toggle, Icons.SoundOn, Icons.SoundOff));
            var pill = Ui.Row().Bg(Palette.Card).Radius(20).Pad(10, 6, 14, 6);
            pill.Add(Art.Icon(Icons.Star, 20, Palette.Gold));
            var total = Ui.Text($"{App.Progress.TotalStars}/{LevelCatalog.Levels.Count * 3}", 16, Weight.ExtraBold, Palette.Ink);
            total.style.marginLeft = 4;
            pill.Add(total);
            header.Add(pill);
            content.Add(header);

            // Hero.
            var next = Unlocks.NextToPlay(stars);
            var heroCard = Ui.Column().Bg(Palette.Leaf).Radius(32);
            heroCard.style.marginTop = 14;
            heroCard.style.overflow = Overflow.Hidden;
            hero = new ArtElement(DrawHero);
            hero.style.height = 150;
            heroCard.Add(hero);
            var heroText = Ui.Column().Pad(22, 0, 22, 22);
            heroText.Add(Ui.Text(Words.Greeting, 36, Weight.Black, Color.white));
            var sub = Ui.Text(Words.Subtitle, 17, Weight.SemiBold, new Color(1, 1, 1, 0.9f), wrap: true);
            sub.style.marginTop = 4;
            heroText.Add(sub);
            var play = Widgets.Wide(next == LevelCatalog.Levels[0] ? Words.Play : Words.Continue(next.Label),
                Color.white, Palette.LeafDark, Palette.LeafDark, () => App.OpenLevel(next));
            play.style.marginTop = 18;
            heroText.Add(play);
            heroCard.Add(heroText);
            content.Add(heroCard);

            foreach (var world in LevelCatalog.Worlds)
            {
                var card = WorldCard(world);
                card.style.marginTop = 14;
                content.Add(card);
            }

            var reset = Ui.Text(Words.StartOver, 14, Weight.ExtraBold, Palette.InkSoft).Pad(12);
            reset.pickingMode = PickingMode.Position;
            reset.style.alignSelf = Align.Center;
            reset.style.marginTop = 10;
            reset.OnTap(ConfirmReset);
            content.Add(reset);
        }

        /// <summary>A round on/off button (music or sound effects), remembered between launches.</summary>
        private static Chunky Toggle(System.Func<bool> isOn, System.Action toggle,
            System.Action<Pen, float, Color> onIcon, System.Action<Pen, float, Color> offIcon)
        {
            var icon = Art.Icon(isOn() ? onIcon : offIcon, 22, Palette.Ink);
            void Show()
            {
                icon.SetDraw((pen, r) => (isOn() ? onIcon : offIcon)(pen, r.width, Palette.Ink));
                icon.style.opacity = isOn() ? 1f : 0.5f;
            }
            var button = new Chunky(Palette.Card, Palette.Line, () =>
            {
                toggle();
                Sounds.Play(Core.Sound.Sfx.Tap);
                Show();
            }, 20, 3) { Sound = null };
            button.Face.Size(40, 40);
            button.Content(icon);
            button.style.marginRight = 8;
            Show();
            return button;
        }

        private Chunky WorldCard(World world)
        {
            var stars = App.Progress.Stars;
            var colors = Palette.ForWorld(world.Index);
            bool unlocked = Unlocks.IsUnlocked(world.Levels[0], stars);
            int earned = 0, solved = 0;
            foreach (var level in world.Levels)
            {
                int s = App.Progress.StarsFor(level.Id);
                earned += s;
                if (s > 0) solved++;
            }

            var card = new Chunky(Palette.Card, Palette.Line, () => App.OpenWorld(world), 26, 5);
            card.SetUsable(unlocked);
            card.Face.style.flexDirection = FlexDirection.Row;
            card.Face.style.justifyContent = Justify.FlexStart;
            card.Face.Pad(16);

            var badge = new VisualElement().Size(60, 60).Bg(unlocked ? colors.Face : Palette.CreamDeep).Radius(20);
            badge.style.alignItems = Align.Center;
            badge.style.justifyContent = Justify.Center;
            badge.Add(unlocked
                ? (VisualElement)Art.Glyph(world.Concept.NewBlocks[world.Concept.NewBlocks.Count - 1], 30, Color.white)
                : Art.Icon(Icons.Lock, 26, Palette.InkSoft));
            card.Face.Add(badge);

            var text = Ui.Column();
            text.style.flexGrow = 1;
            text.style.flexShrink = 1;
            text.style.marginLeft = 14;
            text.Add(Ui.Text(Words.WorldNumber(world.Index) + " · " + world.Concept.Name.ToUpperInvariant(), 11, Weight.Bold,
                unlocked ? colors.Underside : Palette.InkSoft));
            text.Add(Ui.Text(world.Title, 21, Weight.ExtraBold, Palette.Ink));
            text.Add(Ui.Text(unlocked ? world.Tagline : Words.LockedWorld, 13, Weight.SemiBold, Palette.InkSoft, wrap: true));
            if (unlocked)
            {
                var track = new VisualElement().Bg(Palette.CreamDeep).Radius(4);
                track.style.height = 8;
                track.style.marginTop = 8;
                var fill = new VisualElement().Bg(colors.Face).Radius(4);
                fill.style.height = 8;
                fill.style.width = Length.Percent(100f * solved / world.Levels.Count);
                track.Add(fill);
                text.Add(track);
            }
            card.Face.Add(text);

            if (unlocked)
            {
                var score = Ui.Column();
                score.style.alignItems = Align.Center;
                score.style.marginLeft = 12;
                score.Add(Art.Icon(Icons.Star, 22, earned > 0 ? Palette.Gold : Palette.StarEmpty));
                score.Add(Ui.Text($"{earned}/{world.Levels.Count * 3}", 13, Weight.ExtraBold, Palette.InkSoft));
                card.Face.Add(score);
            }
            return card;
        }

        private void ConfirmReset()
        {
            App.ShowOverlay(Widgets.Confirm(Words.StartOverTitle, Words.StartOverBody, Words.ClearEverything,
                Palette.Stop, Palette.StopDark,
                () =>
                {
                    App.Progress.ResetAll();
                    App.CloseOverlay();
                    Build();
                },
                App.CloseOverlay));
        }

        /// <summary>A little garden: Sprout on a path, two seeds, the flower pot, hedges on the sides.</summary>
        private static void DrawHero(Pen pen, Rect r)
        {
            float t = Time.time;
            pen.Circle(r.width * 0.86f, r.height * 0.12f, r.height * 0.55f, new Color(1, 1, 1, 0.12f));
            pen.Circle(r.width * 0.2f, r.height * 1.4f, r.width * 0.5f, new Color(Palette.LeafDark.r, Palette.LeafDark.g, Palette.LeafDark.b, 0.25f));
            pen.Circle(r.width * 0.9f, r.height * 1.45f, r.width * 0.45f, new Color(Palette.LeafDark.r, Palette.LeafDark.g, Palette.LeafDark.b, 0.18f));
            float cell = Mathf.Min(r.height / 2.4f, r.width / 7.2f);
            const int cols = 5;
            float left = (r.width - cell * cols) / 2, top = r.height - cell * 1.35f;
            for (int i = 0; i < cols; i++) SproutArt.Tile(pen, left + i * cell, top, cell);
            SproutArt.Hedge(pen, left - cell, top, cell);
            SproutArt.Hedge(pen, left + cols * cell, top, cell);
            SproutArt.Seed(pen, left + cell * 1.5f, top + cell * 0.5f, cell);
            SproutArt.Seed(pen, left + cell * 2.5f, top + cell * 0.5f, cell);
            SproutArt.FlowerPot(pen, left + cell * 4.5f, top + cell * 0.5f, cell, Mathf.Sin(t * 2f));
            float bob = Mathf.Sin(t * 3f) * cell * 0.03f;
            SproutArt.Robot(pen, left + cell * 0.5f, top + cell * 0.5f + bob, cell * 0.95f, 90f, Mathf.Repeat(t, 3.8f) > 3.65f);
        }
    }
}
