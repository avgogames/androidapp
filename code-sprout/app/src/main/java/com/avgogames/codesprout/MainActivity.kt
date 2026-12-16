package com.avgogames.codesprout

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import com.avgogames.codesprout.ui.navigation.CodeSproutNavHost
import com.avgogames.codesprout.ui.theme.CodeSproutTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        enableEdgeToEdge()
        super.onCreate(savedInstanceState)
        setContent {
            CodeSproutTheme {
                CodeSproutNavHost()
            }
        }
    }
}
