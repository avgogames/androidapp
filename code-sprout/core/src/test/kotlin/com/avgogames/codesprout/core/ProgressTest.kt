package com.avgogames.codesprout.core

import com.avgogames.codesprout.core.level.LevelCatalog
import com.avgogames.codesprout.core.progress.ProgramCodec
import com.avgogames.codesprout.core.progress.ProgressRepository
import com.avgogames.codesprout.core.progress.Unlocks
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.TemporaryFolder

class ProgressTest {
    @get:Rule
    val temp = TemporaryFolder()

    @Test
    fun `every reference solution survives the codec`() {
        for (level in LevelCatalog.levels) {
            val encoded = ProgramCodec.encode(level.solution)
            val decoded = ProgramCodec.decode(encoded)
            assertEquals(level.label, encoded, decoded?.let(ProgramCodec::encode))
            assertEquals(level.solution.blockCount, decoded?.blockCount)
        }
    }

    @Test
    fun `corrupt program text decodes to null`() {
        assertNull(ProgramCodec.decode("MMX | "))
        assertNull(ProgramCodec.decode("P3[M"))
        assertNull(ProgramCodec.decode("no separator"))
    }

    @Test
    fun `stars keep the best score and persist`() = runTest {
        val dispatcher = StandardTestDispatcher(testScheduler)
        val dir = temp.newFolder("progress")
        val repo = ProgressRepository(dir, dispatcher)
        repo.load()
        repo.recordSuccess("w1-l1", 3)
        repo.recordSuccess("w1-l1", 1)
        assertEquals(3, repo.stars.value["w1-l1"])

        val reopened = ProgressRepository(dir, dispatcher)
        reopened.load()
        assertEquals(mapOf("w1-l1" to 3), reopened.stars.value)
    }

    @Test
    fun `programs are saved per level`() = runTest {
        val dispatcher = StandardTestDispatcher(testScheduler)
        val repo = ProgressRepository(temp.newFolder("p"), dispatcher)
        val level = LevelCatalog.levels[20]
        repo.saveProgram(level.id, level.solution)
        assertEquals(ProgramCodec.encode(level.solution), repo.loadProgram(level.id)?.let(ProgramCodec::encode))
        assertNull(repo.loadProgram("w1-l2"))
    }

    @Test
    fun `unknown ids and bad values in the stars file are ignored`() = runTest {
        val dispatcher = StandardTestDispatcher(testScheduler)
        val dir = temp.newFolder("bad")
        java.io.File(dir, "stars.txt").writeText("w1-l1=2\nghost=3\nw1-l2=9\ngarbage")
        val repo = ProgressRepository(dir, dispatcher)
        repo.load()
        assertEquals(mapOf("w1-l1" to 2), repo.stars.value)
    }

    @Test
    fun `reset clears everything`() = runTest {
        val dispatcher = StandardTestDispatcher(testScheduler)
        val dir = temp.newFolder("reset")
        val repo = ProgressRepository(dir, dispatcher)
        repo.recordSuccess("w1-l1", 2)
        repo.resetAll()
        assertTrue(repo.stars.value.isEmpty())
        assertFalse(java.io.File(dir, "stars.txt").exists())
    }

    @Test
    fun `levels unlock one after another`() {
        val levels = LevelCatalog.levels
        assertTrue(Unlocks.isUnlocked(levels[0], emptyMap()))
        assertFalse(Unlocks.isUnlocked(levels[1], emptyMap()))
        assertTrue(Unlocks.isUnlocked(levels[1], mapOf(levels[0].id to 1)))
        assertEquals(levels[1], Unlocks.nextToPlay(mapOf(levels[0].id to 1)))
    }
}
