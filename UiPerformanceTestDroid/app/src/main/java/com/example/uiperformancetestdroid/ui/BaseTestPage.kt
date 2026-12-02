package com.example.uiperformancetestdroid.ui

import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clipToBounds
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import com.example.uiperformancetestdroid.utils.Extensions

@Composable
fun BaseTestPage(
    tests: List<TestSpec>,
    onClose: () -> Unit,
    clearPreviousTestUi: () -> Unit = {},
    content: @Composable () -> Unit
) {
    TestPageShell(
        tests = tests,
        onClose = onClose,
        reportUiRenderingSplit = true,
        clearPreviousTestUi = clearPreviousTestUi,
        buttonsContent = { lastExecutionTimes, isRunning, onTestClick ->
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(BUTTONS_ROW_HEIGHT)
                    .horizontalScroll(rememberScrollState())
                    .padding(8.dp),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                tests.forEach { test ->
                    Column(
                        horizontalAlignment = Alignment.CenterHorizontally,
                        verticalArrangement = Arrangement.spacedBy(2.dp)
                    ) {
                        Button(
                            onClick = { onTestClick(test) },
                            enabled = !isRunning,
                            modifier = Modifier.padding(horizontal = 4.dp)
                        ) {
                            Text(test.title)
                        }
                        Text(
                            text = lastExecutionTimes[test.title].orEmpty(),
                            style = MaterialTheme.typography.bodySmall,
                            color = Color.Gray,
                            textAlign = TextAlign.Center
                        )
                    }
                }
            }
        },
        bodyContent = {
            // Same layout in every app: 88dp test buttons, the test area filling the rest of the
            // page, and a 48dp one-line summary at the bottom.
            val density = LocalDensity.current
            var areaLogged by remember { mutableStateOf(false) }
            Box(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxWidth()
                    .clipToBounds()
                    .onSizeChanged { size ->
                        if (!areaLogged && size.width > 0 && size.height > 0) {
                            areaLogged = true
                            val w = with(density) { size.width.toDp().value }
                            val h = with(density) { size.height.toDp().value }
                            Extensions.logPerf(
                                "${Extensions.LINE_PREFIX}Test area: ${"%.0f".format(w)} x ${"%.0f".format(h)} dp"
                            )
                        }
                    }
            ) {
                content()
            }
        }
    )
}
