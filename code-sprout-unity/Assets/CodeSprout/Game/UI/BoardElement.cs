using CodeSprout.Core.Engine;
using CodeSprout.Core.Model;
using CodeSprout.Core.Play;
using CodeSprout.Game.Art;
using UnityEngine;
using UnityEngine.UIElements;

namespace CodeSprout.Game.UI
{
    /// <summary>
    /// The garden: tiles, seeds, sprouts, the flower pot and Sprout. Sprout glides between squares
    /// and turns the short way round by easing from the previous step's state to the current one,
    /// and wobbles in place on a bump.
    /// </summary>
    public sealed class BoardElement : VisualElement
    {
        private readonly PuzzleSession session;
        private float time;

        public BoardElement(PuzzleSession session)
        {
            this.session = session;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => FitAspect());
        }

        /// <summary>Called every frame by the screen.</summary>
        public void Tick(float now)
        {
            time = now;
            MarkDirtyRepaint();
        }

        private void FitAspect()
        {
            var board = session.Level.Board;
            var parentRect = parent?.contentRect ?? Rect.zero;
            if (parentRect.width <= 0 || parentRect.height <= 0) return;
            float cell = Mathf.Min(parentRect.width / board.Width, parentRect.height / board.Height);
            float w = Mathf.Floor(cell * board.Width), h = Mathf.Floor(cell * board.Height);
            if (Mathf.Abs(resolvedStyle.width - w) > 0.5f || Mathf.Abs(resolvedStyle.height - h) > 0.5f)
            {
                style.width = w;
                style.height = h;
            }
        }

        private static float Ease(float t) => t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;

        private void Draw(MeshGenerationContext ctx)
        {
            var board = session.Level.Board;
            var rect = contentRect;
            if (rect.width <= 0 || rect.height <= 0) return;
            var pen = new Pen(ctx.painter2D);
            float cell = Mathf.Min(rect.width / board.Width, rect.height / board.Height);
            float ox = (rect.width - cell * board.Width) / 2, oy = (rect.height - cell * board.Height) / 2;

            pen.RoundRect(ox, oy, cell * board.Width, cell * board.Height, cell * 0.35f, Palette.Grass);
            for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
            {
                if ((y * 7 + x * 3) % 4 == 0) pen.Circle(ox + x * cell + cell * 0.25f, oy + y * cell + cell * 0.3f, cell * 0.05f, Palette.GrassDot);
            }

            for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
            {
                if (board.TileAt(new Cell(x, y)) == Tile.Path) SproutArt.Tile(pen, ox + x * cell, oy + y * cell, cell);
            }
            for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
            {
                var tile = board.TileAt(new Cell(x, y));
                if (tile == Tile.Hedge) SproutArt.Hedge(pen, ox + x * cell, oy + y * cell, cell);
                else if (tile == Tile.Water) SproutArt.Pond(pen, ox + x * cell, oy + y * cell, cell);
            }

            var robot = session.Robot;
            foreach (var seed in board.Seeds)
            {
                if (!robot.HasCollected(seed)) SproutArt.Seed(pen, ox + (seed.X + 0.5f) * cell, oy + (seed.Y + 0.5f) * cell, cell);
            }
            foreach (var sprout in board.DrySprouts)
            {
                SproutArt.Sprout(pen, ox + (sprout.X + 0.5f) * cell, oy + (sprout.Y + 0.5f) * cell, cell, robot.HasWatered(sprout));
            }
            float sway = Mathf.Sin(time * 2f);
            SproutArt.FlowerPot(pen, ox + (board.Goal.X + 0.5f) * cell, oy + (board.Goal.Y + 0.5f) * cell, cell, sway);

            // Sprout, eased between the previous and current step.
            var from = session.PreviousRobot;
            float t = Ease(session.StepProgress);
            float rx = Mathf.Lerp(from.Cell.X, robot.Cell.X, t);
            float ry = Mathf.Lerp(from.Cell.Y, robot.Cell.Y, t);
            float fromAngle = (board.StartFacing.QuarterTurns() + from.Heading) * 90f;
            float toAngle = (board.StartFacing.QuarterTurns() + robot.Heading) * 90f;
            float angle = Mathf.Lerp(fromAngle, toAngle, t);

            var step = session.CurrentStep;
            if (step != null && step.Kind == StepKind.Bump && session.Phase != Phase.Editing)
            {
                // Lurch toward the obstacle and spring back.
                float p = session.StepProgress;
                float push = p < 0.25f ? p / 0.25f * 0.32f : Mathf.Max(0, 0.32f * (1 - (p - 0.25f) / 0.35f)) - Mathf.Sin(Mathf.Clamp01((p - 0.6f) / 0.4f) * Mathf.PI) * 0.05f;
                float rad = (toAngle - 90f) * Mathf.Deg2Rad;
                rx += Mathf.Cos(rad) * push;
                ry += Mathf.Sin(rad) * push;
            }

            bool blink = Mathf.Repeat(time, 3.8f) > 3.65f;
            SproutArt.Robot(pen, ox + (rx + 0.5f) * cell, oy + (ry + 0.5f) * cell, cell * 0.92f, angle, blink);

            // A water splash ring while watering.
            if (step != null && step.Kind == StepKind.Water && session.Phase == Phase.Running)
            {
                float p = session.StepProgress;
                var ring = new Color(Palette.Water.r, Palette.Water.g, Palette.Water.b, 1 - p);
                pen.Begin();
                pen.EllipsePath(ox + (robot.Cell.X + 0.5f) * cell, oy + (robot.Cell.Y + 0.5f) * cell, cell * (0.3f + 0.35f * p), cell * (0.3f + 0.35f * p));
                pen.Stroke(ring, cell * 0.06f);
            }
        }
    }
}
