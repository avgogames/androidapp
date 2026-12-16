package com.avgogames.codesprout.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.navigation.NavType
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import androidx.navigation.navArgument
import com.avgogames.codesprout.ui.home.HomeRoute
import com.avgogames.codesprout.ui.puzzle.PuzzleRoute
import com.avgogames.codesprout.ui.world.WorldRoute

/** Route strings live here so screens never construct paths themselves. */
object Routes {
    const val HOME = "home"
    const val WORLD_INDEX = "worldIndex"
    const val WORLD = "world/{$WORLD_INDEX}"
    const val LEVEL_ID = "levelId"
    const val PUZZLE = "puzzle/{$LEVEL_ID}"

    fun world(index: Int) = "world/$index"

    fun puzzle(levelId: String) = "puzzle/$levelId"
}

@Composable
fun CodeSproutNavHost(modifier: Modifier = Modifier) {
    val navController = rememberNavController()
    NavHost(navController = navController, startDestination = Routes.HOME, modifier = modifier) {
        composable(Routes.HOME) {
            HomeRoute(
                onOpenWorld = { navController.navigate(Routes.world(it)) },
                onOpenLevel = { navController.navigate(Routes.puzzle(it.id)) },
            )
        }
        composable(
            route = Routes.WORLD,
            arguments = listOf(navArgument(Routes.WORLD_INDEX) { type = NavType.IntType }),
        ) { entry ->
            WorldRoute(
                worldIndex = entry.arguments?.getInt(Routes.WORLD_INDEX) ?: 0,
                onBack = { navController.popBackStack() },
                onOpenLevel = { navController.navigate(Routes.puzzle(it.id)) },
            )
        }
        composable(
            route = Routes.PUZZLE,
            arguments = listOf(navArgument(Routes.LEVEL_ID) { type = NavType.StringType }),
        ) {
            PuzzleRoute(
                onBack = { navController.popBackStack() },
                onOpenLevel = { next ->
                    navController.navigate(Routes.puzzle(next.id)) {
                        popUpTo(Routes.PUZZLE) { inclusive = true }
                    }
                },
            )
        }
    }
}
