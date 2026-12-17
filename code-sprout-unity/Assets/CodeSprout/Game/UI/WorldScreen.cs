using CodeSprout.Core.Levels;
using CodeSprout.Core.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game.UI
{
    /// <summary>A world's concept card and its puzzle grid.</summary>
    public sealed class WorldScreen : GameScreen
    {
        private readonly World world;

        public WorldScreen(GameApp app, World world) : base(app)
        {
            this.world = world;
        }

        public override void OnShow() => Build();

        private void Build()
        {
            Root.Clear();
            var colors = Palette.ForWorld(world.Index);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.flexGrow = 1;
            scroll.contentContainer.Pad(20, 12, 20, 28);
            Root.Add(scroll);
            var content = scroll.contentContainer;

            var header = Ui.Row();
            header.Add(Widgets.RoundIcon(Icons.Back, Palette.Ink, App.Back));
            var titles = Ui.Column();
            titles.style.marginLeft = 14;
            titles.Add(Ui.Text(Words.WorldNumber(world.Index), 11, Weight.Bold, colors.Underside));
            titles.Add(Ui.Text(world.Title, 24, Weight.Black, Palette.Ink));
            header.Add(titles);
            content.Add(header);

            var concept = Ui.Column().Bg(colors.Face).Radius(28).Pad(20);
            concept.style.marginTop = 18;
            concept.Add(Ui.Text(Words.NewIdea(world.Concept.Name), 21, Weight.ExtraBold, Color.white, wrap: true));
            var explanation = Ui.Text(world.Concept.Explanation, 16, Weight.SemiBold, new Color(1, 1, 1, 0.94f), wrap: true);
            explanation.style.marginTop = 6;
            concept.Add(explanation);
            var newBlocks = Ui.Text(Words.NewBlocks, 11, Weight.Bold, new Color(1, 1, 1, 0.8f));
            newBlocks.style.marginTop = 14;
            concept.Add(newBlocks);
            var chips = Ui.Row();
            chips.style.flexWrap = Wrap.Wrap;
            chips.style.marginTop = 4;
            foreach (var type in world.Concept.NewBlocks)
            {
                var blockColors = Palette.ForBlock(type);
                var chip = Widgets.BlockChip(type, blockColors.Face == colors.Face ? colors.Underside : blockColors.Face);
                chip.Margin(0, 4, 8, 0);
                chips.Add(chip);
            }
            concept.Add(chips);
            content.Add(concept);

            var puzzles = Ui.Text(Words.Puzzles, 18, Weight.ExtraBold, Palette.Ink);
            puzzles.style.marginTop = 24;
            puzzles.style.marginBottom = 12;
            content.Add(puzzles);

            for (int start = 0; start < world.Levels.Count; start += 3)
            {
                var row = Ui.Row();
                row.style.alignItems = Align.Stretch;
                row.style.marginBottom = 14;
                for (int i = start; i < start + 3; i++)
                {
                    VisualElement tile = i < world.Levels.Count ? LevelTile(world.Levels[i], colors) : new VisualElement();
                    tile.style.flexGrow = 1;
                    tile.style.flexBasis = 0;
                    if (i > start) tile.style.marginLeft = 12;
                    row.Add(tile);
                }
                content.Add(row);
            }
        }

        private Chunky LevelTile(Level level, Palette.Pair colors)
        {
            int stars = App.Progress.StarsFor(level.Id);
            bool unlocked = Unlocks.IsUnlocked(level, App.Progress.Stars);
            bool solved = stars > 0;
            var tile = new Chunky(
                !unlocked ? Palette.CreamDeep : solved ? Palette.Card : colors.Face,
                !unlocked || solved ? Palette.Line : colors.Underside,
                () => App.OpenLevel(level), 22, 5);
            tile.SetUsable(unlocked);
            tile.Face.style.height = 118;
            tile.Face.Pad(8);
            if (!unlocked)
            {
                tile.Content(Art.Icon(Icons.Lock, 28, Palette.InkSoft));
                return tile;
            }
            tile.Content(Ui.Text(level.Number.ToString(), 36, Weight.Black, solved ? colors.Underside : Color.white));
            var title = Ui.Text(level.Title, 11, Weight.Bold, solved ? Palette.InkSoft : new Color(1, 1, 1, 0.92f), wrap: true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            tile.Content(title);
            var starPill = Ui.Row().Bg(solved ? Palette.Cream : new Color(1, 1, 1, 0.25f)).Radius(10).Pad(6, 2);
            starPill.style.marginTop = 6;
            starPill.Add(Art.Stars(stars, 13));
            tile.Content(starPill);
            return tile;
        }
    }
}
