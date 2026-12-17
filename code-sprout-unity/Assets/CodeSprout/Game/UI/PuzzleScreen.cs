using System.Collections.Generic;
using System.Linq;
using CodeSprout.Core.Editing;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Model;
using CodeSprout.Core.Play;
using CodeSprout.Core.Engine;
using CodeSprout.Core.Sound;
using CodeSprout.Game.Audio;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = CodeSprout.Core.Editing.Cursor;

namespace CodeSprout.Game.UI
{
    /// <summary>
    /// The puzzle: speech bubble, animated board, the child's program, the block palette and the
    /// big Play button. All rules live in <see cref="PuzzleSession"/>; this class only draws it and
    /// forwards taps.
    /// </summary>
    public sealed class PuzzleScreen : GameScreen
    {
        private readonly PuzzleSession session;
        private readonly Level level;

        private BoardElement board;
        private Label speech;
        private Label counterValue;
        private VisualElement tabsHost;
        private Label blockCounter;
        private Label clearButton;
        private ScrollView programScroll;
        private readonly List<Chunky> paletteButtons = new List<Chunky>();
        private Chunky primary;
        private ArtElement primaryIcon;
        private readonly List<VisualElement> cursorMarks = new List<VisualElement>();

        private EditorState renderedEditor;
        private long renderedActive = -1;
        private Phase renderedPhase;

        private ResultCard result;

        /// <summary>The puzzle being played; the screenshot tour drives it directly.</summary>
        public PuzzleSession Session => session;

        public PuzzleScreen(GameApp app, Level level) : base(app)
        {
            this.level = level;
            session = new PuzzleSession(level, app.Progress.LoadProgram(level.Id));
            session.Changed += Refresh;
            session.ProgramEdited += program => App.Progress.SaveProgram(level.Id, program);
            session.Succeeded += OnSuccess;
            session.StepStarted += PlayStepSound;
            // A bump already made its own sound; other unsolved endings get a gentle "uh-oh".
            session.RunFinished += outcome => { if (!outcome.IsSuccess && outcome.Kind != OutcomeKind.Bumped) Sounds.Play(Sfx.Oops, 0.9f); };
            Build();
            Refresh();
        }

        public override void Tick(float dt, float now)
        {
            session.Tick(dt);
            board.Tick(now);
            float pulse = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(now * 5f));
            foreach (var mark in cursorMarks) mark.style.opacity = pulse;
            result?.Tick(dt);
        }

        public override bool HandleBack()
        {
            if (session.Phase != Phase.Running) return false;
            session.Primary();
            return true;
        }

        private void PlayStepSound(Step step)
        {
            switch (step.Kind)
            {
                case StepKind.Move:
                    Sounds.PlayVaried(Sfx.Step, 0.9f);
                    if (step.PickedSeed) Sounds.PlayVaried(Sfx.Seed, 0.9f, 0.03f);
                    break;
                case StepKind.TurnLeft:
                    Sounds.Play(Sfx.Turn, 0.8f, 0.94f);
                    break;
                case StepKind.TurnRight:
                    Sounds.Play(Sfx.Turn, 0.8f, 1.06f);
                    break;
                case StepKind.Water:
                    Sounds.PlayVaried(Sfx.Water);
                    break;
                case StepKind.Event:
                    Sounds.Play(Sfx.Event, 0.8f);
                    break;
                case StepKind.Bump:
                    Sounds.Play(Sfx.Bump);
                    break;
                case StepKind.Check:
                    // A check that finds a path rings a little higher than one that doesn't.
                    Sounds.Play(Sfx.Check, 0.7f, step.PathFound ? 1.12f : 0.89f);
                    break;
                default:
                    Sounds.Play(Sfx.Check, 0.6f);
                    break;
            }
        }

        /// <summary>Wraps an editing action with a sound that plays only if the program changed.</summary>
        private void Edit(System.Action action, Sfx sfx, float volume = 0.9f)
        {
            var before = session.Editor.Program;
            action();
            if (!ReferenceEquals(before, session.Editor.Program)) Sounds.PlayVaried(sfx, volume, 0.04f);
        }

        private void OnSuccess(int stars)
        {
            Sounds.Play(Sfx.Win);
            App.Progress.RecordSuccess(level.Id, stars);
            App.Progress.SaveProgram(level.Id, session.Editor.Program);
            var next = session.NextLevel;
            result = new ResultCard(stars, session.BlockCount, level.Par, next == null,
                onNext: () =>
                {
                    result = null;
                    if (next != null) App.Replace(new PuzzleScreen(App, next));
                    else { App.CloseOverlay(); App.Back(); }
                },
                onReplay: () =>
                {
                    result = null;
                    App.CloseOverlay();
                    session.Primary();
                });
            App.ShowOverlay(result.Root, dismissible: false);
        }

        // ------------------------------------------------------------ layout

        private void Build()
        {
            var colors = Palette.ForWorld(level.WorldIndex);

            var top = Ui.Row().Pad(12, 8, 12, 6);
            top.style.flexShrink = 0;
            top.Add(Widgets.RoundIcon(Icons.Back, Palette.Ink, App.Back));
            var titles = Ui.Column();
            titles.style.flexGrow = 1;
            titles.style.flexShrink = 1;
            titles.style.marginLeft = 12;
            titles.Add(Ui.Text(level.Label, 13, Weight.ExtraBold, colors.Underside));
            titles.Add(Ui.Text(level.Title, 20, Weight.ExtraBold, Palette.Ink));
            top.Add(titles);
            top.Add(Widgets.RoundIcon(Icons.Bulb, Palette.GoldDark, ShowHint));
            Root.Add(top);

            var speechRow = Ui.Row().Pad(16, 0, 16, 0);
            speechRow.style.flexShrink = 0;
            speechRow.Add(Art.Robot(46));
            var bubble = Ui.Column().Bg(Palette.Card).Radius(6, 20, 20, 20).Pad(14, 10);
            bubble.style.flexGrow = 1;
            bubble.style.flexShrink = 1;
            bubble.style.marginLeft = 8;
            speech = Ui.Text(level.Story, 15, Weight.SemiBold, Palette.Ink, wrap: true);
            bubble.Add(speech);
            speechRow.Add(bubble);
            if (level.Palette.Contains(BlockType.SetCounter))
            {
                var variable = Ui.Column().Bg(Palette.Teal).Radius(14).Pad(10, 6);
                variable.style.marginLeft = 8;
                variable.style.alignItems = Align.Center;
                variable.Add(Ui.Text("n", 12, Weight.Bold, new Color(1, 1, 1, 0.85f)));
                counterValue = Ui.Text("0", 22, Weight.Black, Color.white);
                variable.Add(counterValue);
                speechRow.Add(variable);
            }
            Root.Add(speechRow);

            var boardArea = new VisualElement();
            boardArea.style.flexGrow = 0.92f;
            boardArea.style.flexBasis = 0;
            boardArea.style.alignItems = Align.Center;
            boardArea.style.justifyContent = Justify.Center;
            boardArea.Pad(16, 10);
            board = new BoardElement(session);
            boardArea.Add(board);
            Root.Add(boardArea);

            Root.Add(BuildCodePanel());
        }

        private VisualElement BuildCodePanel()
        {
            var panel = Ui.Column().Bg(Palette.Card).Radius(32, 32, 0, 0);
            panel.style.flexGrow = 1.08f;
            panel.style.flexBasis = 0;

            var header = Ui.Row().Pad(16, 14, 10, 0);
            header.style.flexShrink = 0;
            tabsHost = Ui.Row();
            header.Add(tabsHost);
            header.Add(Ui.Flex());
            blockCounter = Ui.Text("", 13, Weight.ExtraBold, Palette.InkSoft);
            header.Add(blockCounter);
            clearButton = Ui.Text(level.Starter != null ? Words.Restart : Words.Clear, 16, Weight.ExtraBold, Palette.InkSoft).Pad(12, 8);
            clearButton.pickingMode = PickingMode.Position;
            clearButton.OnTap(() => Edit(session.Clear, Sfx.Remove));
            header.Add(clearButton);
            panel.Add(header);

            programScroll = new ScrollView(ScrollViewMode.Vertical);
            programScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            programScroll.style.flexGrow = 1;
            programScroll.style.flexBasis = 0;
            programScroll.contentContainer.Pad(16, 8, 16, 12);
            panel.Add(programScroll);

            panel.Add(new VisualElement().Bg(Palette.Line).Size(0, 1));
            panel[panel.childCount - 1].style.width = Length.Percent(100);
            panel[panel.childCount - 1].style.flexShrink = 0;

            var bottom = Ui.Row().Pad(12, 10, 12, 12);
            bottom.style.flexShrink = 0;
            var paletteScroll = new ScrollView(ScrollViewMode.Horizontal);
            paletteScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            paletteScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            paletteScroll.style.flexGrow = 1;
            paletteScroll.style.flexShrink = 1;
            foreach (var type in level.Palette)
            {
                var colors = Palette.ForBlock(type);
                var blockType = type;
                var chip = new Chunky(colors.Face, colors.Underside, () => Edit(() => session.Add(blockType), Sfx.Snap), 16, 4) { Sound = null };
                chip.Face.Pad(12, 8);
                chip.Face.style.minWidth = 64;
                chip.Content(Art.Glyph(type, 26, Color.white), Ui.Text(Words.Short(type), 11, Weight.Bold, Color.white));
                chip.style.marginRight = 8;
                chip.style.flexShrink = 0;
                paletteButtons.Add(chip);
                paletteScroll.Add(chip);
            }
            bottom.Add(paletteScroll);

            primary = new Chunky(Palette.Leaf, Palette.LeafDark, () =>
            {
                Sounds.Play(session.Phase == Phase.Editing ? Sfx.Go : Sfx.Halt, 0.9f);
                session.Primary();
            }, 34, 6) { Sound = null };
            primary.Face.Size(68, 68);
            primaryIcon = Art.Icon(Icons.Play, 38, Color.white);
            primary.Content(primaryIcon);
            primary.style.marginLeft = 10;
            primary.style.flexShrink = 0;
            bottom.Add(primary);
            panel.Add(bottom);
            return panel;
        }

        // ------------------------------------------------------------ refresh

        private void Refresh()
        {
            speech.text = session.Phase switch
            {
                Phase.Running => Words.Running,
                Phase.Finished => Words.Say(session.Outcome),
                _ => session.AtLimit ? Words.LimitReached : level.Story,
            };
            if (counterValue != null) counterValue.text = session.Robot.Counter.ToString();
            blockCounter.text = Words.Blocks(session.BlockCount, level.MaxBlocks);
            blockCounter.style.color = session.AtLimit ? Palette.StopDark : Palette.InkSoft;
            clearButton.style.opacity = session.CanEdit ? 1f : 0.4f;

            foreach (var chip in paletteButtons) chip.SetUsable(session.CanAdd);

            switch (session.Phase)
            {
                case Phase.Editing:
                    primary.SetColors(Palette.Leaf, Palette.LeafDark);
                    primaryIcon.SetDraw((pen, r) => Icons.Play(pen, r.width, Color.white));
                    break;
                case Phase.Running:
                    primary.SetColors(Palette.Stop, Palette.StopDark);
                    primaryIcon.SetDraw((pen, r) => Icons.Stop(pen, r.width, Color.white));
                    break;
                default:
                    primary.SetColors(Palette.Sun, Palette.SunDark);
                    primaryIcon.SetDraw((pen, r) => Icons.Retry(pen, r.width, Color.white));
                    break;
            }

            if (!ReferenceEquals(renderedEditor, session.Editor) || renderedActive != session.ActiveBlockId || renderedPhase != session.Phase)
            {
                renderedEditor = session.Editor;
                renderedActive = session.ActiveBlockId;
                renderedPhase = session.Phase;
                RenderTabs();
                RenderProgram();
            }
        }

        private Slot CurrentRoot => (level.UsesMagic || level.UsesEvents) ? session.Editor.Root : Slot.Main;

        private void RenderTabs()
        {
            tabsHost.Clear();
            if (!level.UsesMagic && !level.UsesEvents)
            {
                tabsHost.Add(Ui.Text(Words.ProgramTab, 17, Weight.ExtraBold, Palette.Ink));
                return;
            }
            var group = Ui.Row().Bg(Palette.CreamDeep).Radius(14).Pad(3);
            void Tab(Slot slot, string name, Color color)
            {
                bool selected = CurrentRoot == slot;
                var tab = Ui.Row().Bg(selected ? color : Color.clear).Radius(11).Pad(12, 6);
                tab.Add(Ui.Text(name, 15, Weight.ExtraBold, selected ? Color.white : Palette.InkSoft));
                tab.OnTap(() => session.ShowRoot(slot));
                group.Add(tab);
            }
            Tab(Slot.Main, Words.ProgramTab, Palette.Leaf);
            if (level.UsesMagic) Tab(Slot.Magic, Words.MagicTab, Palette.Grape);
            if (level.UsesEvents) Tab(Slot.OnSprout, Words.EventTab, Palette.LeafDark);
            tabsHost.Add(group);
        }

        private void RenderProgram()
        {
            var content = programScroll.contentContainer;
            content.Clear();
            cursorMarks.Clear();
            var root = CurrentRoot;
            content.Add(Hat(root));
            var list = BlockList(ProgramEditor.Root(session.Editor.Program, root), root);
            list.style.marginTop = 6;
            content.Add(list);
        }

        private VisualElement Hat(Slot root)
        {
            Color color = root == Slot.Magic ? Palette.Grape : root == Slot.OnSprout ? Palette.LeafDark : Palette.Leaf;
            string text = root == Slot.Magic ? Words.MagicIs : root == Slot.OnSprout ? Words.WhenSprout : Words.WhenPlay;
            BlockType glyph = root == Slot.Magic ? BlockType.CallMagic : root == Slot.OnSprout ? BlockType.Water : BlockType.Move;
            var hat = Ui.Row().Bg(new Color(color.r, color.g, color.b, 0.14f)).Radius(22, 14, 14, 6).Pad(14, 9);
            hat.style.alignSelf = Align.FlexStart;
            hat.Add(Art.Glyph(glyph, 16, color));
            var label = Ui.Text(text, 13, Weight.ExtraBold, color);
            label.style.marginLeft = 8;
            hat.Add(label);
            hat.OnTap(() => session.FocusStart(root));
            return hat;
        }

        private VisualElement BlockList(IReadOnlyList<Block> blocks, Slot slot)
        {
            var column = Ui.Column();
            column.style.alignItems = Align.FlexStart;
            var cursor = session.Editor.Cursor;
            if (blocks.Count == 0) column.Add(EmptySlot(slot, cursor.Slot == slot));
            for (int i = 0; i < blocks.Count; i++)
            {
                if (cursor == new Cursor(slot, i)) column.Add(CursorMark());
                var item = BlockItem(blocks[i]);
                item.style.marginBottom = 6;
                column.Add(item);
            }
            if (blocks.Count > 0 && cursor == new Cursor(slot, blocks.Count)) column.Add(CursorMark());
            return column;
        }

        private VisualElement CursorMark()
        {
            var mark = new VisualElement().Bg(Palette.Leaf).Radius(3).Size(64, 5);
            mark.style.marginBottom = 6;
            mark.pickingMode = PickingMode.Ignore;
            cursorMarks.Add(mark);
            return mark;
        }

        private VisualElement EmptySlot(Slot slot, bool active)
        {
            string text = !slot.IsRoot ? Words.AddHere
                : slot == Slot.Magic ? Words.EmptyMagic
                : slot == Slot.OnSprout ? Words.EmptyEvent
                : Words.EmptyMain;
            var box = Ui.Column().Radius(14).Border(2, active ? Palette.Leaf : Palette.Line).Pad(14, 10);
            box.style.marginBottom = 6;
            if (slot.IsRoot) box.style.alignSelf = Align.Stretch;
            else box.style.minWidth = 120;
            box.Add(Ui.Text(text, 13, Weight.SemiBold, active ? Palette.LeafDark : Palette.InkSoft, wrap: true));
            box.OnTap(() => session.Focus(slot));
            return box;
        }

        private VisualElement BlockItem(Block block)
        {
            var colors = Palette.ForBlock(block.Type);
            bool active = session.ActiveBlockId == block.Id;
            bool selected = session.Editor.SelectedId == block.Id && session.CanEdit;
            bool container = block.Type.IsContainer();

            var head = new Chunky(colors.Face, colors.Underside,
                () => { if (container) session.SelectInside(block.Id); else session.Select(block.Id); },
                14, 3);
            if (container) head.Radius(14, 14, 14, 4).Face.Radius(14, 14, 14, 4);
            head.Face.style.flexDirection = FlexDirection.Row;
            head.Face.Pad(10, 7, selected ? 6 : 14, 7);
            head.SetOutline(active ? Palette.Gold : selected ? Palette.Ink : (Color?)null);
            if (active) head.style.scale = new Scale(new Vector3(1.06f, 1.06f, 1));

            head.Face.Add(Art.Glyph(block.Type, 20, Color.white));
            var name = Ui.Text(Words.Long(block.Type), 16, Weight.ExtraBold, Color.white);
            name.style.marginLeft = 8;
            head.Face.Add(name);
            var parameter = Parameter(block);
            if (parameter != null)
            {
                parameter.style.marginLeft = 8;
                head.Face.Add(parameter);
            }
            if (selected) head.Face.Add(DeleteBubble(block.Id));

            if (!container) return head;

            var column = Ui.Column();
            column.style.alignItems = Align.FlexStart;
            column.Add(head);
            column.Add(Bracket(colors.Face, BlockList(block.Body, Slot.Body(block.Id))));
            if (block.Type.HasElse())
            {
                var elseLabel = Ui.Row().Bg(colors.Face).Radius(0, 10, 10, 0).Pad(12, 3);
                elseLabel.Add(Ui.Text(Words.Else, 13, Weight.ExtraBold, Color.white));
                elseLabel.OnTap(() => session.Focus(Slot.Otherwise(block.Id)));
                column.Add(elseLabel);
                column.Add(Bracket(colors.Face, BlockList(block.Otherwise, Slot.Otherwise(block.Id))));
            }
            // The closing cap: tapping it puts the cursor after the whole block.
            var cap = new VisualElement().Bg(colors.Face).Radius(0, 8, 8, 8).Size(56, 14);
            cap.OnTap(() => session.Select(block.Id));
            column.Add(cap);
            return column;
        }

        private static VisualElement Bracket(Color color, VisualElement content)
        {
            var bracket = Ui.Column();
            bracket.style.borderLeftWidth = 10;
            bracket.style.borderLeftColor = color;
            bracket.Pad(8, 6, 0, 0);
            bracket.Add(content);
            return bracket;
        }

        /// <summary>The tappable number or direction on a block, or null if it has none.</summary>
        private VisualElement Parameter(Block block)
        {
            string text = null;
            System.Action tap = null;
            switch (block.Type)
            {
                case BlockType.Repeat:
                case BlockType.SetCounter:
                case BlockType.AddCounter:
                    text = Words.Number(block);
                    tap = () => Edit(() => session.CycleNumber(block.Id), Sfx.Tap);
                    break;
                case BlockType.CallMagic:
                    if (level.Palette.Contains(BlockType.RepeatInput))
                    {
                        text = Words.Number(block);
                        tap = () => Edit(() => session.CycleNumber(block.Id), Sfx.Tap);
                    }
                    break;
                case BlockType.IfPath:
                case BlockType.RepeatWhile:
                    text = Words.LookName(block.Look);
                    tap = () => Edit(() => session.CycleLook(block.Id), Sfx.Tap);
                    break;
                case BlockType.RepeatUntilGoal:
                    return FlowerBadge();
            }
            if (text == null) return null;
            var chip = Ui.Row().Bg(Color.white).Radius(10).Pad(10, 4);
            chip.Add(Ui.Text(text, 14, Weight.ExtraBold, Palette.Ink));
            StopPropagation(chip);
            chip.OnTap(tap);
            return chip;
        }

        private static VisualElement FlowerBadge()
        {
            var badge = new ArtElement((pen, r) =>
            {
                pen.RoundRect(0, 0, r.width, r.height, 9, Color.white);
                float cx = r.width / 2, cy = r.height / 2;
                for (int i = 0; i < 5; i++)
                {
                    float a = (i * 72f - 90f) * Mathf.Deg2Rad;
                    pen.Circle(cx + Mathf.Cos(a) * r.width * 0.2f, cy + Mathf.Sin(a) * r.width * 0.2f, r.width * 0.14f, Palette.Petal);
                }
                pen.Circle(cx, cy, r.width * 0.13f, Palette.PetalCenter);
            });
            return badge.Size(26, 26);
        }

        private VisualElement DeleteBubble(long id)
        {
            var bubble = new VisualElement().Bg(new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.28f)).Radius(13).Size(26, 26);
            bubble.style.marginLeft = 8;
            bubble.style.alignItems = Align.Center;
            bubble.style.justifyContent = Justify.Center;
            bubble.Add(Art.Icon(Icons.Close, 16, Color.white));
            StopPropagation(bubble);
            bubble.OnTap(() => Edit(() => session.Delete(id), Sfx.Remove));
            return bubble;
        }

        /// <summary>Keeps a tap on a chip inside a block from also selecting the block.</summary>
        private static void StopPropagation(VisualElement e)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            e.RegisterCallback<PointerUpEvent>(evt => evt.StopPropagation());
        }

        private void ShowHint()
        {
            var card = Widgets.Card(32, 24);
            card.Add(Art.Icon(Icons.Bulb, 40, Palette.Gold));
            var title = Ui.Text(Words.HintTitle, 22, Weight.Black, Palette.Ink);
            title.style.marginTop = 8;
            card.Add(title);
            var text = Ui.Text(level.Hint, 17, Weight.SemiBold, Palette.InkSoft, wrap: true);
            text.style.marginTop = 6;
            card.Add(text);
            var ok = Widgets.Wide(Words.GotIt, Palette.Leaf, Palette.LeafDark, Color.white, App.CloseOverlay);
            ok.style.marginTop = 20;
            card.Add(ok);
            App.ShowOverlay(card);
        }
    }

    /// <summary>The celebration card: stars pop in one by one, then Next puzzle.</summary>
    public sealed class ResultCard
    {
        public VisualElement Root { get; }
        private readonly List<VisualElement> stars = new List<VisualElement>();
        private readonly int earned;
        private int popped;
        private float elapsed;

        public ResultCard(int earned, int blockCount, int par, bool lastLevel, System.Action onNext, System.Action onReplay)
        {
            this.earned = earned;
            Root = Widgets.Card(32, 24);
            Root.style.alignItems = Align.Center;
            Root.Add(Art.Robot(72));
            var row = Ui.Row();
            row.style.alignItems = Align.FlexEnd;
            row.style.marginTop = 10;
            for (int i = 1; i <= 3; i++)
            {
                float size = i == 2 ? 64 : 52;
                var star = Art.Icon(Icons.Star, size, i <= earned ? Palette.Gold : Palette.StarEmpty);
                star.style.marginLeft = star.style.marginRight = 2;
                if (i == 2) star.style.marginBottom = 8;
                star.style.scale = new Scale(Vector3.zero);
                stars.Add(star);
                row.Add(star);
            }
            Root.Add(row);
            var title = Ui.Text(Words.ResultTitle, 28, Weight.Black, Palette.Ink);
            title.style.marginTop = 12;
            Root.Add(title);
            string body = lastLevel ? Words.AllDone : earned == 3 ? Words.Perfect(blockCount) : Words.CanYou(blockCount, par);
            var text = Ui.Text(body, 17, Weight.SemiBold, Palette.InkSoft, wrap: true);
            text.style.unityTextAlign = TextAnchor.MiddleCenter;
            text.style.marginTop = 6;
            Root.Add(text);
            var next = Widgets.Wide(lastLevel ? Words.BackToMap : Words.NextPuzzle, Palette.Leaf, Palette.LeafDark, Color.white, onNext);
            next.style.marginTop = 22;
            next.style.alignSelf = Align.Stretch;
            Root.Add(next);
            var replay = Widgets.Wide(Words.PlayAgain, Palette.CreamDeep, Palette.Line, Palette.Ink, onReplay, 46);
            replay.style.marginTop = 10;
            replay.style.alignSelf = Align.Stretch;
            Root.Add(replay);
        }

        /// <summary>Springy pop for each star, staggered.</summary>
        public void Tick(float dt)
        {
            elapsed += dt;
            for (int i = 0; i < stars.Count; i++)
            {
                float t = Mathf.Clamp01((elapsed - 0.18f * (i + 1)) / 0.5f);
                if (t > 0 && i >= popped)
                {
                    popped = i + 1;
                    // Earned stars chime up the scale; empty slots make no sound.
                    if (i < earned) Sounds.Play(Sfx.Star, 0.8f, 1f + 0.12f * i);
                }
                float s = t <= 0 ? 0 : 1 + Mathf.Sin(t * Mathf.PI * 2.5f) * (1 - t) * 0.35f;
                if (t >= 1) s = 1;
                stars[i].style.scale = new Scale(new Vector3(s, s, 1));
            }
        }
    }
}
