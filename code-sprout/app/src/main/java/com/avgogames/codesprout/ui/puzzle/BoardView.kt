package com.avgogames.codesprout.ui.puzzle

import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.LinearEasing
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.keyframes
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import com.avgogames.codesprout.core.engine.RobotState
import com.avgogames.codesprout.core.model.Board
import com.avgogames.codesprout.core.model.Cell
import com.avgogames.codesprout.core.model.Tile
import com.avgogames.codesprout.ui.components.drawFlowerPot
import com.avgogames.codesprout.ui.components.drawHedge
import com.avgogames.codesprout.ui.components.drawSeed
import com.avgogames.codesprout.ui.components.drawSprout
import com.avgogames.codesprout.ui.components.drawWater
import com.avgogames.codesprout.ui.theme.Sprout
import kotlinx.coroutines.launch

/**
 * The garden: tiles, seeds, the flower pot and Sprout. Sprout glides between squares, turns the
 * short way round, wobbles on a bump, and snaps back to the start when [resetCount] changes.
 */
@Composable
fun BoardView(
    board: Board,
    robot: RobotState,
    bumpCount: Int,
    resetCount: Int,
    description: String,
    modifier: Modifier = Modifier,
) {
    val x = remember { Animatable(robot.cell.x.toFloat()) }
    val y = remember { Animatable(robot.cell.y.toFloat()) }
    val angle = remember { Animatable(robot.facingDegrees(board)) }
    val bump = remember { Animatable(0f) }

    LaunchedEffect(resetCount) {
        // Jump back without sliding through hedges.
        x.snapTo(robot.cell.x.toFloat())
        y.snapTo(robot.cell.y.toFloat())
        angle.snapTo(robot.facingDegrees(board))
    }
    LaunchedEffect(robot) {
        val spec = tween<Float>(durationMillis = 340, easing = FastOutSlowInEasing)
        launch { x.animateTo(robot.cell.x.toFloat(), spec) }
        launch { y.animateTo(robot.cell.y.toFloat(), spec) }
        launch { angle.animateTo(robot.facingDegrees(board), spec) }
    }
    LaunchedEffect(bumpCount) {
        if (bumpCount == 0) return@LaunchedEffect
        bump.snapTo(0f)
        bump.animateTo(
            0f,
            keyframes {
                durationMillis = 420
                0.32f at 110
                -0.06f at 260
                0.03f at 340
            },
        )
    }

    val idle = rememberInfiniteTransition(label = "idle")
    val sway by idle.animateFloat(
        initialValue = -1f,
        targetValue = 1f,
        animationSpec = infiniteRepeatable(tween(1600, easing = FastOutSlowInEasing), RepeatMode.Reverse),
        label = "sway",
    )
    val blinkPhase by idle.animateFloat(
        initialValue = 0f,
        targetValue = 1f,
        animationSpec = infiniteRepeatable(tween(3800, easing = LinearEasing)),
        label = "blink",
    )

    Canvas(
        modifier
            .aspectRatio(board.width.toFloat() / board.height)
            .semantics { contentDescription = description },
    ) {
        val cell = minOf(size.width / board.width, size.height / board.height)
        val origin = Offset((size.width - cell * board.width) / 2, (size.height - cell * board.height) / 2)
        fun topLeft(c: Cell) = Offset(origin.x + c.x * cell, origin.y + c.y * cell)
        fun center(c: Cell) = topLeft(c) + Offset(cell / 2, cell / 2)

        // Lawn with a scatter of darker tufts.
        drawRoundRect(Sprout.Grass, origin, Size(cell * board.width, cell * board.height), CornerRadius(cell * 0.35f))
        for (row in 0 until board.height) for (col in 0 until board.width) {
            if ((row * 7 + col * 3) % 4 == 0) {
                drawCircle(Sprout.GrassDot, cell * 0.05f, topLeft(Cell(col, row)) + Offset(cell * 0.25f, cell * 0.3f))
            }
        }

        // Path stones first, so bushes can overlap their edges.
        val inset = cell * 0.05f
        for (row in 0 until board.height) for (col in 0 until board.width) {
            val c = Cell(col, row)
            if (board.tileAt(c) == Tile.PATH) {
                val tl = topLeft(c) + Offset(inset, inset)
                val s = Size(cell - inset * 2, cell - inset * 2)
                drawRoundRect(Sprout.SoilEdge, tl + Offset(0f, cell * 0.04f), s, CornerRadius(cell * 0.2f))
                drawRoundRect(Sprout.Soil, tl, s, CornerRadius(cell * 0.2f))
            }
        }
        for (row in 0 until board.height) for (col in 0 until board.width) {
            val c = Cell(col, row)
            when (board.tileAt(c)) {
                Tile.HEDGE -> drawHedge(topLeft(c), cell)
                Tile.WATER -> drawWater(topLeft(c), cell)
                Tile.PATH -> Unit
            }
        }

        for (seed in board.seeds) {
            if (seed !in robot.collected) drawSeed(center(seed), cell)
        }
        drawFlowerPot(center(board.goal), cell, sway)

        val facingRad = Math.toRadians(angle.value.toDouble() - 90.0)
        val wobble = Offset(
            (kotlin.math.cos(facingRad) * bump.value).toFloat(),
            (kotlin.math.sin(facingRad) * bump.value).toFloat(),
        )
        val robotCenter = Offset(
            origin.x + (x.value + 0.5f + wobble.x) * cell,
            origin.y + (y.value + 0.5f + wobble.y) * cell,
        )
        drawSprout(robotCenter, cell * 0.92f, angle.value, blink = blinkPhase > 0.96f)
    }
}

/** Degrees clockwise from up, continuous across turns. */
private fun RobotState.facingDegrees(board: Board): Float = (board.startFacing.quarterTurns + heading) * 90f
