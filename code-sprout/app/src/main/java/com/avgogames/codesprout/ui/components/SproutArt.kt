package com.avgogames.codesprout.ui.components

import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.rotate
import androidx.compose.ui.graphics.drawscope.translate
import com.avgogames.codesprout.ui.theme.Sprout

/*
 * Hand-drawn vector art for the garden, all built from simple shapes so it stays crisp at any
 * size and needs no image assets. Every function draws into a square of side `s` centred on `c`.
 */

/**
 * Sprout seen from above, facing up before rotation: two treads, a round body, a face screen
 * whose eyes look the way Sprout is heading, and a two-leaf sprout on top.
 */
fun DrawScope.drawSprout(c: Offset, s: Float, rotationDegrees: Float, blink: Boolean = false) {
    // Soft ground shadow stays unrotated so light feels fixed.
    drawOval(Color(0x22000000), topLeft = Offset(c.x - s * 0.36f, c.y - s * 0.26f), size = Size(s * 0.72f, s * 0.62f))
    rotate(rotationDegrees, pivot = c) {
        val tread = Size(s * 0.14f, s * 0.6f)
        val treadRadius = CornerRadius(s * 0.06f)
        drawRoundRect(Sprout.Ink, Offset(c.x - s * 0.40f, c.y - s * 0.30f), tread, treadRadius)
        drawRoundRect(Sprout.Ink, Offset(c.x + s * 0.26f, c.y - s * 0.30f), tread, treadRadius)

        val body = Size(s * 0.62f, s * 0.62f)
        val bodyTopLeft = Offset(c.x - body.width / 2, c.y - body.height / 2)
        drawRoundRect(Sprout.RobotShade, bodyTopLeft + Offset(0f, s * 0.03f), body, CornerRadius(s * 0.2f))
        drawRoundRect(Sprout.RobotBody, bodyTopLeft, body, CornerRadius(s * 0.2f))

        val screen = Size(s * 0.46f, s * 0.24f)
        val screenTopLeft = Offset(c.x - screen.width / 2, c.y - s * 0.25f)
        drawRoundRect(Sprout.RobotScreen, screenTopLeft, screen, CornerRadius(s * 0.09f))
        val eyeY = screenTopLeft.y + screen.height * 0.5f
        if (blink) {
            val w = s * 0.07f
            for (dx in listOf(-0.1f, 0.1f)) {
                drawLine(Color.White, Offset(c.x + s * dx - w, eyeY), Offset(c.x + s * dx + w, eyeY), s * 0.035f, StrokeCap.Round)
            }
        } else {
            drawCircle(Color.White, s * 0.055f, Offset(c.x - s * 0.1f, eyeY))
            drawCircle(Color.White, s * 0.055f, Offset(c.x + s * 0.1f, eyeY))
        }

        // Sprout on the back of the head.
        val stem = Offset(c.x, c.y + s * 0.12f)
        drawLeaf(stem, s * 0.2f, -35f, Sprout.Leaf)
        drawLeaf(stem, s * 0.17f, 35f, Sprout.LeafDark)
        drawCircle(Sprout.LeafDark, s * 0.03f, stem)
    }
}

private fun DrawScope.drawLeaf(base: Offset, length: Float, angle: Float, color: Color) {
    rotate(angle, pivot = base) {
        val path = Path().apply {
            moveTo(base.x, base.y)
            quadraticTo(base.x - length * 0.55f, base.y - length * 0.55f, base.x, base.y - length)
            quadraticTo(base.x + length * 0.55f, base.y - length * 0.55f, base.x, base.y)
            close()
        }
        drawPath(path, color)
    }
}

fun DrawScope.drawSeed(c: Offset, s: Float) {
    rotate(-25f, pivot = c) {
        drawOval(Color(0x1A000000), Offset(c.x - s * 0.13f, c.y - s * 0.16f), Size(s * 0.28f, s * 0.38f))
        drawOval(Sprout.Seed, Offset(c.x - s * 0.13f, c.y - s * 0.2f), Size(s * 0.26f, s * 0.36f))
        drawOval(Sprout.SeedLight, Offset(c.x - s * 0.06f, c.y - s * 0.15f), Size(s * 0.08f, s * 0.14f))
    }
}

/** The goal: a terracotta pot with a flower; [sway] in −1..1 tilts the flower. */
fun DrawScope.drawFlowerPot(c: Offset, s: Float, sway: Float = 0f) {
    val potTop = c.y + s * 0.02f
    val pot = Path().apply {
        moveTo(c.x - s * 0.24f, potTop)
        lineTo(c.x + s * 0.24f, potTop)
        lineTo(c.x + s * 0.17f, c.y + s * 0.34f)
        lineTo(c.x - s * 0.17f, c.y + s * 0.34f)
        close()
    }
    drawOval(Color(0x22000000), Offset(c.x - s * 0.24f, c.y + s * 0.28f), Size(s * 0.48f, s * 0.12f))
    drawPath(pot, Sprout.Pot)
    drawRoundRect(Sprout.PotDark, Offset(c.x - s * 0.28f, potTop - s * 0.06f), Size(s * 0.56f, s * 0.11f), CornerRadius(s * 0.04f))

    rotate(sway * 6f, pivot = Offset(c.x, potTop)) {
        val head = Offset(c.x, c.y - s * 0.2f)
        drawLine(Sprout.LeafDark, Offset(c.x, potTop - s * 0.05f), head, s * 0.04f, StrokeCap.Round)
        drawLeaf(Offset(c.x, potTop - s * 0.06f), s * 0.16f, 50f, Sprout.Leaf)
        for (i in 0 until 6) {
            rotate(i * 60f, pivot = head) {
                drawCircle(Sprout.Petal, s * 0.085f, Offset(head.x, head.y - s * 0.1f))
            }
        }
        drawCircle(Sprout.PetalCenter, s * 0.075f, head)
    }
}

/** A bush made of overlapping circles, lit from the top left. */
fun DrawScope.drawHedge(topLeft: Offset, s: Float) {
    translate(topLeft.x, topLeft.y) {
        drawRoundRect(Sprout.HedgeDark, Offset(s * 0.06f, s * 0.12f), Size(s * 0.88f, s * 0.84f), CornerRadius(s * 0.3f))
        drawCircle(Sprout.Hedge, s * 0.27f, Offset(s * 0.34f, s * 0.42f))
        drawCircle(Sprout.Hedge, s * 0.25f, Offset(s * 0.66f, s * 0.4f))
        drawCircle(Sprout.Hedge, s * 0.26f, Offset(s * 0.5f, s * 0.62f))
        drawCircle(Sprout.HedgeLight, s * 0.09f, Offset(s * 0.3f, s * 0.32f))
        drawCircle(Sprout.HedgeLight, s * 0.06f, Offset(s * 0.62f, s * 0.3f))
    }
}

fun DrawScope.drawWater(topLeft: Offset, s: Float) {
    translate(topLeft.x, topLeft.y) {
        drawRoundRect(Sprout.Water, Offset(s * 0.03f, s * 0.03f), Size(s * 0.94f, s * 0.94f), CornerRadius(s * 0.18f))
        val wave = Stroke(width = s * 0.05f, cap = StrokeCap.Round)
        for ((y, x0) in listOf(0.38f to 0.2f, 0.62f to 0.42f)) {
            val path = Path().apply {
                moveTo(s * x0, s * y)
                quadraticTo(s * (x0 + 0.1f), s * (y - 0.08f), s * (x0 + 0.2f), s * y)
                quadraticTo(s * (x0 + 0.3f), s * (y + 0.08f), s * (x0 + 0.4f), s * y)
            }
            drawPath(path, Sprout.WaterLight, style = wave)
        }
    }
}
