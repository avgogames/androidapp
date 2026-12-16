package com.avgogames.codesprout.ui.puzzle

import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.spring
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Star
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.scale
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.window.Dialog
import androidx.compose.ui.window.DialogProperties
import com.avgogames.codesprout.R
import com.avgogames.codesprout.ui.components.Chunky
import com.avgogames.codesprout.ui.components.SproutAvatar
import com.avgogames.codesprout.ui.theme.Sprout
import kotlinx.coroutines.delay

/** The celebration card: stars pop in one by one, then "Next puzzle". */
@Composable
fun ResultDialog(result: PuzzleResult, par: Int, onNext: () -> Unit, onReplay: () -> Unit) {
    Dialog(onDismissRequest = onReplay, properties = DialogProperties(dismissOnClickOutside = false)) {
        Column(
            Modifier
                .fillMaxWidth()
                .background(Sprout.Card, RoundedCornerShape(32.dp))
                .padding(horizontal = 24.dp, vertical = 28.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
        ) {
            SproutAvatar(size = 72.dp)
            Spacer(Modifier.height(12.dp))
            Row(horizontalArrangement = Arrangement.spacedBy(4.dp), verticalAlignment = Alignment.Bottom) {
                for (i in 1..3) PoppingStar(earned = i <= result.stars, index = i, big = i == 2)
            }
            Spacer(Modifier.height(16.dp))
            Text(
                stringResource(R.string.result_title),
                style = MaterialTheme.typography.headlineMedium,
                color = Sprout.Ink,
            )
            Spacer(Modifier.height(6.dp))
            val body = when {
                result.next == null -> stringResource(R.string.result_all_done)
                result.stars == 3 -> stringResource(R.string.result_body_three, result.blockCount)
                else -> stringResource(R.string.result_body_more, result.blockCount, par)
            }
            Text(body, style = MaterialTheme.typography.bodyLarge, color = Sprout.InkSoft, textAlign = TextAlign.Center)
            Spacer(Modifier.height(24.dp))
            Chunky(
                onClick = onNext,
                face = Sprout.Leaf,
                underside = Sprout.LeafDark,
                modifier = Modifier.fillMaxWidth(),
                contentPadding = PaddingValues(vertical = 14.dp),
            ) {
                Text(
                    stringResource(if (result.next == null) R.string.result_finish else R.string.result_next),
                    style = MaterialTheme.typography.titleMedium,
                    color = Color.White,
                )
            }
            Spacer(Modifier.height(10.dp))
            Chunky(
                onClick = onReplay,
                face = Sprout.CreamDeep,
                underside = Sprout.Line,
                modifier = Modifier.fillMaxWidth(),
                contentPadding = PaddingValues(vertical = 12.dp),
            ) {
                Text(stringResource(R.string.result_replay), style = MaterialTheme.typography.titleSmall, color = Sprout.Ink)
            }
        }
    }
}

@Composable
private fun PoppingStar(earned: Boolean, index: Int, big: Boolean) {
    val scale = remember { Animatable(0f) }
    LaunchedEffect(Unit) {
        delay(180L * index)
        scale.animateTo(1f, spring(dampingRatio = 0.42f, stiffness = Spring.StiffnessMediumLow))
    }
    Icon(
        Icons.Rounded.Star,
        contentDescription = null,
        tint = if (earned) Sprout.Gold else Sprout.StarEmpty,
        modifier = Modifier
            .offset(y = if (big) (-8).dp else 0.dp)
            .size(if (big) 64.dp else 52.dp)
            .scale(scale.value),
    )
}
