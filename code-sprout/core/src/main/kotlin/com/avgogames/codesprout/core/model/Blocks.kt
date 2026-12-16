package com.avgogames.codesprout.core.model

/** The kinds of blocks a child can place, in the order the palette shows them. */
enum class BlockType {
    MOVE,
    TURN_LEFT,
    TURN_RIGHT,
    REPEAT,
    REPEAT_UNTIL_GOAL,
    IF_PATH,
    CALL_MAGIC,
    ;

    val isContainer: Boolean get() = this == REPEAT || this == REPEAT_UNTIL_GOAL || this == IF_PATH
}

/** Which way an [Block.IfPath] block looks before deciding. */
enum class Look {
    AHEAD,
    LEFT,
    RIGHT,
    ;

    fun next(): Look = entries[(ordinal + 1) % entries.size]

    fun direction(facing: Direction): Direction = when (this) {
        AHEAD -> facing
        LEFT -> facing.turnLeft()
        RIGHT -> facing.turnRight()
    }
}

/**
 * One instruction in a program. Every block carries an [id] that is unique within its program,
 * so the editor can find it and the player can highlight it while it runs.
 */
sealed interface Block {
    val id: Long
    val type: BlockType

    data class Move(override val id: Long) : Block {
        override val type get() = BlockType.MOVE
    }

    data class TurnLeft(override val id: Long) : Block {
        override val type get() = BlockType.TURN_LEFT
    }

    data class TurnRight(override val id: Long) : Block {
        override val type get() = BlockType.TURN_RIGHT
    }

    /** Runs [body] a fixed number of [times]. */
    data class Repeat(override val id: Long, val times: Int, val body: List<Block> = emptyList()) : Block {
        override val type get() = BlockType.REPEAT

        init {
            require(times in MIN_TIMES..MAX_TIMES) { "Repeat times must be in $MIN_TIMES..$MAX_TIMES" }
        }

        companion object {
            const val MIN_TIMES = 2
            const val MAX_TIMES = 9
            const val DEFAULT_TIMES = 3
        }
    }

    /** Runs [body] again and again until Sprout reaches the flower with every seed. */
    data class RepeatUntilGoal(override val id: Long, val body: List<Block> = emptyList()) : Block {
        override val type get() = BlockType.REPEAT_UNTIL_GOAL
    }

    /** Runs [then] when the square in the [look] direction is path, otherwise [otherwise]. */
    data class IfPath(
        override val id: Long,
        val look: Look = Look.AHEAD,
        val then: List<Block> = emptyList(),
        val otherwise: List<Block> = emptyList(),
    ) : Block {
        override val type get() = BlockType.IF_PATH
    }

    /** Runs the program's magic block (a function). */
    data class CallMagic(override val id: Long) : Block {
        override val type get() = BlockType.CALL_MAGIC
    }
}

/** A child's whole program: the main list plus the optional magic block (function) body. */
data class Program(
    val main: List<Block> = emptyList(),
    val magic: List<Block> = emptyList(),
) {
    /** Every block counts once, containers included; this is what stars are scored on. */
    val blockCount: Int get() = countBlocks(main) + countBlocks(magic)

    val isEmpty: Boolean get() = main.isEmpty()

    /** All blocks in depth-first order, main list first. */
    fun allBlocks(): List<Block> = buildList {
        fun walk(list: List<Block>) {
            for (block in list) {
                add(block)
                block.children().forEach(::walk)
            }
        }
        walk(main)
        walk(magic)
    }

    fun maxId(): Long = allBlocks().maxOfOrNull { it.id } ?: 0L

    companion object {
        private fun countBlocks(list: List<Block>): Int =
            list.sumOf { block -> 1 + block.children().sumOf(::countBlocks) }
    }
}

/** The nested block lists of a container, in display order; empty for simple blocks. */
fun Block.children(): List<List<Block>> = when (this) {
    is Block.Repeat -> listOf(body)
    is Block.RepeatUntilGoal -> listOf(body)
    is Block.IfPath -> listOf(then, otherwise)
    else -> emptyList()
}
