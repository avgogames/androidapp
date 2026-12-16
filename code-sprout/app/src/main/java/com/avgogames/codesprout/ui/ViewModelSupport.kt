package com.avgogames.codesprout.ui

import androidx.lifecycle.ViewModelProvider.AndroidViewModelFactory.Companion.APPLICATION_KEY
import androidx.lifecycle.viewmodel.CreationExtras
import com.avgogames.codesprout.CodeSproutApplication
import com.avgogames.codesprout.di.AppContainer

/** Resolves the app container inside a `viewModelFactory { initializer { ... } }` block. */
fun CreationExtras.appContainer(): AppContainer =
    (checkNotNull(this[APPLICATION_KEY]) as CodeSproutApplication).container
