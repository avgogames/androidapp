package com.avgogames.codesprout.ui.puzzle

import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.createSavedStateHandle
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.initializer
import androidx.lifecycle.viewmodel.viewModelFactory
import com.avgogames.codesprout.core.editor.Cursor
import com.avgogames.codesprout.core.editor.EditorState
import com.avgogames.codesprout.core.editor.Slot
import com.avgogames.codesprout.core.engine.Interpreter
import com.avgogames.codesprout.core.engine.Outcome
import com.avgogames.codesprout.core.engine.RobotState
import com.avgogames.codesprout.core.engine.StepKind
import com.avgogames.codesprout.core.level.Level
import com.avgogames.codesprout.core.level.LevelCatalog
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.progress.ProgressRepository
import com.avgogames.codesprout.ui.appContainer
import com.avgogames.codesprout.ui.navigation.Routes
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch

/** Whether the child is building, watching Sprout run, or looking at how the run ended. */
sealed interface RunPhase {
    data object Editing : RunPhase

    data object Running : RunPhase

    data class Finished(val outcome: Outcome) : RunPhase
}

data class PuzzleResult(val stars: Int, val blockCount: Int, val next: Level?)

data class PuzzleUiState(
    val level: Level,
    val editor: EditorState = EditorState(),
    val phase: RunPhase = RunPhase.Editing,
    val robot: RobotState,
    /** The block that is running right now, highlighted in the program. */
    val activeBlockId: Long? = null,
    /** Increments on every bump so the board can play a one-shot wobble. */
    val bumpCount: Int = 0,
    /** Increments when the robot jumps back to the start, so the board snaps instead of sliding. */
    val resetCount: Int = 0,
    val result: PuzzleResult? = null,
    val showHint: Boolean = false,
) {
    val blockCount: Int get() = editor.blockCount

    val atLimit: Boolean get() = level.maxBlocks?.let { blockCount >= it } ?: false

    val canEdit: Boolean get() = phase != RunPhase.Running

    val canAdd: Boolean get() = canEdit && !atLimit
}

class PuzzleViewModel(
    savedState: SavedStateHandle,
    private val progress: ProgressRepository,
    private val appScope: CoroutineScope,
) : ViewModel() {
    private val levelId: String = checkNotNull(savedState[Routes.LEVEL_ID])

    /** Null when the id is unknown (for example after an update removed a level). */
    val level: Level? = LevelCatalog.level(levelId)

    private val interpreter = level?.let { Interpreter(it.board) }

    private val _uiState = MutableStateFlow(
        level?.let { PuzzleUiState(level = it, robot = Interpreter(it.board).initialState()) },
    )
    val uiState: StateFlow<PuzzleUiState?> = _uiState.asStateFlow()

    private var runJob: Job? = null
    private var saveJob: Job? = null

    init {
        if (level != null) {
            viewModelScope.launch {
                val saved = progress.loadProgram(level.id) ?: return@launch
                update { it.copy(editor = EditorState(saved, Cursor(Slot.Main, saved.main.size))) }
            }
        }
    }

    // ------------------------------------------------------------------ editing

    fun add(type: BlockType) = edit { if (it.canAdd) it.editor.add(type) else it.editor }

    fun select(id: Long) = edit { it.editor.select(id) }

    fun focus(slot: Slot) = edit { it.editor.focus(slot) }

    fun focusStart(slot: Slot) = edit { it.editor.focusStart(slot) }

    fun selectInside(id: Long) = edit { it.editor.selectInside(id) }

    fun delete(id: Long) = edit { it.editor.delete(id) }

    fun cycleTimes(id: Long) = edit { it.editor.cycleTimes(id) }

    fun cycleLook(id: Long) = edit { it.editor.cycleLook(id) }

    fun clear() = edit { it.editor.clear() }

    fun showRoot(root: Slot) = edit { it.editor.focus(root) }

    fun setHintVisible(visible: Boolean) = update { it.copy(showHint = visible) }

    /** Any edit puts Sprout back at the start, so the board always matches the program. */
    private fun edit(change: (PuzzleUiState) -> EditorState) {
        val state = _uiState.value ?: return
        if (!state.canEdit) return
        val editor = change(state)
        if (editor == state.editor) return
        _uiState.value = backToStart(state).copy(editor = editor)
        if (editor.program != state.editor.program) scheduleSave()
    }

    private fun scheduleSave() {
        val state = _uiState.value ?: return
        saveJob?.cancel()
        saveJob = appScope.launch {
            delay(SAVE_DEBOUNCE_MS)
            progress.saveProgram(state.level.id, state.editor.program)
        }
    }

    // ------------------------------------------------------------------ running

    /** The big button: Play when editing, Stop while running, Try again after a miss. */
    fun onPrimaryAction() {
        val state = _uiState.value ?: return
        when (state.phase) {
            RunPhase.Editing -> play()
            RunPhase.Running -> stop()
            is RunPhase.Finished -> update { backToStart(it) }
        }
    }

    fun replay() = update { backToStart(it).copy(result = null) }

    fun dismissResult() = update { it.copy(result = null) }

    private fun play() {
        val state = _uiState.value ?: return
        val interpreter = interpreter ?: return
        val run = interpreter.run(state.editor.program)
        update { it.copy(phase = RunPhase.Running, editor = it.editor.copy(selectedId = null)) }
        runJob = viewModelScope.launch {
            for (step in run.steps) {
                update {
                    it.copy(
                        robot = step.state,
                        activeBlockId = step.blockId,
                        bumpCount = if (step.kind == StepKind.BUMP) it.bumpCount + 1 else it.bumpCount,
                    )
                }
                delay(
                    when (step.kind) {
                        StepKind.CHECK, StepKind.CALL -> QUICK_STEP_MS
                        StepKind.BUMP -> BUMP_STEP_MS
                        else -> STEP_MS
                    },
                )
            }
            finish(run.outcome)
        }
    }

    private suspend fun finish(outcome: Outcome) {
        val state = _uiState.value ?: return
        val level = state.level
        if (outcome == Outcome.Success) {
            val stars = level.starsFor(state.blockCount)
            update {
                it.copy(
                    phase = RunPhase.Finished(outcome),
                    activeBlockId = null,
                    result = PuzzleResult(stars, it.blockCount, LevelCatalog.next(level)),
                )
            }
            appScope.launch {
                progress.recordSuccess(level.id, stars)
                progress.saveProgram(level.id, state.editor.program)
            }
        } else {
            update { it.copy(phase = RunPhase.Finished(outcome), activeBlockId = null) }
        }
    }

    private fun stop() {
        runJob?.cancel()
        update { backToStart(it) }
    }

    private fun backToStart(state: PuzzleUiState): PuzzleUiState {
        runJob?.cancel()
        val moved = state.robot != interpreter?.initialState()
        return state.copy(
            phase = RunPhase.Editing,
            robot = interpreter?.initialState() ?: state.robot,
            activeBlockId = null,
            resetCount = if (moved) state.resetCount + 1 else state.resetCount,
        )
    }

    private inline fun update(change: (PuzzleUiState) -> PuzzleUiState) {
        _uiState.update { current -> current?.let(change) }
    }

    companion object {
        private const val STEP_MS = 420L
        private const val QUICK_STEP_MS = 260L
        private const val BUMP_STEP_MS = 520L
        private const val SAVE_DEBOUNCE_MS = 400L

        val Factory: ViewModelProvider.Factory = viewModelFactory {
            initializer {
                val container = appContainer()
                PuzzleViewModel(createSavedStateHandle(), container.progress, container.appScope)
            }
        }
    }
}
