package com.avgogames.codesprout.core

import com.avgogames.codesprout.core.engine.Interpreter
import com.avgogames.codesprout.core.engine.Outcome
import com.avgogames.codesprout.core.engine.StepKind
import com.avgogames.codesprout.core.model.Board
import com.avgogames.codesprout.core.model.Cell
import com.avgogames.codesprout.core.model.Direction
import com.avgogames.codesprout.core.model.Look
import com.avgogames.codesprout.core.model.Program
import com.avgogames.codesprout.core.model.Tile
import com.avgogames.codesprout.core.model.program
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class InterpreterTest {
    private val corridor = Board.parse(listOf("S.*.G"), Direction.RIGHT)

    @Test
    fun `moving onto the goal with all seeds succeeds and stops`() {
        val result = Interpreter(corridor).run(program { move(4); turnLeft() })
        assertEquals(Outcome.Success, result.outcome)
        assertEquals(4, result.steps.size)
        assertEquals(Cell(2, 0), result.steps[1].pickedSeed)
    }

    @Test
    fun `walking off the board bumps`() {
        val result = Interpreter(corridor).run(program { turnLeft(); move() })
        assertEquals(Outcome.Bumped(Cell(0, -1), Tile.HEDGE), result.outcome)
        assertEquals(StepKind.BUMP, result.steps.last().kind)
        assertEquals(Cell(0, 0), result.final.cell)
    }

    @Test
    fun `water is reported as the bumped tile`() {
        val board = Board.parse(listOf("S~G"), Direction.RIGHT)
        assertEquals(Outcome.Bumped(Cell(1, 0), Tile.WATER), Interpreter(board).run(program { move() }).outcome)
    }

    @Test
    fun `reaching the goal without every seed keeps going and then reports missed seeds`() {
        val board = Board.parse(listOf("*S.G"), Direction.RIGHT)
        assertEquals(Outcome.MissedSeeds(1), Interpreter(board).run(program { move(2) }).outcome)
    }

    @Test
    fun `stopping short reports not at goal`() {
        assertEquals(Outcome.NotAtGoal(0), Interpreter(corridor).run(program { move(3) }).outcome.let {
            // Seed at x=2 was collected by then.
            it
        })
        assertEquals(Outcome.NotAtGoal(1), Interpreter(corridor).run(program { move() }).outcome)
    }

    @Test
    fun `empty program is its own outcome`() {
        assertEquals(Outcome.EmptyProgram, Interpreter(corridor).run(Program()).outcome)
    }

    @Test
    fun `repeat runs its body the given number of times`() {
        val result = Interpreter(corridor).run(program { repeat(3) { move() } })
        assertEquals(Cell(3, 0), result.final.cell)
    }

    @Test
    fun `an empty forever loop ends as too many steps`() {
        val result = Interpreter(corridor).run(program { repeatUntilGoal { } })
        assertEquals(Outcome.TooManySteps, result.outcome)
    }

    @Test
    fun `turning in place forever ends as too many steps`() {
        val result = Interpreter(corridor).run(program { repeatUntilGoal { turnLeft() } })
        assertEquals(Outcome.TooManySteps, result.outcome)
    }

    @Test
    fun `endless recursion through magic is stopped`() {
        val result = Interpreter(corridor).run(program { magic { callMagic() }; callMagic() })
        assertEquals(Outcome.TooManySteps, result.outcome)
    }

    @Test
    fun `magic runs its body each time it is called`() {
        val result = Interpreter(corridor).run(program { magic { move(2) }; callMagic(); callMagic() })
        assertEquals(Outcome.Success, result.outcome)
        assertEquals(2, result.steps.count { it.kind == StepKind.CALL })
    }

    @Test
    fun `if path checks the chosen side relative to facing`() {
        val board = Board.parse(listOf("#G#", "#S#"), Direction.RIGHT)
        val result = Interpreter(board).run(
            program { ifPath(Look.LEFT, then = { turnLeft(); move() }, otherwise = { turnRight() }) },
        )
        assertEquals(Outcome.Success, result.outcome)
        assertEquals(true, result.steps.first().pathFound)
    }

    @Test
    fun `heading counts net quarter turns so the robot never spins the long way`() {
        val result = Interpreter(corridor).run(program { turnLeft(); turnLeft(); turnLeft() })
        assertEquals(-3, result.final.heading)
        assertEquals(Direction.DOWN, result.final.facing)
    }

    @Test
    fun `seeds are only picked up once`() {
        val board = Board.parse(listOf("S*.G"), Direction.RIGHT)
        val result = Interpreter(board).run(program { move(); turnLeft(); turnLeft(); move(); turnLeft(); turnLeft(); move(3) })
        assertEquals(Outcome.Success, result.outcome)
        assertEquals(1, result.steps.count { it.pickedSeed != null })
        assertTrue(result.final.collected.contains(Cell(1, 0)))
    }
}
