package com.avgogames.codesprout.core.level

import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.Board
import com.avgogames.codesprout.core.model.Direction
import com.avgogames.codesprout.core.model.Program

/** The big idea a world teaches, shown on its intro card. */
data class Concept(
    val name: String,
    val explanation: String,
    val newBlocks: List<BlockType>,
)

class World(
    val index: Int,
    val title: String,
    val tagline: String,
    val concept: Concept,
    val levels: List<Level>,
)

/**
 * One puzzle. [solution] is a known-good program used by the tests to prove the level is solvable
 * within [par] blocks; it is never shown to the child.
 */
class Level(
    val id: String,
    val worldIndex: Int,
    val number: Int,
    val title: String,
    /** What Sprout says in the speech bubble when the level opens. */
    val story: String,
    val hint: String,
    map: List<String>,
    facing: Direction,
    val palette: List<BlockType>,
    /** Block count for three stars. */
    val par: Int,
    /** Hard limit that nudges the child toward the world's new idea, or null for no limit. */
    val maxBlocks: Int?,
    val solution: Program,
) {
    val board: Board = Board.parse(map, facing)

    val label: String get() = "${worldIndex + 1}-$number"

    val usesMagic: Boolean get() = BlockType.CALL_MAGIC in palette

    /** Stars for a successful program of [blockCount] blocks: 3 at par, 2 a little over, else 1. */
    fun starsFor(blockCount: Int): Int = when {
        blockCount <= par -> 3
        blockCount <= par + maxOf(2, par / 3) -> 2
        else -> 1
    }
}
