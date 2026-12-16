package com.avgogames.codesprout

import android.app.Application
import com.avgogames.codesprout.di.AppContainer

/** Owns the app-wide dependency graph; screens reach it through their ViewModel factories. */
class CodeSproutApplication : Application() {
    val container: AppContainer by lazy { AppContainer(this) }
}
