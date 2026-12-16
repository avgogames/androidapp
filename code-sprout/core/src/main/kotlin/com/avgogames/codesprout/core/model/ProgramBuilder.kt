package com.avgogames.codesprout.core.model

/**
 * A tiny DSL for writing programs in code, used for level reference solutions and tests:
 *
 * ```
 * program {
 *     repeat(3) { move(); turnRight() }
 *     magic { move(2) }
 * }
 * ```
 */
fun program(build: ProgramBuilder.() -> Unit): Program = ProgramBuilder(IdSource()).apply(build).build()

class IdSource(private var next: Long = 1L) {
    fun next(): Long = next++
}

@DslMarker
annotation class ProgramDsl

@ProgramDsl
open class BlockListBuilder internal constructor(protected val ids: IdSource) {
    internal val blocks = mutableListOf<Block>()

    /** Adds [steps] separate Move blocks. */
    fun move(steps: Int = 1) {
        for (i in 0 until steps) blocks += Block.Move(ids.next())
    }

    fun turnLeft() {
        blocks += Block.TurnLeft(ids.next())
    }

    fun turnRight() {
        blocks += Block.TurnRight(ids.next())
    }

    fun repeat(times: Int, body: BlockListBuilder.() -> Unit) {
        val id = ids.next()
        blocks += Block.Repeat(id, times, BlockListBuilder(ids).apply(body).blocks.toList())
    }

    fun repeatUntilGoal(body: BlockListBuilder.() -> Unit) {
        val id = ids.next()
        blocks += Block.RepeatUntilGoal(id, BlockListBuilder(ids).apply(body).blocks.toList())
    }

    fun ifPath(look: Look, then: BlockListBuilder.() -> Unit, otherwise: BlockListBuilder.() -> Unit = {}) {
        val id = ids.next()
        blocks += Block.IfPath(
            id = id,
            look = look,
            then = BlockListBuilder(ids).apply(then).blocks.toList(),
            otherwise = BlockListBuilder(ids).apply(otherwise).blocks.toList(),
        )
    }

    fun callMagic() {
        blocks += Block.CallMagic(ids.next())
    }
}

@ProgramDsl
class ProgramBuilder internal constructor(ids: IdSource) : BlockListBuilder(ids) {
    private var magic: List<Block> = emptyList()

    /** Defines the magic block (function) body. */
    fun magic(body: BlockListBuilder.() -> Unit) {
        magic = BlockListBuilder(ids).apply(body).blocks.toList()
    }

    internal fun build(): Program = Program(main = blocks.toList(), magic = magic)
}
