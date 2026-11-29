package com.example.uiperformancetestdroid.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp

@Composable
fun BenchmarkBasePage(
    tests: List<TestSpec>,
    onClose: () -> Unit
) {
    TestPageShell(
        tests = tests,
        onClose = onClose,
        reportUiRenderingSplit = false,
        maxOutputLines = 16,
        buttonsContent = { lastExecutionTimes, isRunning, onTestClick ->
            Column(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxWidth()
                    .verticalScroll(rememberScrollState())
                    .padding(8.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                tests.forEach { test ->
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(12.dp)
                    ) {
                        Button(
                            onClick = { onTestClick(test) },
                            enabled = !isRunning,
                            modifier = Modifier.weight(1f)
                        ) {
                            Text(test.title)
                        }
                        Text(
                            text = lastExecutionTimes[test.title].orEmpty(),
                            style = MaterialTheme.typography.bodySmall,
                            color = Color.Gray,
                            modifier = Modifier.widthIn(min = 110.dp),
                            textAlign = TextAlign.End
                        )
                    }
                }
            }
        },
        bodyContent = null
    )
}
