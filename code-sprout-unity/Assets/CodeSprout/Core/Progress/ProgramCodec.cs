using System;
using System.Collections.Generic;
using System.Text;
using CodeSprout.Core.Model;

namespace CodeSprout.Core.Progress
{
    /// <summary>
    /// A compact text form for saved programs, e.g. <c>MMR P3[ML] | MM | W</c>: main, Magic body and
    /// event handler, separated by <c> | </c>. Letters: <c>M</c> move, <c>L</c>/<c>R</c> turns,
    /// <c>W</c> water, <c>P3[…]</c> repeat, <c>U[…]</c> repeat until flower, <c>HA[…]</c> while path,
    /// <c>IA[…][…]</c> if path, <c>C2</c> magic with input, <c>N[…]</c> repeat input, <c>S4</c> set n,
    /// <c>A+1</c> change n, <c>K[…]</c> repeat n. Ids are reassigned on decode.
    /// </summary>
    public static class ProgramCodec
    {
        private const string Separator = " | ";

        public static string Encode(Program program) =>
            EncodeList(program.Main) + Separator + EncodeList(program.Magic) + Separator + EncodeList(program.OnSprout);

        /// <summary>Returns null for text that is not a valid program, so a corrupt file never crashes the game.</summary>
        public static Program Decode(string text)
        {
            if (text == null) return null;
            try
            {
                var parts = text.Split(new[] { Separator }, StringSplitOptions.None);
                if (parts.Length < 2 || parts.Length > 3) return null;
                long next = 1;
                Func<long> ids = () => next++;
                var main = new Parser(parts[0].Trim(), ids).ParseAll();
                var magic = new Parser(parts[1].Trim(), ids).ParseAll();
                var onSprout = parts.Length == 3 ? new Parser(parts[2].Trim(), ids).ParseAll() : null;
                return new Program(main, magic, onSprout);
            }
            catch (FormatException) { return null; }
            catch (ArgumentException) { return null; }
            catch (IndexOutOfRangeException) { return null; }
        }

        private static string EncodeList(IReadOnlyList<Block> list)
        {
            var sb = new StringBuilder();
            foreach (var b in list)
            {
                switch (b.Type)
                {
                    case BlockType.Move: sb.Append('M'); break;
                    case BlockType.TurnLeft: sb.Append('L'); break;
                    case BlockType.TurnRight: sb.Append('R'); break;
                    case BlockType.Water: sb.Append('W'); break;
                    case BlockType.Repeat: sb.Append('P').Append(b.Number).Append('[').Append(EncodeList(b.Body)).Append(']'); break;
                    case BlockType.RepeatUntilGoal: sb.Append("U[").Append(EncodeList(b.Body)).Append(']'); break;
                    case BlockType.RepeatWhile: sb.Append('H').Append(LookChar(b.Look)).Append('[').Append(EncodeList(b.Body)).Append(']'); break;
                    case BlockType.IfPath:
                        sb.Append('I').Append(LookChar(b.Look)).Append('[').Append(EncodeList(b.Body)).Append("][")
                            .Append(EncodeList(b.Otherwise)).Append(']');
                        break;
                    case BlockType.CallMagic: sb.Append('C').Append(b.Number); break;
                    case BlockType.RepeatInput: sb.Append("N[").Append(EncodeList(b.Body)).Append(']'); break;
                    case BlockType.SetCounter: sb.Append('S').Append(b.Number); break;
                    case BlockType.AddCounter: sb.Append('A').Append(b.Number < 0 ? '-' : '+').Append(Math.Abs(b.Number)); break;
                    case BlockType.RepeatCounter: sb.Append("K[").Append(EncodeList(b.Body)).Append(']'); break;
                }
            }
            return sb.ToString();
        }

        private static char LookChar(Look look) => look == Look.Ahead ? 'A' : look == Look.Left ? 'L' : 'R';

        private sealed class Parser
        {
            private readonly string text;
            private readonly Func<long> ids;
            private int pos;

            public Parser(string text, Func<long> ids)
            {
                this.text = text;
                this.ids = ids;
            }

            public List<Block> ParseAll()
            {
                var list = ParseList();
                if (pos != text.Length) throw new FormatException("Trailing text");
                return list;
            }

            private List<Block> ParseList()
            {
                var blocks = new List<Block>();
                while (pos < text.Length && text[pos] != ']') blocks.Add(ParseBlock());
                return blocks;
            }

            private List<Block> Bracketed()
            {
                Expect('[');
                var list = ParseList();
                Expect(']');
                return list;
            }

            private void Expect(char c)
            {
                if (text[pos] != c) throw new FormatException($"Expected {c} at {pos}");
                pos++;
            }

            private int Digit()
            {
                char c = text[pos++];
                if (c < '0' || c > '9') throw new FormatException("Expected a digit");
                return c - '0';
            }

            private Look ReadLook()
            {
                switch (text[pos++])
                {
                    case 'A': return Look.Ahead;
                    case 'L': return Look.Left;
                    case 'R': return Look.Right;
                    default: throw new FormatException("Bad look");
                }
            }

            private Block ParseBlock()
            {
                char c = text[pos++];
                long id = ids();
                switch (c)
                {
                    case 'M': return new Block(id, BlockType.Move);
                    case 'L': return new Block(id, BlockType.TurnLeft);
                    case 'R': return new Block(id, BlockType.TurnRight);
                    case 'W': return new Block(id, BlockType.Water);
                    case 'P': { int n = Digit(); return new Block(id, BlockType.Repeat, n, body: Bracketed()); }
                    case 'U': return new Block(id, BlockType.RepeatUntilGoal, body: Bracketed());
                    case 'H': { var look = ReadLook(); return new Block(id, BlockType.RepeatWhile, look: look, body: Bracketed()); }
                    case 'I':
                    {
                        var look = ReadLook();
                        var then = Bracketed();
                        return new Block(id, BlockType.IfPath, look: look, body: then, otherwise: Bracketed());
                    }
                    case 'C': return new Block(id, BlockType.CallMagic, Digit());
                    case 'N': return new Block(id, BlockType.RepeatInput, body: Bracketed());
                    case 'S': return new Block(id, BlockType.SetCounter, Digit());
                    case 'A':
                    {
                        char sign = text[pos++];
                        if (sign != '+' && sign != '-') throw new FormatException("Bad sign");
                        int n = Digit();
                        return new Block(id, BlockType.AddCounter, sign == '-' ? -n : n);
                    }
                    case 'K': return new Block(id, BlockType.RepeatCounter, body: Bracketed());
                    default: throw new FormatException($"Unknown block '{c}'");
                }
            }
        }
    }
}
