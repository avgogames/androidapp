using System;
using System.Collections.Generic;
using System.Linq;
using CodeSprout.Core.Model;

namespace CodeSprout.Core.Editing
{
    public enum SlotKind
    {
        Main,
        Magic,
        OnSprout,
        /// <summary>The body of a loop, or the "then" part of an If.</summary>
        Body,
        /// <summary>The "else" part of an If.</summary>
        Otherwise,
    }

    /// <summary>A list of blocks the child can add to.</summary>
    public readonly struct Slot : IEquatable<Slot>
    {
        public readonly SlotKind Kind;
        public readonly long OwnerId;

        private Slot(SlotKind kind, long ownerId)
        {
            Kind = kind;
            OwnerId = ownerId;
        }

        public static readonly Slot Main = new Slot(SlotKind.Main, 0);
        public static readonly Slot Magic = new Slot(SlotKind.Magic, 0);
        public static readonly Slot OnSprout = new Slot(SlotKind.OnSprout, 0);

        public static Slot Body(long ownerId) => new Slot(SlotKind.Body, ownerId);

        public static Slot Otherwise(long ownerId) => new Slot(SlotKind.Otherwise, ownerId);

        public bool IsRoot => Kind == SlotKind.Main || Kind == SlotKind.Magic || Kind == SlotKind.OnSprout;

        public bool Equals(Slot other) => Kind == other.Kind && OwnerId == other.OwnerId;

        public override bool Equals(object obj) => obj is Slot other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ OwnerId.GetHashCode();

        public static bool operator ==(Slot a, Slot b) => a.Equals(b);

        public static bool operator !=(Slot a, Slot b) => !a.Equals(b);

        public override string ToString() => IsRoot ? Kind.ToString() : $"{Kind}({OwnerId})";
    }

    /// <summary>Where the next palette block goes: before item <see cref="Index"/> of <see cref="Slot"/>.</summary>
    public readonly struct Cursor : IEquatable<Cursor>
    {
        public readonly Slot Slot;
        public readonly int Index;

        public Cursor(Slot slot, int index)
        {
            Slot = slot;
            Index = index;
        }

        public Cursor WithIndex(int index) => new Cursor(Slot, index);

        public bool Equals(Cursor other) => Slot == other.Slot && Index == other.Index;

        public override bool Equals(object obj) => obj is Cursor other && Equals(other);

        public override int GetHashCode() => (Slot.GetHashCode() * 397) ^ Index;

        public static bool operator ==(Cursor a, Cursor b) => a.Equals(b);

        public static bool operator !=(Cursor a, Cursor b) => !a.Equals(b);

        public override string ToString() => $"{Slot}@{Index}";
    }

    /// <summary>Pure, immutable edits on a <see cref="Program"/>. Every method returns a new program.</summary>
    public static class ProgramEditor
    {
        public static Block NewBlock(BlockType type, long id) => new Block(id, type);

        public static IReadOnlyList<Block> Root(Program program, Slot root)
        {
            switch (root.Kind)
            {
                case SlotKind.Magic: return program.Magic;
                case SlotKind.OnSprout: return program.OnSprout;
                default: return program.Main;
            }
        }

        public static Block Find(Program program, long id) => program.AllBlocks().FirstOrDefault(b => b.Id == id);

        /// <summary>The blocks in <paramref name="slot"/>, or null if its owner no longer exists.</summary>
        public static IReadOnlyList<Block> Contents(Program program, Slot slot)
        {
            if (slot.IsRoot) return Root(program, slot);
            var owner = Find(program, slot.OwnerId);
            if (owner == null || !owner.Type.IsContainer()) return null;
            if (slot.Kind == SlotKind.Otherwise) return owner.Type.HasElse() ? owner.Otherwise : null;
            return owner.Body;
        }

        /// <summary>The slot holding block <paramref name="id"/> and its index there.</summary>
        public static Cursor? Locate(Program program, long id)
        {
            return Search(program.Main, Slot.Main) ?? Search(program.Magic, Slot.Magic) ?? Search(program.OnSprout, Slot.OnSprout);

            Cursor? Search(IReadOnlyList<Block> list, Slot slot)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var block = list[i];
                    if (block.Id == id) return new Cursor(slot, i);
                    var found = Search(block.Body, Slot.Body(block.Id)) ?? Search(block.Otherwise, Slot.Otherwise(block.Id));
                    if (found != null) return found;
                }
                return null;
            }
        }

        public static Program Insert(Program program, Cursor cursor, Block block) =>
            EditSlot(program, cursor.Slot, list =>
            {
                var copy = list.ToList();
                copy.Insert(Math.Max(0, Math.Min(cursor.Index, copy.Count)), block);
                return copy;
            });

        public static Program Remove(Program program, long id)
        {
            IReadOnlyList<Block> Strip(IReadOnlyList<Block> list) =>
                list.Where(b => b.Id != id).Select(b => b.WithBody(Strip(b.Body)).WithOtherwise(Strip(b.Otherwise))).ToList();
            return new Program(Strip(program.Main), Strip(program.Magic), Strip(program.OnSprout));
        }

        /// <summary>Replaces block <paramref name="id"/> with <paramref name="transform"/> applied to it.</summary>
        public static Program Update(Program program, long id, Func<Block, Block> transform)
        {
            IReadOnlyList<Block> Walk(IReadOnlyList<Block> list) => list.Select(b =>
            {
                var changed = b.Id == id ? transform(b) : b;
                return changed.WithBody(Walk(changed.Body)).WithOtherwise(Walk(changed.Otherwise));
            }).ToList();
            return new Program(Walk(program.Main), Walk(program.Magic), Walk(program.OnSprout));
        }

        /// <summary>Ids of <paramref name="block"/> and everything inside it.</summary>
        public static HashSet<long> SubtreeIds(Block block)
        {
            var ids = new HashSet<long>();
            void Walk(Block b)
            {
                ids.Add(b.Id);
                foreach (var c in b.Body) Walk(c);
                foreach (var c in b.Otherwise) Walk(c);
            }
            Walk(block);
            return ids;
        }

        private static Program EditSlot(Program program, Slot slot, Func<IReadOnlyList<Block>, IReadOnlyList<Block>> edit)
        {
            switch (slot.Kind)
            {
                case SlotKind.Main: return program.WithMain(edit(program.Main));
                case SlotKind.Magic: return program.WithMagic(edit(program.Magic));
                case SlotKind.OnSprout: return program.WithOnSprout(edit(program.OnSprout));
            }
            IReadOnlyList<Block> Walk(IReadOnlyList<Block> list) => list.Select(b =>
            {
                var body = slot == Slot.Body(b.Id) ? edit(b.Body) : Walk(b.Body);
                var otherwise = slot == Slot.Otherwise(b.Id) ? edit(b.Otherwise) : Walk(b.Otherwise);
                return b.WithBody(body).WithOtherwise(otherwise);
            }).ToList();
            return new Program(Walk(program.Main), Walk(program.Magic), Walk(program.OnSprout));
        }
    }
}
