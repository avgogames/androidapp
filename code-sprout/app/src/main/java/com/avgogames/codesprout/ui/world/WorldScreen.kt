package com.avgogames.codesprout.ui.world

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
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.Lock
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextAlign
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
import com.avgogames.codesprout.ui.components.StarRow
import com.avgogames.codesprout.ui.components.style
import com.avgogames.codesprout.ui.home.ProgressViewModel
import com.avgogames.codesprout.ui.home.worldColors
import com.avgogames.codesprout.ui.theme.Sprout

@Composable
fun WorldRoute(
    worldIndex: Int,
    onBack: () -> Unit,
    onOpenLevel: (Level) -> Unit,
    viewModel: ProgressViewModel = viewModel(factory = ProgressViewModel.Factory),
) {
    val stars by viewModel.stars.collectAsStateWithLifecycle()
    val world = LevelCatalog.worlds.getOrNull(worldIndex) ?: LevelCatalog.worlds.first()
    WorldScreen(world, stars, onBack, onOpenLevel)
}

@Composable
fun WorldScreen(world: World, stars: Map<String, Int>, onBack: () -> Unit, onOpenLevel: (Level) -> Unit) {
    val colors = worldColors(world.index)
    Column(
        Modifier
            .fillMaxSize()
            .background(Sprout.Cream)
            .windowInsetsPadding(WindowInsets.systemBars)
            .verticalScroll(rememberScrollState())
            .padding(horizontal = 20.dp, vertical = 12.dp),
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            Chunky(
                onClick = onBack,
                face = Sprout.Card,
                underside = Sprout.Line,
                shape = CircleShape,
                depth = 3.dp,
                contentPadding = PaddingValues(10.dp),
                contentDescription = stringResource(R.string.puzzle_back),
            ) {
                Icon(Icons.AutoMirrored.Rounded.ArrowBack, contentDescription = null, tint = Sprout.Ink, modifier = Modifier.size(24.dp))
            }
            Spacer(Modifier.width(14.dp))
            Column {
                Text(
                    stringResource(R.string.home_world_number, world.index + 1).uppercase(),
                    style = MaterialTheme.typography.labelSmall,
                    color = colors.underside,
                )
                Text(world.title, style = MaterialTheme.typography.headlineSmall, color = Sprout.Ink)
            }
        }
        Spacer(Modifier.height(18.dp))
        ConceptCard(world, colors.face, colors.underside)
        Spacer(Modifier.height(24.dp))
        Text(stringResource(R.string.world_levels), style = MaterialTheme.typography.titleMedium, color = Sprout.Ink)
        Spacer(Modifier.height(12.dp))
        for (row in world.levels.chunked(3)) {
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                for (level in row) {
                    LevelTile(
                        level = level,
                        stars = stars[level.id] ?: 0,
                        unlocked = Unlocks.isUnlocked(level, stars),
                        face = colors.face,
                        underside = colors.underside,
                        onClick = { onOpenLevel(level) },
                        modifier = Modifier.weight(1f),
                    )
                }
                repeat(3 - row.size) { Spacer(Modifier.weight(1f)) }
            }
            Spacer(Modifier.height(14.dp))
        }
    }
}

@Composable
private fun ConceptCard(world: World, face: Color, underside: Color) {
    Column(
        Modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(28.dp))
            .background(face)
            .padding(20.dp),
    ) {
        Text(
            stringResource(R.string.world_new_idea, world.concept.name),
            style = MaterialTheme.typography.titleLarge,
            color = Color.White,
        )
        Spacer(Modifier.height(6.dp))
        Text(world.concept.explanation, style = MaterialTheme.typography.bodyLarge, color = Color.White.copy(alpha = 0.92f))
        Spacer(Modifier.height(14.dp))
        Text(
            stringResource(R.string.world_new_blocks).uppercase(),
            style = MaterialTheme.typography.labelSmall,
            color = Color.White.copy(alpha = 0.8f),
        )
        Spacer(Modifier.height(8.dp))
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            for (type in world.concept.newBlocks) {
                val style = type.style()
                Row(
                    Modifier
                        .clip(RoundedCornerShape(12.dp))
                        .background(if (style.face == face) underside else style.face)
                        .padding(horizontal = 10.dp, vertical = 7.dp),
                    verticalAlignment = Alignment.CenterVertically,
                ) {
                    BlockGlyph(type, size = 16.dp)
                    Spacer(Modifier.width(6.dp))
                    Text(stringResource(style.label), style = MaterialTheme.typography.labelMedium, color = Color.White)
                }
            }
        }
    }
}

@Composable
private fun LevelTile(
    level: Level,
    stars: Int,
    unlocked: Boolean,
    face: Color,
    underside: Color,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
) {
    val solved = stars > 0
    val description = if (unlocked) {
        stringResource(R.string.world_level_open, level.label, level.title, stars)
    } else {
        stringResource(R.string.world_level_locked, level.label)
    }
    Chunky(
        onClick = onClick,
        face = when {
            !unlocked -> Sprout.CreamDeep
            solved -> Sprout.Card
            else -> face
        },
        underside = when {
            !unlocked -> Sprout.Line
            solved -> Sprout.Line
            else -> underside
        },
        enabled = unlocked,
        shape = RoundedCornerShape(22.dp),
        depth = 5.dp,
        contentPadding = PaddingValues(8.dp),
        contentDescription = description,
        modifier = modifier,
    ) {
        Column(
            Modifier
                .fillMaxWidth()
                .aspectRatio(0.9f),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center,
        ) {
            if (!unlocked) {
                Icon(Icons.Rounded.Lock, contentDescription = null, tint = Sprout.InkSoft, modifier = Modifier.size(28.dp))
            } else {
                Text(
                    level.number.toString(),
                    style = MaterialTheme.typography.displaySmall,
                    color = if (solved) underside else Color.White,
                )
                Text(
                    level.title,
                    style = MaterialTheme.typography.labelSmall,
                    color = if (solved) Sprout.InkSoft else Color.White.copy(alpha = 0.9f),
                    textAlign = TextAlign.Center,
                    maxLines = 2,
                )
                Spacer(Modifier.height(6.dp))
                Box(
                    Modifier
                        .clip(CircleShape)
                        .background(if (solved) Sprout.Cream else Color.White.copy(alpha = 0.25f))
                        .padding(horizontal = 6.dp, vertical = 2.dp),
                ) {
                    StarRow(stars, size = 14.dp)
                }
            }
        }
    }
}
