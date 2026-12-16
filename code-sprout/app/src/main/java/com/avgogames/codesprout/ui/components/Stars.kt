package com.avgogames.codesprout.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.size
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Star
import androidx.compose.material3.Icon
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.avgogames.codesprout.ui.theme.Sprout

@Composable
fun StarRow(stars: Int, modifier: Modifier = Modifier, size: Dp = 16.dp, spacing: Dp = 1.dp) {
    Row(modifier, horizontalArrangement = Arrangement.spacedBy(spacing)) {
        for (i in 1..3) {
            Icon(
                imageVector = Icons.Rounded.Star,
                contentDescription = null,
                tint = if (i <= stars) Sprout.Gold else Sprout.StarEmpty,
                modifier = Modifier.size(size),
            )
        }
    }
}
