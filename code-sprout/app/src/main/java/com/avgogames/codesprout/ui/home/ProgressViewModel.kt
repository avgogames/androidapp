package com.avgogames.codesprout.ui.home

import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.initializer
import androidx.lifecycle.viewmodel.viewModelFactory
import com.avgogames.codesprout.core.progress.ProgressRepository
import com.avgogames.codesprout.ui.appContainer
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.launch

/** Stars per level for the home and world maps. */
class ProgressViewModel(private val progress: ProgressRepository) : ViewModel() {
    val stars: StateFlow<Map<String, Int>> = progress.stars

    init {
        viewModelScope.launch { progress.load() }
    }

    fun resetAll() {
        viewModelScope.launch { progress.resetAll() }
    }

    companion object {
        val Factory: ViewModelProvider.Factory = viewModelFactory {
            initializer { ProgressViewModel(appContainer().progress) }
        }
    }
}
