package com.avgogames.codesprout.ui.components

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.size
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp

/** Sprout on its own, for the speech bubble and the home screen. */
@Composable
fun SproutAvatar(modifier: Modifier = Modifier, size: Dp = 44.dp, rotation: Float = 0f) {
    Canvas(modifier.size(size)) {
        drawSprout(Offset(this.size.width / 2, this.size.height / 2), this.size.minDimension, rotation)
    }
}
