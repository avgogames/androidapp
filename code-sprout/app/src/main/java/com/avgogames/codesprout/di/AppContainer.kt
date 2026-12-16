package com.avgogames.codesprout.di

import android.content.Context
import com.avgogames.codesprout.core.progress.ProgressRepository
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import java.io.File

/** Manual dependency injection: the graph is one repository and one long-lived scope. */
class AppContainer(context: Context) {
    private val appContext = context.applicationContext

    /** Outlives screens, so a save started as a child leaves a puzzle still completes. */
    val appScope: CoroutineScope = CoroutineScope(SupervisorJob() + Dispatchers.Default)

    val progress: ProgressRepository by lazy { ProgressRepository(File(appContext.filesDir, "codesprout")) }
}
