using CodeSprout.Core.Model;

namespace CodeSprout.Core.Editing
{
    /// <summary>
    /// The tap-to-build editor: a program, an insertion <see cref="Cursor"/>, and the selected block.
    /// Tapping a palette block drops it at the cursor; a new loop or If moves the cursor inside it.
    /// Tapping a block selects it and puts the cursor after it. Every transition is pure and tested.
    /// </summary>
    public sealed class EditorState
    {
        public Program Program { get; }
        public Cursor Cursor { get; }

        /// <summary>The selected block's id, or 0 for none.</summary>
        public long SelectedId { get; }

        public EditorState(Program program, Cursor cursor, long selectedId = 0)
        {
            Program = program;
            Cursor = cursor;
            SelectedId = selectedId;
        }

        public static EditorState For(Program program) =>
            new EditorState(program, new Cursor(Slot.Main, program.Main.Count));

        public static readonly EditorState Empty = For(Program.Empty);

        public int BlockCount => Program.BlockCount;

        /// <summary>The top-level list the cursor is in: which tab is on screen.</summary>
        public Slot Root
        {
            get
            {
                var slot = Cursor.Slot;
                while (!slot.IsRoot)
                {
                    var at = ProgramEditor.Locate(Program, slot.OwnerId);
                    if (at == null) return Slot.Main;
                    slot = at.Value.Slot;
                }
                return slot;
            }
        }

        public EditorState Add(BlockType type)
        {
            long id = Program.MaxId() + 1;
            var inserted = ProgramEditor.Insert(Program, Cursor, ProgramEditor.NewBlock(type, id));
            var next = type.IsContainer() ? new Cursor(Slot.Body(id), 0) : Cursor.WithIndex(Cursor.Index + 1);
            return new EditorState(inserted, next, id);
        }

        /// <summary>Selects block <paramref name="id"/> and moves the cursor just after it.</summary>
        public EditorState Select(long id)
        {
            var at = ProgramEditor.Locate(Program, id);
            if (at == null) return this;
            return new EditorState(Program, at.Value.WithIndex(at.Value.Index + 1), id);
        }

        /// <summary>Selects container <paramref name="id"/> and aims at the top of its body.</summary>
        public EditorState SelectInside(long id)
        {
            var block = ProgramEditor.Find(Program, id);
            if (block == null) return this;
            if (!block.Type.IsContainer()) return Select(id);
            return new EditorState(Program, new Cursor(Slot.Body(id), 0), id);
        }

        /// <summary>Moves the cursor to the end of <paramref name="slot"/>.</summary>
        public EditorState Focus(Slot slot)
        {
            var list = ProgramEditor.Contents(Program, slot);
            if (list == null) return this;
            return new EditorState(Program, new Cursor(slot, list.Count));
        }

        /// <summary>Moves the cursor to the start of <paramref name="slot"/>.</summary>
        public EditorState FocusStart(Slot slot)
        {
            if (ProgramEditor.Contents(Program, slot) == null) return this;
            return new EditorState(Program, new Cursor(slot, 0));
        }

        public EditorState Delete(long id)
        {
            var block = ProgramEditor.Find(Program, id);
            var at = ProgramEditor.Locate(Program, id);
            if (block == null || at == null) return this;
            var removed = ProgramEditor.SubtreeIds(block);
            var program = ProgramEditor.Remove(Program, id);
            var cursor = Cursor;
            if (!cursor.Slot.IsRoot && removed.Contains(cursor.Slot.OwnerId))
            {
                // The cursor was inside the deleted block: put it where the block used to be.
                cursor = at.Value;
            }
            else if (cursor.Slot == at.Value.Slot && cursor.Index > at.Value.Index)
            {
                cursor = cursor.WithIndex(cursor.Index - 1);
            }
            return new EditorState(program, cursor);
        }

        /// <summary>Advances a block's number (repeat count, magic input, counter value or change).</summary>
        public EditorState CycleNumber(long id) =>
            new EditorState(ProgramEditor.Update(Program, id, b => b.CycleNumber()), Cursor, id);

        /// <summary>Cycles an If or While block between looking ahead, left and right.</summary>
        public EditorState CycleLook(long id) =>
            new EditorState(ProgramEditor.Update(Program, id, b => b.Type.HasLook() ? b.WithLook(b.Look.Next()) : b), Cursor, id);

        /// <summary>Empties the list on screen (the current tab) and keeps the others.</summary>
        public EditorState ClearRoot()
        {
            var root = Root;
            Program program;
            switch (root.Kind)
            {
                case SlotKind.Magic: program = Program.WithMagic(null); break;
                case SlotKind.OnSprout: program = Program.WithOnSprout(null); break;
                default: program = Program.WithMain(null); break;
            }
            return new EditorState(program, new Cursor(root, 0));
        }
    }
}
