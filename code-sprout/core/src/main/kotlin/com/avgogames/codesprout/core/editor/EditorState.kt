package com.avgogames.codesprout.core.editor

import com.avgogames.codesprout.core.model.Block
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.Program

/**
 * The tap-to-build editor: a program, an insertion [cursor], and the selected block.
 *
 * Children tap a palette block to drop it at the cursor. A new container moves the cursor inside
 * it, so the next block lands in the loop. Tapping a block selects it and puts the cursor after
 * it. All transitions are pure so they are unit tested.
 */
data class EditorState(
    val program: Program = Program(),
    val cursor: Cursor = Cursor(Slot.Main, 0),
    val selectedId: Long? = null,
) {
    val blockCount: Int get() = program.blockCount

    /** Which top-level list is on screen: the cursor's root. */
    val root: Slot get() = rootOf(cursor.slot)

    fun add(type: BlockType): EditorState {
        val id = program.maxId() + 1
        val block = ProgramEditor.newBlock(type, id)
        val inserted = ProgramEditor.insert(program, cursor, block)
        val nextCursor = if (type.isContainer) Cursor(Slot.Body(id), 0) else cursor.copy(index = cursor.index + 1)
        return copy(program = inserted, cursor = nextCursor, selectedId = id)
    }

    /** Selects block [id] and moves the cursor just after it. */
    fun select(id: Long): EditorState {
        val at = ProgramEditor.locate(program, id) ?: return this
        return copy(cursor = at.copy(index = at.index + 1), selectedId = id)
    }

    /** Selects container [id] and puts the cursor at the top of its body: tapping a loop's header. */
    fun selectInside(id: Long): EditorState {
        val block = ProgramEditor.find(program, id) ?: return this
        if (!block.type.isContainer) return select(id)
        return copy(cursor = Cursor(Slot.Body(id), 0), selectedId = id)
    }

    /** Moves the cursor to the end of [slot], for "tap here to add inside". */
    fun focus(slot: Slot): EditorState {
        val list = ProgramEditor.contents(program, slot) ?: return this
        return copy(cursor = Cursor(slot, list.size), selectedId = null)
    }

    /** Moves the cursor to the start of [slot]. */
    fun focusStart(slot: Slot): EditorState {
        ProgramEditor.contents(program, slot) ?: return this
        return copy(cursor = Cursor(slot, 0), selectedId = null)
    }

    fun delete(id: Long): EditorState {
        val block = ProgramEditor.find(program, id) ?: return this
        val at = ProgramEditor.locate(program, id) ?: return this
        val removedIds = ProgramEditor.subtreeIds(block)
        val nextProgram = ProgramEditor.remove(program, id)
        val owner = ownerOf(cursor.slot)
        val nextCursor = when {
            // The cursor was inside the deleted block: put it where the block used to be.
            owner != null && owner in removedIds -> at
            cursor.slot == at.slot && cursor.index > at.index -> cursor.copy(index = cursor.index - 1)
            else -> cursor
        }
        return EditorState(nextProgram, nextCursor, selectedId = null)
    }

    /** Cycles a Repeat block's count: 2, 3, … 9, then back to 2. */
    fun cycleTimes(id: Long): EditorState = edit(id) { block ->
        if (block is Block.Repeat) {
            val next = if (block.times >= Block.Repeat.MAX_TIMES) Block.Repeat.MIN_TIMES else block.times + 1
            block.copy(times = next)
        } else {
            block
        }
    }

    /** Cycles an If block between looking ahead, left and right. */
    fun cycleLook(id: Long): EditorState = edit(id) { block ->
        if (block is Block.IfPath) block.copy(look = block.look.next()) else block
    }

    fun clear(): EditorState = EditorState(Program(main = emptyList(), magic = program.magic), Cursor(Slot.Main, 0))

    fun clearAll(): EditorState = EditorState()

    private fun edit(id: Long, transform: (Block) -> Block): EditorState =
        copy(program = ProgramEditor.update(program, id, transform), selectedId = id)

    private fun ownerOf(slot: Slot): Long? = when (slot) {
        is Slot.Body -> slot.ownerId
        is Slot.Otherwise -> slot.ownerId
        else -> null
    }

    private fun rootOf(slot: Slot): Slot {
        var current = slot
        while (true) {
            val owner = ownerOf(current) ?: return current
            current = ProgramEditor.locate(program, owner)?.slot ?: return Slot.Main
        }
    }
}
