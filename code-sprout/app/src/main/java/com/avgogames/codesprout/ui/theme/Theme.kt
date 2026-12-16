package com.avgogames.codesprout.ui.theme

import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Shapes
import androidx.compose.material3.Typography
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.avgogames.codesprout.R

/**
 * One warm, garden palette. Block colors are grouped by idea so children learn to read them:
 * sky for moving, sun for loops, grape for magic, berry for decisions.
 */
object Sprout {
    val Cream = Color(0xFFFFF7EA)
    val CreamDeep = Color(0xFFF6EAD3)
    val Card = Color(0xFFFFFFFF)
    val Ink = Color(0xFF26233A)
    val InkSoft = Color(0xFF6E6A86)
    val Line = Color(0xFFEDE2CC)

    val Leaf = Color(0xFF2BB673)
    val LeafDark = Color(0xFF168A55)
    val LeafPale = Color(0xFFDDF5E6)

    val Sky = Color(0xFF3D8BFD)
    val SkyDark = Color(0xFF2465CC)
    val Sun = Color(0xFFFFA62B)
    val SunDark = Color(0xFFD97F00)
    val Grape = Color(0xFF9B6BFF)
    val GrapeDark = Color(0xFF6E43D6)
    val Berry = Color(0xFFFF5D8F)
    val BerryDark = Color(0xFFD63A6B)
    val Stop = Color(0xFFFF6B5B)
    val StopDark = Color(0xFFD9493A)
    val Gold = Color(0xFFFFC83D)
    val GoldDark = Color(0xFFE0A100)
    val StarEmpty = Color(0xFFE9DFCB)

    // Board
    val Grass = Color(0xFFBFE8A8)
    val GrassDot = Color(0xFFADDD94)
    val Soil = Color(0xFFF5DCA8)
    val SoilEdge = Color(0xFFE5C485)
    val Hedge = Color(0xFF3E9E5C)
    val HedgeLight = Color(0xFF5DBB76)
    val HedgeDark = Color(0xFF2D7B45)
    val Water = Color(0xFF6CC6F2)
    val WaterLight = Color(0xFFB2E3FA)
    val Seed = Color(0xFF9A6332)
    val SeedLight = Color(0xFFC98E55)
    val Pot = Color(0xFFE2725B)
    val PotDark = Color(0xFFB9533F)
    val Petal = Color(0xFFFF8FB1)
    val PetalCenter = Color(0xFFFFD166)
    val RobotBody = Color(0xFFF7FBF9)
    val RobotShade = Color(0xFFCFE3D9)
    val RobotScreen = Color(0xFF1E6B47)
}

val Nunito = FontFamily(
    Font(R.font.nunito_600, FontWeight.SemiBold),
    Font(R.font.nunito_700, FontWeight.Bold),
    Font(R.font.nunito_800, FontWeight.ExtraBold),
    Font(R.font.nunito_900, FontWeight.Black),
)

private val colors = lightColorScheme(
    primary = Sprout.Leaf,
    onPrimary = Color.White,
    primaryContainer = Sprout.LeafPale,
    onPrimaryContainer = Sprout.LeafDark,
    secondary = Sprout.Sun,
    onSecondary = Color.White,
    background = Sprout.Cream,
    onBackground = Sprout.Ink,
    surface = Sprout.Card,
    onSurface = Sprout.Ink,
    surfaceVariant = Sprout.CreamDeep,
    onSurfaceVariant = Sprout.InkSoft,
    outline = Sprout.Line,
    error = Sprout.Stop,
)

private fun style(weight: FontWeight, size: Int, line: Int, tracking: Double = 0.0) = TextStyle(
    fontFamily = Nunito,
    fontWeight = weight,
    fontSize = size.sp,
    lineHeight = line.sp,
    letterSpacing = tracking.sp,
)

private val typography = Typography(
    displaySmall = style(FontWeight.Black, 36, 40, -0.8),
    headlineMedium = style(FontWeight.Black, 28, 32, -0.5),
    headlineSmall = style(FontWeight.Black, 22, 28, -0.3),
    titleLarge = style(FontWeight.ExtraBold, 20, 26),
    titleMedium = style(FontWeight.ExtraBold, 17, 22),
    titleSmall = style(FontWeight.ExtraBold, 15, 20),
    bodyLarge = style(FontWeight.SemiBold, 17, 24),
    bodyMedium = style(FontWeight.SemiBold, 15, 21),
    bodySmall = style(FontWeight.SemiBold, 13, 18),
    labelLarge = style(FontWeight.ExtraBold, 16, 20),
    labelMedium = style(FontWeight.ExtraBold, 13, 16, 0.2),
    labelSmall = style(FontWeight.Bold, 11, 14, 0.6),
)

private val shapes = Shapes(
    small = RoundedCornerShape(12.dp),
    medium = RoundedCornerShape(18.dp),
    large = RoundedCornerShape(28.dp),
)

@Composable
fun CodeSproutTheme(content: @Composable () -> Unit) {
    MaterialTheme(colorScheme = colors, typography = typography, shapes = shapes, content = content)
}
