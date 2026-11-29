package com.example.uiperformancetestdroid

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.example.uiperformancetestdroid.ui.FrameworkBenchmarksScreen
import com.example.uiperformancetestdroid.ui.LanguageBenchmarksScreen
import com.example.uiperformancetestdroid.ui.LocationGridTestScreen
import com.example.uiperformancetestdroid.ui.theme.UiPerformanceTestDroidTheme
import com.example.uiperformancetestdroid.utils.Extensions

sealed class Screen {
    data object Main : Screen()
    data object LocationGridTest : Screen()
    data object LanguageBenchmarks : Screen()
    data object FrameworkBenchmarks : Screen()
}

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        Extensions.logPerf(
            "${Extensions.LONG_LINE}\n${Extensions.LINE_PREFIX}Starting application: ${getString(R.string.app_name)}"
        )
        enableEdgeToEdge()
        setContent {
            UiPerformanceTestDroidTheme {
                Scaffold(modifier = Modifier.fillMaxSize()) { innerPadding ->
                    // Apply system-bar insets to every screen (not only the main menu).
                    Box(
                        modifier = Modifier
                            .fillMaxSize()
                            .padding(innerPadding)
                    ) {
                        MainScreen()
                    }
                }
            }
        }
    }
}

@Composable
fun MainScreen() {
    var currentScreen by remember { mutableStateOf<Screen>(Screen.Main) }

    when (currentScreen) {
        is Screen.Main -> {
            MainPage(
                onNavigate = { screen, title ->
                    Extensions.logPerf(
                        "${Extensions.LONG_LINE}\n${Extensions.LINE_PREFIX}Opening test page: $title"
                    )
                    currentScreen = screen
                }
            )
        }
        is Screen.LocationGridTest -> {
            LocationGridTestScreen(
                onClose = { currentScreen = Screen.Main }
            )
        }
        is Screen.LanguageBenchmarks -> {
            LanguageBenchmarksScreen(
                onClose = { currentScreen = Screen.Main }
            )
        }
        is Screen.FrameworkBenchmarks -> {
            FrameworkBenchmarksScreen(
                onClose = { currentScreen = Screen.Main }
            )
        }
    }
}

@Composable
fun MainPage(
    onNavigate: (Screen, String) -> Unit,
    modifier: Modifier = Modifier
) {
    Column(
        modifier = modifier
            .fillMaxSize()
            .verticalScroll(rememberScrollState())
            .padding(30.dp),
        verticalArrangement = Arrangement.spacedBy(25.dp),
        horizontalAlignment = Alignment.CenterHorizontally
    ) {
        Text(
            text = "UI Perf Test Compose",
            style = MaterialTheme.typography.headlineMedium
        )

        Button(
            onClick = { onNavigate(Screen.LocationGridTest, "Location Grid (Compose)") },
            modifier = Modifier.fillMaxWidth()
        ) {
            Text("Location Grid (Compose)")
        }

        Button(
            onClick = { onNavigate(Screen.LanguageBenchmarks, "Language Benchmarks (JVM)") },
            modifier = Modifier.fillMaxWidth()
        ) {
            Text("Language Benchmarks (JVM)")
        }

        Button(
            onClick = { onNavigate(Screen.FrameworkBenchmarks, "Framework Benchmarks (JVM)") },
            modifier = Modifier.fillMaxWidth()
        ) {
            Text("Framework Benchmarks (JVM)")
        }
    }
}
