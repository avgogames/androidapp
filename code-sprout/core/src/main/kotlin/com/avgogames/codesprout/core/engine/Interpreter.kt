package com.avgogames.codesprout.core.engine

import com.avgogames.codesprout.core.model.Block
import com.avgogames.codesprout.core.model.Board
import com.avgogames.codesprout.core.model.Cell
import com.avgogames.codesprout.core.model.Direction
import com.avgogames.codesprout.core.model.Program
import com.avgogames.codesprout.core.model.Tile

/** Where Sprout is after a step. */
data class RobotState(
    val cell: Cell,
    val facing: Direction,
    /** Net quarter turns since the start (right +1, left −1), so the UI never spins the long way. */
    val heading: Int,
    val collected: Set<Cell>,
)

enum class StepKind {
    MOVE,
    TURN_LEFT,
    TURN_RIGHT,

    /** An If block looked around; see [Step.pathFound]. */
    CHECK,

    /** A magic block was called. */
    CALL,

    /** Sprout tried to walk into a hedge or water and stayed put. */
    BUMP,
}

/** One visible thing that happened, in order, for the player to animate. */
data class Step(
    val blockId: Long,
    val kind: StepKind,
    val state: RobotState,
    val pickedSeed: Cell? = null,
    val pathFound: Boolean? = null,
    val bumpedInto: Cell? = null,
)

/** How a run ended. */
sealed interface Outcome {
    data object Success : Outcome

    data class Bumped(val cell: Cell, val tile: Tile) : Outcome

    /** The program finished on the flower pot but left seeds behind. */
    data class MissedSeeds(val missing: Int) : Outcome

    /** The program finished somewhere other than the flower pot. */
    data class NotAtGoal(val missingSeeds: Int) : Outcome

    /** A loop or magic block kept going for too long. */
    data object TooManySteps : Outcome

    data object EmptyProgram : Outcome
}

class RunResult(val initial: RobotState, val steps: List<Step>, val outcome: Outcome) {
    val final: RobotState get() = steps.lastOrNull()?.state ?: initial
}

/**
 * Runs a [Program] on a [Board] and records every step. Runs are pure and finish instantly; the UI
 * replays [RunResult.steps] at a child-friendly pace.
 *
 * Loops, If checks and magic calls all cost "ticks" even when they do not move Sprout, so an empty
 * forever-loop ends with [Outcome.TooManySteps] instead of hanging.
 */
class Interpreter(
    private val board: Board,
    private val maxTicks: Int = 2_000,
    private val maxCallDepth: Int = 64,
) {
    fun initialState(): RobotState = RobotState(board.start, board.startFacing, 0, emptySet())

    fun run(program: Program): RunResult {
        val initial = initialState()
        if (program.isEmpty) return RunResult(initial, emptyList(), Outcome.EmptyProgram)
        val machine = Machine(program, initial)
        machine.runList(program.main, depth = 0)
        val state = machine.state
        val missing = board.seeds.size - state.collected.size
        val outcome = machine.outcome ?: when {
            state.cell == board.goal -> Outcome.MissedSeeds(missing)
            else -> Outcome.NotAtGoal(missing)
        }
        return RunResult(initial, machine.steps.toList(), outcome)
    }

    private inner class Machine(private val program: Program, var state: RobotState) {
        val steps = mutableListOf<Step>()
        var outcome: Outcome? = null
        private var ticks = 0

        private val halted: Boolean get() = outcome != null

        fun runList(list: List<Block>, depth: Int) {
            for (block in list) {
                if (halted) return
                run(block, depth)
            }
        }

        private fun tick(): Boolean {
            ticks++
            if (ticks > maxTicks) outcome = Outcome.TooManySteps
            return !halted
        }

        private fun run(block: Block, depth: Int) {
            if (!tick()) return
            when (block) {
                is Block.Move -> move(block)
                is Block.TurnLeft -> {
                    state = state.copy(facing = state.facing.turnLeft(), heading = state.heading - 1)
                    steps += Step(block.id, StepKind.TURN_LEFT, state)
                }
                is Block.TurnRight -> {
                    state = state.copy(facing = state.facing.turnRight(), heading = state.heading + 1)
                    steps += Step(block.id, StepKind.TURN_RIGHT, state)
                }
                is Block.Repeat -> for (i in 0 until block.times) {
                    if (!tick()) return
                    runList(block.body, depth)
                }
                is Block.RepeatUntilGoal -> while (!halted) {
                    if (!tick()) return
                    runList(block.body, depth)
                }
                is Block.IfPath -> {
                    val looked = state.cell + block.look.direction(state.facing)
                    val open = board.isWalkable(looked)
                    steps += Step(block.id, StepKind.CHECK, state, pathFound = open)
                    runList(if (open) block.then else block.otherwise, depth)
                }
                is Block.CallMagic -> {
                    if (depth >= maxCallDepth) {
                        outcome = Outcome.TooManySteps
                        return
                    }
                    steps += Step(block.id, StepKind.CALL, state)
                    runList(program.magic, depth + 1)
                }
            }
        }

        private fun move(block: Block.Move) {
            val target = state.cell + state.facing
            if (!board.isWalkable(target)) {
                steps += Step(block.id, StepKind.BUMP, state, bumpedInto = target)
                outcome = Outcome.Bumped(target, board.tileAt(target))
                return
            }
            val seed = target.takeIf { it in board.seeds && it !in state.collected }
            state = state.copy(cell = target, collected = if (seed != null) state.collected + seed else state.collected)
            steps += Step(block.id, StepKind.MOVE, state, pickedSeed = seed)
            if (state.cell == board.goal && state.collected.size == board.seeds.size) {
                outcome = Outcome.Success
            }
        }
    }
}
