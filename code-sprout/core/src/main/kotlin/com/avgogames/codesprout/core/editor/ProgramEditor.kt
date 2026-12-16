package com.avgogames.codesprout.core.editor

import com.avgogames.codesprout.core.model.Block
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.Program
import com.avgogames.codesprout.core.model.children

/** A list of blocks that the child can add to. */
sealed interface Slot {
    data object Main : Slot

    data object Magic : Slot

    /** The body of a Repeat, Repeat-until, or the "then" part of an If. */
    data class Body(val ownerId: Long) : Slot

    /** The "else" part of an If. */
    data class Otherwise(val ownerId: Long) : Slot
}

/** Where the next block from the palette goes: before item [index] of [slot]. */
data class Cursor(val slot: Slot, val index: Int)

/** Pure, immutable edits on a [Program]. Every function returns a new program. */
object ProgramEditor {
    fun newBlock(type: BlockType, id: Long): Block = when (type) {
        BlockType.MOVE -> Block.Move(id)
        BlockType.TURN_LEFT -> Block.TurnLeft(id)
        BlockType.TURN_RIGHT -> Block.TurnRight(id)
        BlockType.REPEAT -> Block.Repeat(id, Block.Repeat.DEFAULT_TIMES)
        BlockType.REPEAT_UNTIL_GOAL -> Block.RepeatUntilGoal(id)
        BlockType.IF_PATH -> Block.IfPath(id)
        BlockType.CALL_MAGIC -> Block.CallMagic(id)
    }

    /** The blocks in [slot], or null if its owner block no longer exists. */
    fun contents(program: Program, slot: Slot): List<Block>? = when (slot) {
        Slot.Main -> program.main
        Slot.Magic -> program.magic
        is Slot.Body -> when (val owner = find(program, slot.ownerId)) {
            is Block.Repeat -> owner.body
            is Block.RepeatUntilGoal -> owner.body
            is Block.IfPath -> owner.then
            else -> null
        }
        is Slot.Otherwise -> (find(program, slot.ownerId) as? Block.IfPath)?.otherwise
    }

    fun find(program: Program, id: Long): Block? = program.allBlocks().firstOrNull { it.id == id }

    /** The slot holding block [id] and its index there. */
    fun locate(program: Program, id: Long): Cursor? {
        fun search(list: List<Block>, slot: Slot): Cursor? {
            list.forEachIndexed { index, block ->
                if (block.id == id) return Cursor(slot, index)
                val found = when (block) {
                    is Block.Repeat -> search(block.body, Slot.Body(block.id))
                    is Block.RepeatUntilGoal -> search(block.body, Slot.Body(block.id))
                    is Block.IfPath -> search(block.then, Slot.Body(block.id))
                        ?: search(block.otherwise, Slot.Otherwise(block.id))
                    else -> null
                }
                if (found != null) return found
            }
            return null
        }
        return search(program.main, Slot.Main) ?: search(program.magic, Slot.Magic)
    }

    fun insert(program: Program, cursor: Cursor, block: Block): Program = editSlot(program, cursor.slot) { list ->
        val index = cursor.index.coerceIn(0, list.size)
        list.toMutableList().apply { add(index, block) }
    }

    fun remove(program: Program, id: Long): Program {
        fun strip(list: List<Block>): List<Block> = list.filter { it.id != id }.map { block ->
            when (block) {
                is Block.Repeat -> block.copy(body = strip(block.body))
                is Block.RepeatUntilGoal -> block.copy(body = strip(block.body))
                is Block.IfPath -> block.copy(then = strip(block.then), otherwise = strip(block.otherwise))
                else -> block
            }
        }
        return Program(main = strip(program.main), magic = strip(program.magic))
    }

    /** Replaces block [id] with [transform] applied to it. */
    fun update(program: Program, id: Long, transform: (Block) -> Block): Program {
        fun walk(list: List<Block>): List<Block> = list.map { block ->
            val changed = if (block.id == id) transform(block) else block
            when (changed) {
                is Block.Repeat -> changed.copy(body = walk(changed.body))
                is Block.RepeatUntilGoal -> changed.copy(body = walk(changed.body))
                is Block.IfPath -> changed.copy(then = walk(changed.then), otherwise = walk(changed.otherwise))
                else -> changed
            }
        }
        return Program(main = walk(program.main), magic = walk(program.magic))
    }

    /** Ids of [block] and everything nested inside it. */
    fun subtreeIds(block: Block): Set<Long> = buildSet {
        fun walk(b: Block) {
            add(b.id)
            b.children().forEach { list -> list.forEach(::walk) }
        }
        walk(block)
    }

    private fun editSlot(program: Program, slot: Slot, edit: (List<Block>) -> List<Block>): Program {
        fun walk(list: List<Block>): List<Block> = list.map { block ->
            when (block) {
                is Block.Repeat ->
                    block.copy(body = if (slot == Slot.Body(block.id)) edit(block.body) else walk(block.body))
                is Block.RepeatUntilGoal ->
                    block.copy(body = if (slot == Slot.Body(block.id)) edit(block.body) else walk(block.body))
                is Block.IfPath -> block.copy(
                    then = if (slot == Slot.Body(block.id)) edit(block.then) else walk(block.then),
                    otherwise = if (slot == Slot.Otherwise(block.id)) edit(block.otherwise) else walk(block.otherwise),
                )
                else -> block
            }
        }
        return when (slot) {
            Slot.Main -> program.copy(main = edit(program.main))
            Slot.Magic -> program.copy(magic = edit(program.magic))
            else -> Program(main = walk(program.main), magic = walk(program.magic))
        }
    }
}
