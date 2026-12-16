package com.avgogames.codesprout.core.progress

import com.avgogames.codesprout.core.level.Level
import com.avgogames.codesprout.core.level.LevelCatalog
import com.avgogames.codesprout.core.model.Program
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import java.io.File

/**
 * Stars earned per level and the child's last program per level, stored as small text files in
 * [directory]. Writes go to a temp file and are renamed into place, so a crash never leaves a
 * half-written file.
 */
class ProgressRepository(
    private val directory: File,
    private val io: CoroutineDispatcher = Dispatchers.IO,
    private val levels: List<Level> = LevelCatalog.levels,
) {
    private val _stars = MutableStateFlow<Map<String, Int>>(emptyMap())

    /** Best stars per level id; levels never finished are absent. */
    val stars: StateFlow<Map<String, Int>> = _stars.asStateFlow()

    private val mutex = Mutex()
    private var loaded = false

    private val starsFile get() = File(directory, "stars.txt")

    private fun programFile(levelId: String) = File(File(directory, "programs"), "$levelId.txt")

    suspend fun load() = mutex.withLock {
        if (loaded) return@withLock
        val known = levels.mapTo(HashSet()) { it.id }
        val parsed = withContext(io) {
            if (!starsFile.exists()) return@withContext emptyMap()
            starsFile.readLines().mapNotNull { line ->
                val (id, value) = line.split('=').takeIf { it.size == 2 } ?: return@mapNotNull null
                val stars = value.trim().toIntOrNull()?.takeIf { it in 1..3 } ?: return@mapNotNull null
                if (id in known) id to stars else null
            }.toMap()
        }
        _stars.value = parsed
        loaded = true
    }

    /** Keeps the best result: replaying a level for fewer stars never lowers the score. */
    suspend fun recordSuccess(levelId: String, stars: Int) {
        require(stars in 1..3)
        mutex.withLock {
            _stars.update { current -> current + (levelId to maxOf(stars, current[levelId] ?: 0)) }
            val snapshot = _stars.value
            withContext(io) {
                writeAtomically(starsFile, snapshot.entries.sortedBy { it.key }.joinToString("\n") { "${it.key}=${it.value}" })
            }
        }
    }

    suspend fun saveProgram(levelId: String, program: Program) = withContext(io) {
        writeAtomically(programFile(levelId), ProgramCodec.encode(program))
    }

    suspend fun loadProgram(levelId: String): Program? = withContext(io) {
        val file = programFile(levelId)
        if (file.exists()) ProgramCodec.decode(file.readText()) else null
    }

    suspend fun resetAll() = mutex.withLock {
        withContext(io) { directory.deleteRecursively() }
        _stars.value = emptyMap()
    }

    private fun writeAtomically(target: File, text: String) {
        target.parentFile?.mkdirs()
        val temp = File(target.parentFile, "${target.name}.tmp")
        temp.writeText(text)
        if (!temp.renameTo(target)) {
            target.delete()
            check(temp.renameTo(target)) { "Could not save ${target.name}" }
        }
    }
}

/** Levels unlock in order: the first one is always open, each next one opens when the previous is solved. */
object Unlocks {
    fun isUnlocked(level: Level, stars: Map<String, Int>, levels: List<Level> = LevelCatalog.levels): Boolean {
        val index = levels.indexOf(level)
        return index <= 0 || (stars[levels[index - 1].id] ?: 0) > 0
    }

    /** The first unsolved, unlocked level: where "Play" on the home screen takes you. */
    fun nextToPlay(stars: Map<String, Int>, levels: List<Level> = LevelCatalog.levels): Level =
        levels.firstOrNull { (stars[it.id] ?: 0) == 0 } ?: levels.last()
}
