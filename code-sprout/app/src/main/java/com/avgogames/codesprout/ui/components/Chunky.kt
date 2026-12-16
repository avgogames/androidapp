package com.avgogames.codesprout.ui.components

import androidx.compose.animation.core.animateDpAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxScope
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp

/**
 * The app's signature control: a toy-like button with a solid "underside" that presses down
 * when tapped. [depth] is how tall the underside is; the face sinks by that much on press.
 */
@Composable
fun Chunky(
    onClick: () -> Unit,
    face: Color,
    underside: Color,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    shape: Shape = RoundedCornerShape(18.dp),
    depth: Dp = 5.dp,
    contentPadding: PaddingValues = PaddingValues(horizontal = 18.dp, vertical = 12.dp),
    contentDescription: String? = null,
    contentAlignment: Alignment = Alignment.Center,
    faceBorder: BorderStroke? = null,
    content: @Composable BoxScope.() -> Unit,
) {
    val interaction = remember { MutableInteractionSource() }
    val pressed by interaction.collectIsPressedAsState()
    val sink by animateDpAsState(if (pressed && enabled) depth - 1.dp else 0.dp, tween(60), label = "sink")
    val faceColor = if (enabled) face else face.disabled()
    val baseColor = if (enabled) underside else underside.disabled()
    Box(
        modifier = modifier
            .clickable(
                interactionSource = interaction,
                indication = null,
                enabled = enabled,
                role = Role.Button,
                onClick = onClick,
            )
            .then(if (contentDescription != null) Modifier.semantics { this.contentDescription = contentDescription } else Modifier),
    ) {
        Box(
            Modifier
                .matchParentSize()
                .padding(top = depth)
                .background(baseColor, shape),
        )
        Box(
            modifier = Modifier
                .offset(y = sink)
                .padding(bottom = depth)
                .background(faceColor, shape)
                .then(if (faceBorder != null) Modifier.border(faceBorder, shape) else Modifier)
                .padding(contentPadding),
            contentAlignment = contentAlignment,
            content = content,
        )
    }
}

/** A washed-out version of a color for disabled controls; keeps the hue so kids still recognize it. */
fun Color.disabled(): Color = Color(
    red = red * 0.35f + 0.6f,
    green = green * 0.35f + 0.6f,
    blue = blue * 0.35f + 0.6f,
    alpha = alpha,
)
