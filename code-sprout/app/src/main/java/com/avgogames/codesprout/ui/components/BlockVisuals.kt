package com.avgogames.codesprout.ui.components

import androidx.annotation.StringRes
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.size
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.scale
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.avgogames.codesprout.R
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.ui.theme.Sprout

/** Color and name of each block kind. Colors group blocks by idea, the same in palette and program. */
data class BlockStyle(val face: Color, val underside: Color, @StringRes val label: Int)

fun BlockType.style(): BlockStyle = when (this) {
    BlockType.MOVE -> BlockStyle(Sprout.Sky, Sprout.SkyDark, R.string.block_move)
    BlockType.TURN_LEFT -> BlockStyle(Sprout.Sky, Sprout.SkyDark, R.string.block_turn_left)
    BlockType.TURN_RIGHT -> BlockStyle(Sprout.Sky, Sprout.SkyDark, R.string.block_turn_right)
    BlockType.REPEAT -> BlockStyle(Sprout.Sun, Sprout.SunDark, R.string.block_repeat)
    BlockType.REPEAT_UNTIL_GOAL -> BlockStyle(Sprout.Sun, Sprout.SunDark, R.string.block_repeat_until)
    BlockType.IF_PATH -> BlockStyle(Sprout.Berry, Sprout.BerryDark, R.string.block_if)
    BlockType.CALL_MAGIC -> BlockStyle(Sprout.Grape, Sprout.GrapeDark, R.string.block_magic)
}

/** A simple white pictogram for a block, drawn so pre-readers can tell blocks apart. */
@Composable
fun BlockGlyph(type: BlockType, modifier: Modifier = Modifier, size: Dp = 22.dp, color: Color = Color.White) {
    Canvas(modifier.size(size)) { drawGlyph(type, color) }
}

private fun DrawScope.drawGlyph(type: BlockType, color: Color) {
    val w = size.width
    val stroke = Stroke(width = w * 0.13f, cap = StrokeCap.Round, join = StrokeJoin.Round)
    when (type) {
        BlockType.MOVE -> {
            drawLine(color, Offset(w * 0.5f, w * 0.86f), Offset(w * 0.5f, w * 0.2f), stroke.width, StrokeCap.Round)
            arrowHead(Offset(w * 0.5f, w * 0.16f), pointing = 0f, color = color, stroke = stroke)
        }
        BlockType.TURN_LEFT -> turnArrow(color, stroke)
        BlockType.TURN_RIGHT -> scale(-1f, 1f) { turnArrow(color, stroke) }
        BlockType.REPEAT -> loopArrow(color, stroke)
        BlockType.REPEAT_UNTIL_GOAL -> {
            loopArrow(color, stroke)
            drawCircle(color, w * 0.1f, Offset(w * 0.5f, w * 0.5f))
        }
        BlockType.IF_PATH -> {
            // A fork in the road: one path in, two out.
            drawLine(color, Offset(w * 0.5f, w * 0.88f), Offset(w * 0.5f, w * 0.55f), stroke.width, StrokeCap.Round)
            val fork = Path().apply {
                moveTo(w * 0.22f, w * 0.18f)
                lineTo(w * 0.5f, w * 0.55f)
                lineTo(w * 0.78f, w * 0.18f)
            }
            drawPath(fork, color, style = stroke)
        }
        BlockType.CALL_MAGIC -> {
            val c = Offset(w * 0.46f, w * 0.54f)
            val r = w * 0.4f
            val star = Path().apply {
                moveTo(c.x, c.y - r)
                quadraticTo(c.x, c.y, c.x + r, c.y)
                quadraticTo(c.x, c.y, c.x, c.y + r)
                quadraticTo(c.x, c.y, c.x - r, c.y)
                quadraticTo(c.x, c.y, c.x, c.y - r)
                close()
            }
            drawPath(star, color)
            drawCircle(color, w * 0.08f, Offset(w * 0.84f, w * 0.18f))
        }
    }
}

private fun DrawScope.turnArrow(color: Color, stroke: Stroke) {
    val w = size.width
    val path = Path().apply {
        moveTo(w * 0.68f, w * 0.88f)
        lineTo(w * 0.68f, w * 0.52f)
        quadraticTo(w * 0.68f, w * 0.3f, w * 0.46f, w * 0.3f)
        lineTo(w * 0.24f, w * 0.3f)
    }
    drawPath(path, color, style = stroke)
    arrowHead(Offset(w * 0.18f, w * 0.3f), pointing = -90f, color = color, stroke = stroke)
}

private fun DrawScope.loopArrow(color: Color, stroke: Stroke) {
    val w = size.width
    val inset = w * 0.16f
    drawArc(
        color = color,
        startAngle = -60f,
        sweepAngle = 290f,
        useCenter = false,
        topLeft = Offset(inset, inset),
        size = Size(w - inset * 2, w - inset * 2),
        style = stroke,
    )
    // Arrow head at the end of the arc (angle 230° from +x, clockwise in screen space).
    val r = (w - inset * 2) / 2
    val angle = Math.toRadians(230.0)
    val tip = Offset(w / 2 + r * kotlin.math.cos(angle).toFloat(), w / 2 + r * kotlin.math.sin(angle).toFloat())
    arrowHead(tip, pointing = 50f, color = color, stroke = stroke)
}

/** A "V" arrow head at [tip]; [pointing] is degrees clockwise from straight up. */
private fun DrawScope.arrowHead(tip: Offset, pointing: Float, color: Color, stroke: Stroke) {
    val w = size.width * 0.2f
    val rad = Math.toRadians(pointing.toDouble())
    fun rotated(dx: Float, dy: Float): Offset {
        val cos = kotlin.math.cos(rad).toFloat()
        val sin = kotlin.math.sin(rad).toFloat()
        return Offset(tip.x + dx * cos - dy * sin, tip.y + dx * sin + dy * cos)
    }
    val path = Path().apply {
        val left = rotated(-w, w)
        val right = rotated(w, w)
        moveTo(left.x, left.y)
        lineTo(tip.x, tip.y)
        lineTo(right.x, right.y)
    }
    drawPath(path, color, style = stroke)
}
