using CodeSprout.Core.Engine;
using CodeSprout.Core.Model;

namespace CodeSprout.Game.UI
{
    /// <summary>Every piece of text the game shows, in one place.</summary>
    public static class Words
    {
        public const string AppName = "CodeSprout";
        public const string Greeting = "Let's code!";
        public const string Subtitle = "Help Sprout find the flowers by building programs out of blocks.";
        public const string Play = "Play";
        public const string StartOver = "Start over";
        public const string StartOverTitle = "Start over?";
        public const string StartOverBody = "All stars and saved programs will be cleared.";
        public const string ClearEverything = "Clear everything";
        public const string Cancel = "Cancel";
        public const string LockedWorld = "Finish the world before to open this one";
        public const string NewBlocks = "NEW BLOCKS";
        public const string Puzzles = "Puzzles";
        public const string HintTitle = "A little help";
        public const string GotIt = "Got it";
        public const string ProgramTab = "Program";
        public const string MagicTab = "Magic";
        public const string EventTab = "On sprout";
        public const string Clear = "Clear";
        public const string Restart = "Restart";
        public const string WhenPlay = "When Play is pressed";
        public const string MagicIs = "Magic is…";
        public const string WhenSprout = "When I step on a thirsty sprout";
        public const string EmptyMain = "Tap a block below to add it here.";
        public const string EmptyMagic = "Build your trick here, then use the Magic block in your program.";
        public const string EmptyEvent = "Blocks here run every time Sprout steps on a thirsty sprout.";
        public const string AddHere = "Add here";
        public const string Else = "else";
        public const string LimitReached = "No more blocks! Try a smarter way.";
        public const string ResultTitle = "You did it!";
        public const string NextPuzzle = "Next puzzle";
        public const string PlayAgain = "Play again";
        public const string BackToMap = "Back to map";
        public const string AllDone = "You finished every puzzle. You are a real programmer!";

        public static string Continue(string label) => "Continue " + label;
        public static string WorldNumber(int index) => "WORLD " + (index + 1);
        public static string NewIdea(string name) => "New idea: " + name;
        public static string Blocks(int count, int? limit) => limit.HasValue ? $"{count} / {limit} blocks" : $"{count} blocks";
        public static string Perfect(int count) => $"Perfect! You used {count} blocks.";
        public static string CanYou(int count, int par) => $"You used {count} blocks. Can you do it with {par}?";

        public static string Long(BlockType type)
        {
            switch (type)
            {
                case BlockType.Move: return "Move";
                case BlockType.TurnLeft: return "Turn left";
                case BlockType.TurnRight: return "Turn right";
                case BlockType.Water: return "Water";
                case BlockType.Repeat: return "Repeat";
                case BlockType.RepeatUntilGoal: return "Repeat until";
                case BlockType.RepeatWhile: return "Repeat while path";
                case BlockType.IfPath: return "If path";
                case BlockType.CallMagic: return "Magic";
                case BlockType.RepeatInput: return "Repeat input";
                case BlockType.SetCounter: return "Set n to";
                case BlockType.AddCounter: return "Change n by";
                case BlockType.RepeatCounter: return "Repeat n times";
                default: return type.ToString();
            }
        }

        public static string Short(BlockType type)
        {
            switch (type)
            {
                case BlockType.TurnLeft: return "Left";
                case BlockType.TurnRight: return "Right";
                case BlockType.RepeatUntilGoal: return "Until flower";
                case BlockType.RepeatWhile: return "While";
                case BlockType.IfPath: return "If";
                case BlockType.RepeatInput: return "Input ×";
                case BlockType.SetCounter: return "Set n";
                case BlockType.AddCounter: return "Change n";
                case BlockType.RepeatCounter: return "Repeat n";
                default: return Long(type);
            }
        }

        public static string LookName(Look look) => look == Look.Ahead ? "ahead" : look == Look.Left ? "left" : "right";

        public static string Number(Block block)
        {
            switch (block.Type)
            {
                case BlockType.Repeat: return block.Number + " times";
                case BlockType.AddCounter: return (block.Number > 0 ? "+" : "−") + System.Math.Abs(block.Number);
                default: return block.Number.ToString();
            }
        }

        public const string Running = "Here I go!";

        public static string Say(Outcome outcome)
        {
            switch (outcome.Kind)
            {
                case OutcomeKind.Success: return "Hooray! We did it!";
                case OutcomeKind.Bumped:
                    return outcome.BumpedInto == Tile.Water ? "Whoa, water! I can't swim." : "Bonk! A bush is in the way.";
                case OutcomeKind.AtGoalUnfinished:
                    return "I made it to my flower, but " + Leftovers(outcome) + ".";
                case OutcomeKind.NotAtGoal:
                    return outcome.SeedsLeft + outcome.SproutsLeft > 0
                        ? "I stopped before the flower, and " + Leftovers(outcome) + "."
                        : "I stopped, but my flower isn't here yet.";
                case OutcomeKind.WastedWater: return "Oops, I watered the path and made mud! Only water thirsty sprouts.";
                case OutcomeKind.TooManySteps: return "Phew, I'm tired! That loop never ended.";
                default: return "My program is empty. Add some blocks!";
            }
        }

        private static string Leftovers(Outcome o)
        {
            string seeds = o.SeedsLeft == 1 ? "1 seed is left" : o.SeedsLeft + " seeds are left";
            string sprouts = o.SproutsLeft == 1 ? "1 sprout is still thirsty" : o.SproutsLeft + " sprouts are still thirsty";
            if (o.SeedsLeft > 0 && o.SproutsLeft > 0) return seeds + " and " + sprouts;
            return o.SeedsLeft > 0 ? seeds : sprouts;
        }
    }
}
