package com.example.uiperformancetestdroid.ui

import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp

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
        maxOutputLines = 5,
        clearPreviousTestUi = clearPreviousTestUi,
        buttonsContent = { lastExecutionTimes, isRunning, onTestClick ->
            Row(
                modifier = Modifier
                    .fillMaxWidth()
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
            Box(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxWidth()
            ) {
                content()
            }
        }
    )
}
