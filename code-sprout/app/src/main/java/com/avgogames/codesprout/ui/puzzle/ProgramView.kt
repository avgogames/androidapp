package com.avgogames.codesprout.ui.puzzle

import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.spring
import androidx.compose.animation.core.tween
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Close
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.scale
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.PathEffect
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.unit.dp
import com.avgogames.codesprout.R
import com.avgogames.codesprout.core.editor.Cursor
import com.avgogames.codesprout.core.editor.EditorState
import com.avgogames.codesprout.core.editor.Slot
import com.avgogames.codesprout.core.model.Block
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.Look
import com.avgogames.codesprout.ui.components.BlockGlyph
import com.avgogames.codesprout.ui.components.Chunky
import com.avgogames.codesprout.ui.components.style
import com.avgogames.codesprout.ui.theme.Sprout

/** Everything the program view can ask the editor to do. */
class ProgramActions(
    val onSelect: (Long) -> Unit,
    val onSelectInside: (Long) -> Unit,
    val onFocus: (Slot) -> Unit,
    val onFocusStart: (Slot) -> Unit,
    val onDelete: (Long) -> Unit,
    val onCycleTimes: (Long) -> Unit,
    val onCycleLook: (Long) -> Unit,
)

private class ProgramContext(
    val cursor: Cursor,
    val selectedId: Long?,
    val activeId: Long?,
    val enabled: Boolean,
    val actions: ProgramActions,
)

/**
 * The child's program as a stack of chunky blocks. Loops and Ifs wrap their contents in a
 * colored bracket. A pulsing green bar shows where the next block will go.
 */
@Composable
fun ProgramView(
    editor: EditorState,
    root: Slot,
    activeBlockId: Long?,
    enabled: Boolean,
    actions: ProgramActions,
    modifier: Modifier = Modifier,
) {
    val context = ProgramContext(editor.cursor, editor.selectedId, activeBlockId, enabled, actions)
    val blocks = if (root == Slot.Magic) editor.program.magic else editor.program.main
    Column(modifier, verticalArrangement = Arrangement.spacedBy(6.dp)) {
        HatBlock(root, enabled) { actions.onFocusStart(root) }
        BlockList(blocks, root, context)
    }
}

@Composable
private fun HatBlock(root: Slot, enabled: Boolean, onClick: () -> Unit) {
    val isMagic = root == Slot.Magic
    val color = if (isMagic) Sprout.Grape else Sprout.Leaf
    Row(
        Modifier
            .clip(RoundedCornerShape(topStart = 22.dp, topEnd = 22.dp, bottomEnd = 14.dp, bottomStart = 6.dp))
            .background(color.copy(alpha = 0.14f))
            .clickable(enabled = enabled, role = Role.Button, onClick = onClick)
            .padding(horizontal = 14.dp, vertical = 9.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        BlockGlyph(if (isMagic) BlockType.CALL_MAGIC else BlockType.MOVE, size = 16.dp, color = color)
        Spacer(Modifier.width(8.dp))
        Text(
            stringResource(if (isMagic) R.string.puzzle_magic_start else R.string.puzzle_start),
            style = MaterialTheme.typography.labelMedium,
            color = if (isMagic) Sprout.GrapeDark else Sprout.LeafDark,
        )
    }
}

@Composable
private fun BlockList(blocks: List<Block>, slot: Slot, context: ProgramContext) {
    Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
        if (blocks.isEmpty()) {
            EmptySlot(
                active = context.cursor.slot == slot,
                isRoot = slot == Slot.Main || slot == Slot.Magic,
                isMagic = slot == Slot.Magic,
                enabled = context.enabled,
                onClick = { context.actions.onFocus(slot) },
            )
        }
        blocks.forEachIndexed { index, block ->
            if (context.cursor == Cursor(slot, index)) InsertionMark()
            key(block.id) { BlockItem(block, context) }
        }
        if (blocks.isNotEmpty() && context.cursor == Cursor(slot, blocks.size)) InsertionMark()
    }
}

@Composable
private fun InsertionMark() {
    val pulse = rememberInfiniteTransition(label = "cursor")
    val alpha by pulse.animateFloat(
        initialValue = 0.45f,
        targetValue = 1f,
        animationSpec = infiniteRepeatable(tween(650), RepeatMode.Reverse),
        label = "cursorAlpha",
    )
    Box(
        Modifier
            .padding(vertical = 1.dp)
            .width(64.dp)
            .height(5.dp)
            .clip(CircleShape)
            .background(Sprout.Leaf.copy(alpha = alpha)),
    )
}

@Composable
private fun EmptySlot(active: Boolean, isRoot: Boolean, isMagic: Boolean, enabled: Boolean, onClick: () -> Unit) {
    val border by animateColorAsState(if (active) Sprout.Leaf else Sprout.Line, label = "slotBorder")
    val text = when {
        !isRoot -> stringResource(R.string.puzzle_add_here)
        isMagic -> stringResource(R.string.puzzle_empty_magic)
        else -> stringResource(R.string.puzzle_empty_main)
    }
    Box(
        Modifier
            .then(if (isRoot) Modifier.fillMaxWidth() else Modifier.width(120.dp))
            .heightIn(min = 40.dp)
            .clip(RoundedCornerShape(14.dp))
            .drawBehind {
                drawRoundRect(
                    color = border,
                    cornerRadius = CornerRadius(14.dp.toPx()),
                    style = Stroke(width = 2.dp.toPx(), pathEffect = PathEffect.dashPathEffect(floatArrayOf(10f, 8f))),
                )
            }
            .clickable(enabled = enabled, role = Role.Button, onClick = onClick)
            .padding(horizontal = 14.dp, vertical = 10.dp),
        contentAlignment = Alignment.CenterStart,
    ) {
        Text(text, style = MaterialTheme.typography.bodySmall, color = if (active) Sprout.LeafDark else Sprout.InkSoft)
    }
}

@Composable
private fun BlockItem(block: Block, context: ProgramContext) {
    when (block) {
        is Block.Repeat -> ContainerBlock(block, context) {
            ParamChip(
                text = stringResource(R.string.block_repeat_times, block.times),
                description = stringResource(R.string.block_change_times, block.times),
                enabled = context.enabled,
            ) { context.actions.onCycleTimes(block.id) }
        }
        is Block.RepeatUntilGoal -> ContainerBlock(block, context) { FlowerBadge() }
        is Block.IfPath -> ContainerBlock(block, context) {
            val look = stringResource(block.look.label())
            ParamChip(
                text = look,
                description = stringResource(R.string.block_change_look, look),
                enabled = context.enabled,
            ) { context.actions.onCycleLook(block.id) }
        }
        else -> SimpleBlock(block, context)
    }
}

private fun Look.label(): Int = when (this) {
    Look.AHEAD -> R.string.look_ahead
    Look.LEFT -> R.string.look_left
    Look.RIGHT -> R.string.look_right
}

@Composable
private fun SimpleBlock(block: Block, context: ProgramContext) {
    val style = block.type.style()
    val active = context.activeId == block.id
    val selected = context.selectedId == block.id
    val scale by animateFloatAsState(if (active) 1.08f else 1f, spring(dampingRatio = 0.5f), label = "activeScale")
    Chunky(
        onClick = { context.actions.onSelect(block.id) },
        face = style.face,
        underside = style.underside,
        enabled = true,
        depth = 3.dp,
        shape = RoundedCornerShape(14.dp),
        contentPadding = PaddingValues(start = 10.dp, end = if (selected) 6.dp else 14.dp, top = 7.dp, bottom = 7.dp),
        faceBorder = blockBorder(active, selected),
        modifier = Modifier.scale(scale),
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            BlockGlyph(block.type, size = 20.dp)
            Spacer(Modifier.width(8.dp))
            Text(stringResource(style.label), style = MaterialTheme.typography.labelLarge, color = Color.White)
            if (selected && context.enabled) DeleteBubble { context.actions.onDelete(block.id) }
        }
    }
}

@Composable
private fun ContainerBlock(block: Block, context: ProgramContext, parameter: @Composable () -> Unit) {
    val style = block.type.style()
    val active = context.activeId == block.id
    val selected = context.selectedId == block.id
    val scale by animateFloatAsState(if (active) 1.05f else 1f, spring(dampingRatio = 0.5f), label = "activeScale")
    Column {
        Chunky(
            onClick = { context.actions.onSelectInside(block.id) },
            face = style.face,
            underside = style.underside,
            depth = 3.dp,
            shape = RoundedCornerShape(topStart = 14.dp, topEnd = 14.dp, bottomEnd = 14.dp, bottomStart = 4.dp),
            contentPadding = PaddingValues(start = 10.dp, end = if (selected) 6.dp else 10.dp, top = 6.dp, bottom = 6.dp),
            faceBorder = blockBorder(active, selected),
            modifier = Modifier.scale(scale),
        ) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                BlockGlyph(block.type, size = 20.dp)
                Spacer(Modifier.width(8.dp))
                Text(stringResource(style.label), style = MaterialTheme.typography.labelLarge, color = Color.White)
                Spacer(Modifier.width(8.dp))
                parameter()
                if (selected && context.enabled) DeleteBubble { context.actions.onDelete(block.id) }
            }
        }
        Bracket(style.face) { BlockList(bodyOf(block), Slot.Body(block.id), context) }
        if (block is Block.IfPath) {
            ElseLabel(style.face, context.enabled) { context.actions.onFocus(Slot.Otherwise(block.id)) }
            Bracket(style.face) { BlockList(block.otherwise, Slot.Otherwise(block.id), context) }
        }
        // The closing cap: tapping it puts the cursor after the whole container.
        Box(
            Modifier
                .width(56.dp)
                .height(14.dp)
                .clip(RoundedCornerShape(topEnd = 8.dp, bottomEnd = 8.dp, bottomStart = 8.dp))
                .background(style.face)
                .clickable(enabled = context.enabled, role = Role.Button) { context.actions.onSelect(block.id) },
        )
    }
}

private fun bodyOf(block: Block): List<Block> = when (block) {
    is Block.Repeat -> block.body
    is Block.RepeatUntilGoal -> block.body
    is Block.IfPath -> block.then
    else -> emptyList()
}

@Composable
private fun Bracket(color: Color, content: @Composable () -> Unit) {
    Box(
        Modifier
            .drawBehind { drawRect(color, Offset.Zero, Size(10.dp.toPx(), size.height)) }
            .padding(start = 18.dp, top = 6.dp, bottom = 6.dp),
    ) { content() }
}

@Composable
private fun ElseLabel(color: Color, enabled: Boolean, onClick: () -> Unit) {
    Box(
        Modifier
            .clip(RoundedCornerShape(topEnd = 10.dp, bottomEnd = 10.dp))
            .background(color)
            .clickable(enabled = enabled, role = Role.Button, onClick = onClick)
            .padding(horizontal = 12.dp, vertical = 3.dp),
    ) {
        Text(stringResource(R.string.block_else), style = MaterialTheme.typography.labelMedium, color = Color.White)
    }
}

@Composable
private fun ParamChip(text: String, description: String, enabled: Boolean, onClick: () -> Unit) {
    Box(
        Modifier
            .clip(RoundedCornerShape(10.dp))
            .background(Color.White)
            .clickable(enabled = enabled, onClickLabel = description, role = Role.Button, onClick = onClick)
            .padding(horizontal = 10.dp, vertical = 4.dp),
    ) {
        Text(text, style = MaterialTheme.typography.labelMedium, color = Sprout.Ink)
    }
}

/** "until 🌼" without an emoji: a tiny drawn flower in a white chip. */
@Composable
private fun FlowerBadge() {
    Box(
        Modifier
            .size(26.dp)
            .clip(RoundedCornerShape(10.dp))
            .background(Color.White)
            .drawBehind {
                val c = Offset(size.width / 2, size.height / 2)
                for (i in 0 until 5) {
                    val a = Math.toRadians(i * 72.0 - 90.0)
                    val p = Offset(c.x + kotlin.math.cos(a).toFloat() * size.width * 0.2f, c.y + kotlin.math.sin(a).toFloat() * size.width * 0.2f)
                    drawCircle(Sprout.Petal, size.width * 0.14f, p)
                }
                drawCircle(Sprout.PetalCenter, size.width * 0.13f, c)
            },
    )
}

@Composable
private fun DeleteBubble(onClick: () -> Unit) {
    Spacer(Modifier.width(8.dp))
    Box(
        Modifier
            .size(26.dp)
            .clip(CircleShape)
            .background(Sprout.Ink.copy(alpha = 0.28f))
            .clickable(onClickLabel = stringResource(R.string.puzzle_delete), role = Role.Button, onClick = onClick),
        contentAlignment = Alignment.Center,
    ) {
        Icon(Icons.Rounded.Close, contentDescription = stringResource(R.string.puzzle_delete), tint = Color.White, modifier = Modifier.size(16.dp))
    }
}

private fun blockBorder(active: Boolean, selected: Boolean): BorderStroke? = when {
    active -> BorderStroke(3.dp, Sprout.Gold)
    selected -> BorderStroke(3.dp, Sprout.Ink)
    else -> null
}
