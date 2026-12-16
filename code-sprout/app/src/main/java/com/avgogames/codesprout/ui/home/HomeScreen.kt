package com.avgogames.codesprout.ui.home

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBars
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.windowInsetsPadding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Lock
import androidx.compose.material.icons.rounded.Star
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.SpanStyle
import androidx.compose.ui.text.buildAnnotatedString
import androidx.compose.ui.text.withStyle
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import com.avgogames.codesprout.R
import com.avgogames.codesprout.core.level.Level
import com.avgogames.codesprout.core.level.LevelCatalog
import com.avgogames.codesprout.core.level.World
import com.avgogames.codesprout.core.progress.Unlocks
import com.avgogames.codesprout.ui.components.BlockGlyph
import com.avgogames.codesprout.ui.components.Chunky
import com.avgogames.codesprout.ui.components.drawFlowerPot
import com.avgogames.codesprout.ui.components.drawHedge
import com.avgogames.codesprout.ui.components.drawSeed
import com.avgogames.codesprout.ui.components.drawSprout
import com.avgogames.codesprout.ui.theme.Sprout

@Composable
fun HomeRoute(
    onOpenWorld: (Int) -> Unit,
    onOpenLevel: (Level) -> Unit,
    viewModel: ProgressViewModel = viewModel(factory = ProgressViewModel.Factory),
) {
    val stars by viewModel.stars.collectAsStateWithLifecycle()
    var confirmReset by remember { mutableStateOf(false) }
    HomeScreen(stars, onOpenWorld, onOpenLevel, onReset = { confirmReset = true })
    if (confirmReset) {
        AlertDialog(
            onDismissRequest = { confirmReset = false },
            title = { Text(stringResource(R.string.home_reset_title), style = MaterialTheme.typography.titleLarge) },
            text = { Text(stringResource(R.string.home_reset_body), style = MaterialTheme.typography.bodyLarge) },
            confirmButton = {
                TextButton(onClick = { viewModel.resetAll(); confirmReset = false }) {
                    Text(stringResource(R.string.home_reset_confirm), color = Sprout.StopDark, style = MaterialTheme.typography.labelLarge)
                }
            },
            dismissButton = {
                TextButton(onClick = { confirmReset = false }) {
                    Text(stringResource(R.string.cancel), style = MaterialTheme.typography.labelLarge)
                }
            },
            containerColor = Sprout.Card,
        )
    }
}

/** Per-world color, matching the color of the block that world introduces. */
data class WorldColors(val face: Color, val underside: Color)

fun worldColors(index: Int): WorldColors = when (index) {
    0 -> WorldColors(Sprout.Sky, Sprout.SkyDark)
    1 -> WorldColors(Sprout.Sun, Sprout.SunDark)
    2 -> WorldColors(Sprout.Grape, Sprout.GrapeDark)
    else -> WorldColors(Sprout.Berry, Sprout.BerryDark)
}

@Composable
fun HomeScreen(
    stars: Map<String, Int>,
    onOpenWorld: (Int) -> Unit,
    onOpenLevel: (Level) -> Unit,
    onReset: () -> Unit,
) {
    val totalStars = stars.values.sum()
    val maxStars = LevelCatalog.levels.size * 3
    val next = Unlocks.nextToPlay(stars)
    LazyColumn(
        Modifier
            .fillMaxSize()
            .background(Sprout.Cream)
            .windowInsetsPadding(WindowInsets.systemBars),
        contentPadding = PaddingValues(horizontal = 20.dp, vertical = 16.dp),
        verticalArrangement = Arrangement.spacedBy(14.dp),
    ) {
        item {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Text(
                    buildAnnotatedString {
                        withStyle(SpanStyle(color = Sprout.Ink)) { append("Code") }
                        withStyle(SpanStyle(color = Sprout.Leaf)) { append("Sprout") }
                    },
                    style = MaterialTheme.typography.headlineMedium,
                    modifier = Modifier.weight(1f),
                )
                StarPill(totalStars, maxStars)
            }
        }
        item { Hero(next, onPlay = { onOpenLevel(next) }) }
        items(LevelCatalog.worlds, key = { it.index }) { world ->
            WorldCard(world, stars, onClick = { onOpenWorld(world.index) })
        }
        item {
            Box(Modifier.fillMaxWidth(), contentAlignment = Alignment.Center) {
                TextButton(onClick = onReset) {
                    Text(stringResource(R.string.home_reset), color = Sprout.InkSoft, style = MaterialTheme.typography.labelMedium)
                }
            }
        }
    }
}

@Composable
private fun StarPill(stars: Int, max: Int) {
    Row(
        Modifier
            .clip(CircleShape)
            .background(Sprout.Card)
            .padding(start = 10.dp, end = 14.dp, top = 6.dp, bottom = 6.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Icon(Icons.Rounded.Star, contentDescription = null, tint = Sprout.Gold, modifier = Modifier.size(20.dp))
        Spacer(Modifier.width(4.dp))
        Text(
            stringResource(R.string.home_world_progress, stars, max),
            style = MaterialTheme.typography.labelLarge,
            color = Sprout.Ink,
        )
    }
}

@Composable
private fun Hero(next: Level, onPlay: () -> Unit) {
    Column(
        Modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(32.dp))
            .background(Sprout.Leaf),
    ) {
        HeroGarden(
            Modifier
                .fillMaxWidth()
                .aspectRatio(2.2f),
        )
        Column(Modifier.padding(start = 22.dp, end = 22.dp, bottom = 22.dp)) {
            Text(stringResource(R.string.home_greeting), style = MaterialTheme.typography.displaySmall, color = Color.White)
            Spacer(Modifier.height(4.dp))
            Text(
                stringResource(R.string.home_subtitle),
                style = MaterialTheme.typography.bodyLarge,
                color = Color.White.copy(alpha = 0.88f),
            )
            Spacer(Modifier.height(18.dp))
            Chunky(
                onClick = onPlay,
                face = Color.White,
                underside = Sprout.LeafDark,
                modifier = Modifier.fillMaxWidth(),
                contentPadding = PaddingValues(vertical = 14.dp),
            ) {
                Text(
                    if (next == LevelCatalog.levels.first()) {
                        stringResource(R.string.home_play)
                    } else {
                        stringResource(R.string.home_continue, next.label)
                    },
                    style = MaterialTheme.typography.titleMedium,
                    color = Sprout.LeafDark,
                )
            }
        }
    }
}

/** A little garden scene: Sprout on a path, two seeds, a flower pot, hedges on the sides. */
@Composable
private fun HeroGarden(modifier: Modifier = Modifier) {
    Canvas(modifier) {
        val cell = size.height / 2.4f
        val cols = 5
        val left = (size.width - cell * cols) / 2
        val top = size.height - cell * 1.45f
        // Soft sun and hills behind.
        drawCircle(Color.White.copy(alpha = 0.12f), size.height * 0.55f, Offset(size.width * 0.85f, size.height * 0.15f))
        drawCircle(Sprout.LeafDark.copy(alpha = 0.25f), size.width * 0.5f, Offset(size.width * 0.2f, size.height * 1.35f))
        drawCircle(Sprout.LeafDark.copy(alpha = 0.18f), size.width * 0.45f, Offset(size.width * 0.9f, size.height * 1.4f))
        for (i in 0 until cols) {
            val tl = Offset(left + i * cell + cell * 0.05f, top + cell * 0.05f)
            val s = Size(cell * 0.9f, cell * 0.9f)
            drawRoundRect(Sprout.SoilEdge, tl + Offset(0f, cell * 0.04f), s, CornerRadius(cell * 0.2f))
            drawRoundRect(Sprout.Soil, tl, s, CornerRadius(cell * 0.2f))
        }
        drawHedge(Offset(left - cell, top), cell)
        drawHedge(Offset(left + cols * cell, top), cell)
        drawSeed(Offset(left + cell * 1.5f, top + cell * 0.5f), cell)
        drawSeed(Offset(left + cell * 2.5f, top + cell * 0.5f), cell)
        drawFlowerPot(Offset(left + cell * 4.5f, top + cell * 0.5f), cell)
        drawSprout(Offset(left + cell * 0.5f, top + cell * 0.5f), cell * 0.95f, 90f)
    }
}

@Composable
private fun WorldCard(world: World, stars: Map<String, Int>, onClick: () -> Unit) {
    val colors = worldColors(world.index)
    val unlocked = Unlocks.isUnlocked(world.levels.first(), stars)
    val earned = world.levels.sumOf { stars[it.id] ?: 0 }
    val solved = world.levels.count { (stars[it.id] ?: 0) > 0 }
    Chunky(
        onClick = onClick,
        face = Sprout.Card,
        underside = Sprout.Line,
        enabled = unlocked,
        shape = RoundedCornerShape(26.dp),
        depth = 5.dp,
        contentPadding = PaddingValues(16.dp),
        modifier = Modifier.fillMaxWidth(),
        contentAlignment = Alignment.CenterStart,
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            Box(
                Modifier
                    .size(60.dp)
                    .clip(RoundedCornerShape(20.dp))
                    .background(if (unlocked) colors.face else Sprout.CreamDeep),
                contentAlignment = Alignment.Center,
            ) {
                if (unlocked) {
                    BlockGlyph(world.concept.newBlocks.last(), size = 30.dp)
                } else {
                    Icon(Icons.Rounded.Lock, contentDescription = null, tint = Sprout.InkSoft, modifier = Modifier.size(26.dp))
                }
            }
            Spacer(Modifier.width(14.dp))
            Column(Modifier.weight(1f)) {
                Text(
                    stringResource(R.string.home_world_number, world.index + 1).uppercase(),
                    style = MaterialTheme.typography.labelSmall,
                    color = if (unlocked) colors.underside else Sprout.InkSoft,
                )
                Text(world.title, style = MaterialTheme.typography.titleLarge, color = Sprout.Ink)
                Text(
                    if (unlocked) world.tagline else stringResource(R.string.home_world_locked),
                    style = MaterialTheme.typography.bodySmall,
                    color = Sprout.InkSoft,
                )
                if (unlocked) {
                    Spacer(Modifier.height(8.dp))
                    ProgressBar(solved.toFloat() / world.levels.size, colors.face)
                }
            }
            if (unlocked) {
                Spacer(Modifier.width(12.dp))
                Column(horizontalAlignment = Alignment.CenterHorizontally) {
                    Icon(Icons.Rounded.Star, contentDescription = null, tint = if (earned > 0) Sprout.Gold else Sprout.StarEmpty, modifier = Modifier.size(22.dp))
                    Text(
                        stringResource(R.string.home_world_progress, earned, world.levels.size * 3),
                        style = MaterialTheme.typography.labelMedium,
                        color = Sprout.InkSoft,
                    )
                }
            }
        }
    }
}

@Composable
private fun ProgressBar(fraction: Float, color: Color) {
    Box(
        Modifier
            .fillMaxWidth()
            .height(8.dp)
            .clip(CircleShape)
            .background(Sprout.CreamDeep),
    ) {
        Box(
            Modifier
                .fillMaxWidth(fraction.coerceIn(0f, 1f))
                .height(8.dp)
                .clip(CircleShape)
                .background(color),
        )
    }
}
