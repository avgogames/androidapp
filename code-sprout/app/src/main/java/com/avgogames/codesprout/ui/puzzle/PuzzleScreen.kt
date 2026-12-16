package com.avgogames.codesprout.ui.puzzle

import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.spring
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.scaleIn
import androidx.compose.animation.togetherWith
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBars
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBars
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.windowInsetsPadding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.Lightbulb
import androidx.compose.material.icons.rounded.PlayArrow
import androidx.compose.material.icons.rounded.Refresh
import androidx.compose.material.icons.rounded.Stop
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import com.avgogames.codesprout.R
import com.avgogames.codesprout.core.editor.Slot
import com.avgogames.codesprout.core.engine.Outcome
import com.avgogames.codesprout.core.level.Level
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.Tile
import com.avgogames.codesprout.ui.components.BlockGlyph
import com.avgogames.codesprout.ui.components.Chunky
import com.avgogames.codesprout.ui.components.SproutAvatar
import com.avgogames.codesprout.ui.components.style
import com.avgogames.codesprout.ui.theme.Sprout

@Composable
fun PuzzleRoute(
    onBack: () -> Unit,
    onOpenLevel: (Level) -> Unit,
    viewModel: PuzzleViewModel = viewModel(factory = PuzzleViewModel.Factory),
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    val current = state
    if (current == null) {
        Box(Modifier.fillMaxSize().background(Sprout.Cream), contentAlignment = Alignment.Center) {
            Text(stringResource(R.string.puzzle_not_found), style = MaterialTheme.typography.titleMedium)
        }
        return
    }
    val actions = remember(viewModel) {
        ProgramActions(
            onSelect = viewModel::select,
            onSelectInside = viewModel::selectInside,
            onFocus = viewModel::focus,
            onFocusStart = viewModel::focusStart,
            onDelete = viewModel::delete,
            onCycleTimes = viewModel::cycleTimes,
            onCycleLook = viewModel::cycleLook,
        )
    }
    PuzzleScreen(
        state = current,
        actions = actions,
        onBack = onBack,
        onAdd = viewModel::add,
        onPrimary = viewModel::onPrimaryAction,
        onClear = viewModel::clear,
        onShowRoot = viewModel::showRoot,
        onHint = viewModel::setHintVisible,
    )
    current.result?.let { result ->
        ResultDialog(
            result = result,
            par = current.level.par,
            onNext = { result.next?.let(onOpenLevel) ?: onBack() },
            onReplay = viewModel::replay,
        )
    }
    if (current.showHint) {
        AlertDialog(
            onDismissRequest = { viewModel.setHintVisible(false) },
            icon = { Icon(Icons.Rounded.Lightbulb, contentDescription = null, tint = Sprout.Gold) },
            title = { Text(stringResource(R.string.puzzle_hint_title), style = MaterialTheme.typography.titleLarge) },
            text = { Text(current.level.hint, style = MaterialTheme.typography.bodyLarge) },
            confirmButton = {
                TextButton(onClick = { viewModel.setHintVisible(false) }) {
                    Text(stringResource(R.string.puzzle_hint_ok), style = MaterialTheme.typography.labelLarge)
                }
            },
            containerColor = Sprout.Card,
        )
    }
}

@Composable
fun PuzzleScreen(
    state: PuzzleUiState,
    actions: ProgramActions,
    onBack: () -> Unit,
    onAdd: (BlockType) -> Unit,
    onPrimary: () -> Unit,
    onClear: () -> Unit,
    onShowRoot: (Slot) -> Unit,
    onHint: (Boolean) -> Unit,
) {
    val level = state.level
    Column(
        Modifier
            .fillMaxSize()
            .background(Sprout.Cream)
            .windowInsetsPadding(WindowInsets.statusBars),
    ) {
        TopBar(level, onBack = onBack, onHint = { onHint(true) })
        SpeechRow(speechFor(state), Modifier.padding(horizontal = 16.dp))
        Box(
            Modifier
                .weight(0.92f)
                .fillMaxWidth()
                .padding(horizontal = 16.dp, vertical = 10.dp),
            contentAlignment = Alignment.Center,
        ) {
            Box(
                Modifier
                    .shadow(6.dp, RoundedCornerShape(30.dp), ambientColor = Sprout.Hedge, spotColor = Sprout.Hedge)
                    .background(Sprout.Card, RoundedCornerShape(30.dp))
                    .padding(8.dp),
            ) {
                BoardView(
                    board = level.board,
                    robot = state.robot,
                    bumpCount = state.bumpCount,
                    resetCount = state.resetCount,
                    description = level.story,
                )
            }
        }
        CodePanel(
            state = state,
            actions = actions,
            onAdd = onAdd,
            onPrimary = onPrimary,
            onClear = onClear,
            onShowRoot = onShowRoot,
            modifier = Modifier.weight(1.08f),
        )
    }
}

@Composable
private fun TopBar(level: Level, onBack: () -> Unit, onHint: () -> Unit) {
    Row(
        Modifier
            .fillMaxWidth()
            .padding(start = 12.dp, end = 12.dp, top = 8.dp, bottom = 6.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        RoundIconButton(Icons.AutoMirrored.Rounded.ArrowBack, stringResource(R.string.puzzle_back), onBack)
        Spacer(Modifier.width(12.dp))
        Column(Modifier.weight(1f)) {
            Text(
                level.label,
                style = MaterialTheme.typography.labelMedium,
                color = worldAccent(level.worldIndex),
            )
            Text(level.title, style = MaterialTheme.typography.titleLarge, color = Sprout.Ink, maxLines = 1)
        }
        RoundIconButton(Icons.Rounded.Lightbulb, stringResource(R.string.puzzle_hint), onHint, tint = Sprout.GoldDark)
    }
}

@Composable
private fun RoundIconButton(icon: ImageVector, description: String, onClick: () -> Unit, tint: Color = Sprout.Ink) {
    Chunky(
        onClick = onClick,
        face = Sprout.Card,
        underside = Sprout.Line,
        shape = CircleShape,
        depth = 3.dp,
        contentPadding = PaddingValues(10.dp),
        contentDescription = description,
    ) {
        Icon(icon, contentDescription = null, tint = tint, modifier = Modifier.size(24.dp))
    }
}

/** What Sprout says right now. */
@Composable
private fun speechFor(state: PuzzleUiState): String = when (val phase = state.phase) {
    RunPhase.Editing -> if (state.atLimit) stringResource(R.string.puzzle_limit_reached) else state.level.story
    RunPhase.Running -> stringResource(R.string.say_running)
    is RunPhase.Finished -> when (val outcome = phase.outcome) {
        Outcome.Success -> stringResource(R.string.say_success)
        is Outcome.Bumped -> stringResource(if (outcome.tile == Tile.WATER) R.string.say_bump_water else R.string.say_bump_hedge)
        is Outcome.MissedSeeds -> stringResource(R.string.say_missed_seeds, outcome.missing)
        is Outcome.NotAtGoal -> if (outcome.missingSeeds > 0) {
            stringResource(R.string.say_not_at_goal_seeds, outcome.missingSeeds)
        } else {
            stringResource(R.string.say_not_at_goal)
        }
        Outcome.TooManySteps -> stringResource(R.string.say_too_many_steps)
        Outcome.EmptyProgram -> stringResource(R.string.say_empty)
    }
}

@Composable
private fun SpeechRow(text: String, modifier: Modifier = Modifier) {
    Row(modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
        SproutAvatar(size = 46.dp)
        Spacer(Modifier.width(8.dp))
        AnimatedContent(
            targetState = text,
            transitionSpec = {
                (fadeIn() + scaleIn(initialScale = 0.92f, animationSpec = spring(stiffness = Spring.StiffnessMediumLow)))
                    .togetherWith(fadeOut())
            },
            label = "speech",
            modifier = Modifier.weight(1f),
        ) { message ->
            Box(
                Modifier
                    .clip(RoundedCornerShape(topStart = 6.dp, topEnd = 20.dp, bottomEnd = 20.dp, bottomStart = 20.dp))
                    .background(Sprout.Card)
                    .padding(horizontal = 14.dp, vertical = 10.dp),
            ) {
                Text(message, style = MaterialTheme.typography.bodyMedium, color = Sprout.Ink)
            }
        }
    }
}

@Composable
private fun CodePanel(
    state: PuzzleUiState,
    actions: ProgramActions,
    onAdd: (BlockType) -> Unit,
    onPrimary: () -> Unit,
    onClear: () -> Unit,
    onShowRoot: (Slot) -> Unit,
    modifier: Modifier = Modifier,
) {
    val level = state.level
    val root = if (level.usesMagic) state.editor.root else Slot.Main
    Column(
        modifier
            .fillMaxWidth()
            .shadow(16.dp, RoundedCornerShape(topStart = 32.dp, topEnd = 32.dp), ambientColor = Sprout.Ink, spotColor = Sprout.Ink)
            .background(Sprout.Card, RoundedCornerShape(topStart = 32.dp, topEnd = 32.dp))
            .windowInsetsPadding(WindowInsets.navigationBars),
    ) {
        Row(
            Modifier
                .fillMaxWidth()
                .padding(start = 16.dp, end = 10.dp, top = 14.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            if (level.usesMagic) {
                RootTabs(root, enabled = state.canEdit, onShowRoot)
            } else {
                Text(stringResource(R.string.puzzle_main), style = MaterialTheme.typography.titleMedium, color = Sprout.Ink)
            }
            Spacer(Modifier.weight(1f))
            BlockCounter(state)
            TextButton(onClick = onClear, enabled = state.canEdit && !state.editor.program.isEmpty) {
                Text(stringResource(R.string.puzzle_clear), style = MaterialTheme.typography.labelLarge, color = Sprout.InkSoft)
            }
        }
        ProgramView(
            editor = state.editor,
            root = root,
            activeBlockId = state.activeBlockId,
            enabled = state.canEdit,
            actions = actions,
            modifier = Modifier
                .weight(1f)
                .fillMaxWidth()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 16.dp, vertical = 8.dp),
        )
        Box(Modifier.fillMaxWidth().height(1.dp).background(Sprout.Line))
        Row(
            Modifier
                .fillMaxWidth()
                .padding(start = 12.dp, end = 12.dp, top = 10.dp, bottom = 12.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            Row(
                Modifier
                    .weight(1f)
                    .horizontalScroll(rememberScrollState()),
                horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
                for (type in level.palette) {
                    PaletteBlock(type, enabled = state.canAdd) { onAdd(type) }
                }
            }
            Spacer(Modifier.width(10.dp))
            PrimaryButton(state.phase, onPrimary)
        }
    }
}

@Composable
private fun RootTabs(root: Slot, enabled: Boolean, onShowRoot: (Slot) -> Unit) {
    Row(
        Modifier
            .clip(RoundedCornerShape(14.dp))
            .background(Sprout.CreamDeep)
            .padding(3.dp),
    ) {
        for ((slot, label, color) in listOf(
            Triple(Slot.Main, R.string.puzzle_main, Sprout.Leaf),
            Triple(Slot.Magic, R.string.puzzle_magic, Sprout.Grape),
        )) {
            val selected = root == slot
            Box(
                Modifier
                    .clip(RoundedCornerShape(11.dp))
                    .background(if (selected) color else Color.Transparent)
                    .clickable(enabled = enabled, role = Role.Tab) { onShowRoot(slot) }
                    .padding(horizontal = 14.dp, vertical = 6.dp),
            ) {
                Text(
                    stringResource(label),
                    style = MaterialTheme.typography.labelLarge,
                    color = if (selected) Color.White else Sprout.InkSoft,
                )
            }
        }
    }
}

@Composable
private fun BlockCounter(state: PuzzleUiState) {
    val limit = state.level.maxBlocks
    val text = if (limit != null) {
        stringResource(R.string.puzzle_blocks_limit, state.blockCount, limit)
    } else {
        stringResource(R.string.puzzle_blocks, state.blockCount)
    }
    Text(
        text,
        style = MaterialTheme.typography.labelMedium,
        color = if (state.atLimit) Sprout.StopDark else Sprout.InkSoft,
        textAlign = TextAlign.End,
    )
}

@Composable
private fun PaletteBlock(type: BlockType, enabled: Boolean, onClick: () -> Unit) {
    val style = type.style()
    val label = stringResource(style.label)
    Chunky(
        onClick = onClick,
        face = style.face,
        underside = style.underside,
        enabled = enabled,
        depth = 4.dp,
        shape = RoundedCornerShape(16.dp),
        contentPadding = PaddingValues(horizontal = 12.dp, vertical = 10.dp),
        contentDescription = label,
    ) {
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
            BlockGlyph(type, size = 26.dp)
            Spacer(Modifier.height(2.dp))
            Text(label, style = MaterialTheme.typography.labelSmall, color = Color.White, maxLines = 1)
        }
    }
}

@Composable
private fun PrimaryButton(phase: RunPhase, onClick: () -> Unit) {
    val (icon, face, underside, label) = when (phase) {
        RunPhase.Editing -> Quad(Icons.Rounded.PlayArrow, Sprout.Leaf, Sprout.LeafDark, R.string.puzzle_play)
        RunPhase.Running -> Quad(Icons.Rounded.Stop, Sprout.Stop, Sprout.StopDark, R.string.puzzle_stop)
        is RunPhase.Finished -> Quad(Icons.Rounded.Refresh, Sprout.Sun, Sprout.SunDark, R.string.puzzle_reset)
    }
    Chunky(
        onClick = onClick,
        face = face,
        underside = underside,
        shape = CircleShape,
        depth = 6.dp,
        contentPadding = PaddingValues(16.dp),
        contentDescription = stringResource(label),
    ) {
        Icon(icon, contentDescription = null, tint = Color.White, modifier = Modifier.size(36.dp))
    }
}

private data class Quad(val icon: ImageVector, val face: Color, val underside: Color, val label: Int)

fun worldAccent(worldIndex: Int): Color = when (worldIndex) {
    0 -> Sprout.Sky
    1 -> Sprout.SunDark
    2 -> Sprout.Grape
    else -> Sprout.Berry
}
