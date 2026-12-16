package com.avgogames.codesprout.core

import com.avgogames.codesprout.core.engine.Interpreter
import com.avgogames.codesprout.core.engine.Outcome
import com.avgogames.codesprout.core.level.LevelCatalog
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class LevelCatalogTest {
    private val levels = LevelCatalog.levels

    @Test
    fun `there are four worlds and 27 levels`() {
        assertEquals(4, LevelCatalog.worlds.size)
        assertEquals(27, levels.size)
    }

    @Test
    fun `level ids are unique and stable`() {
        assertEquals(levels.size, levels.map { it.id }.toSet().size)
        assertEquals("w1-l1", levels.first().id)
        assertEquals("w4-l6", levels.last().id)
    }

    @Test
    fun `every reference solution solves its level`() {
        for (level in levels) {
            val result = Interpreter(level.board).run(level.solution)
            assertEquals("${level.label} ${level.title}", Outcome.Success, result.outcome)
        }
    }

    @Test
    fun `every reference solution earns three stars and fits the block limit`() {
        for (level in levels) {
            val count = level.solution.blockCount
            assertEquals("${level.label} par", level.par, count)
            assertEquals(3, level.starsFor(count))
            level.maxBlocks?.let { assertTrue("${level.label} over limit", count <= it) }
        }
    }

    @Test
    fun `solutions only use blocks from the level palette`() {
        for (level in levels) {
            val used = level.solution.allBlocks().map { it.type }.toSet()
            assertTrue("${level.label} uses $used", level.palette.containsAll(used))
        }
    }

    @Test
    fun `the start square is never already the finished goal`() {
        for (level in levels) {
            val board = level.board
            assertTrue(level.label, board.start != board.goal || board.seeds.isNotEmpty())
        }
    }

    @Test
    fun `next walks through every level in order`() {
        var level = levels.first()
        var count = 1
        while (true) {
            level = LevelCatalog.next(level) ?: break
            count++
        }
        assertEquals(levels.size, count)
    }
}
