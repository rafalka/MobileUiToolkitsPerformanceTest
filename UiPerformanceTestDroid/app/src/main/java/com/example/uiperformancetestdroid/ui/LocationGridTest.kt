package com.example.uiperformancetestdroid.ui

import android.content.Context
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.text.BasicText
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.text.PlatformTextStyle
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Density
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.example.uiperformancetestdroid.R
import com.example.uiperformancetestdroid.data.LocationsScheduleVm
import com.example.uiperformancetestdroid.utils.Extensions
import com.google.gson.Gson
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlin.math.roundToInt

private const val ROW_HEIGHT = 40

@Composable
fun LocationGridTestScreen(onClose: () -> Unit) {
    val context = LocalContext.current
    var schedule by remember { mutableStateOf<List<LocationsScheduleVm>?>(null) }
    var contentType by remember { mutableStateOf<ContentType?>(null) }
    // Bumped by every test run: content keyed on it is rebuilt from scratch even when the new
    // ContentType equals the previous one (null -> same value within one frame is no change to Compose).
    var runId by remember { mutableIntStateOf(0) }

    // Load schedule data
    LaunchedEffect(Unit) {
        schedule = loadScheduleData(context)
    }

    val tests = remember(schedule) {
        listOf(
            TestSpec(
                title = "Generate Single Grid",
                description = "Generate Single Grid",
                testAction = {
                    if (schedule != null) {
                        runId++
                        contentType = ContentType.SingleGrid(schedule!!)
                    }
                },
                prepareAction = {
                    contentType = null
                }
            ),
            TestSpec(
                title = "Generate Grid layout",
                description = "Generate Grid layout",
                testAction = {
                    if (schedule != null) {
                        runId++
                        contentType = ContentType.GridLayout(schedule!!)
                    }
                },
                prepareAction = {
                    contentType = null
                }
            ),
            TestSpec(
                title = "Generate AbsoluteLayout",
                description = "Generate AbsoluteLayout",
                testAction = {
                    if (schedule != null) {
                        runId++
                        contentType = ContentType.AbsoluteLayout(schedule!!)
                    }
                },
                prepareAction = {
                    contentType = null
                }
            )
        )
    }

    BaseTestPage(
        tests = tests,
        onClose = onClose,
        clearPreviousTestUi = { contentType = null },
    ) {
        key(runId) {
            when (val type = contentType) {
                is ContentType.SingleGrid -> GenerateSingleGrid(type.schedule)
                is ContentType.GridLayout -> GenerateGridLayout(type.schedule)
                is ContentType.AbsoluteLayout -> GenerateAbsoluteLayout(type.schedule)
                null -> {}
            }
        }
    }
}

sealed class ContentType {
    data class SingleGrid(val schedule: List<LocationsScheduleVm>) : ContentType()
    data class GridLayout(val schedule: List<LocationsScheduleVm>) : ContentType()
    data class AbsoluteLayout(val schedule: List<LocationsScheduleVm>) : ContentType()
}

suspend fun loadScheduleData(context: Context): List<LocationsScheduleVm> {
    return withContext(Dispatchers.IO) {
        val json = Extensions.loadAssetText(context, "LocationSchedules.json")
        val gson = Gson()
        gson.fromJson(json, Array<LocationsScheduleVm>::class.java).toList()
    }
}

// Reference look (MAUI Controls "Generate Single Grid"): a table whose lines are the LightGray grid
// background showing through 1dp padding/spacing around white cells; columns 2*,2*,1*,1*, rows 40.
// MAUI's LightGray (#D3D3D3); Compose's Color.LightGray is #CCCCCC.
private val LineColor = Color(0xFFD3D3D3)
private val Line = 1.dp

/**
 * Spaces children [Line] apart, keeping the fractional pixel part of each gap (1dp is 2.625px at 420dpi)
 * and rounding positions cumulatively, as the MAUI grid does. Arrangement.spacedBy rounds every gap to
 * whole pixels, which thickens the lines and makes rows drift.
 */
private object LineSpacing : Arrangement.HorizontalOrVertical {
    override val spacing = Line

    override fun Density.arrange(totalSize: Int, sizes: IntArray, outPositions: IntArray) =
        place(Line.toPx(), sizes, outPositions)

    override fun Density.arrange(
        totalSize: Int,
        sizes: IntArray,
        layoutDirection: LayoutDirection,
        outPositions: IntArray,
    ) = place(Line.toPx(), sizes, outPositions)

    private fun place(gap: Float, sizes: IntArray, outPositions: IntArray) {
        var position = 0f
        sizes.forEachIndexed { index, size ->
            outPositions[index] = position.roundToInt()
            position += size + gap
        }
    }
}

// Same font as the MAUI reference; bold is synthesized from the regular face, as on MAUI.
private val OpenSans = FontFamily(Font(R.font.opensans_regular))

// Android TextViews (MAUI Labels) keep the font padding; match it so text sits at the same height.
// BasicText, not material Text: Text merges in the theme's body style (0.5sp letter spacing, 24sp line height).
private val TextPlatformStyle = PlatformTextStyle(includeFontPadding = true)

private val StoreTextStyle = TextStyle(
    fontFamily = OpenSans,
    fontSize = 14.sp,
    fontWeight = FontWeight.Bold,
    color = Color.Black,
    textAlign = TextAlign.Center,
    platformStyle = TextPlatformStyle,
)

private val NameTextStyle = TextStyle(
    fontFamily = OpenSans,
    fontSize = 13.sp,
    fontWeight = FontWeight.Bold,
    color = Color.Black,
    platformStyle = TextPlatformStyle,
)

private val TimeTextStyle = TextStyle(
    fontFamily = OpenSans,
    fontSize = 13.sp,
    color = Color.Black,
    platformStyle = TextPlatformStyle,
)

/** Column widths of a 2*,2*,1*,1* grid with 1dp padding and spacing that is [width] wide. */
private data class ColumnWidths(val store: Dp, val name: Dp, val start: Dp, val end: Dp) {
    companion object {
        fun of(width: Dp): ColumnWidths {
            val unit = (width - Line * 5) / 6
            return ColumnWidths(unit * 2, unit * 2, unit, unit)
        }
    }
}

private fun storeHeight(employeeCount: Int): Dp = (ROW_HEIGHT * employeeCount).dp + Line * (employeeCount - 1)

@Composable
fun GenerateSingleGrid(schedule: List<LocationsScheduleVm>) {
    val gridSections = remember(schedule) {
        Extensions.logExecutionTime("GenerateSingleGrid") {
            createSingleGrid(schedule)
        }
    }

    BoxWithConstraints(modifier = Modifier.fillMaxSize().reportFirstDraw()) {
        val widths = ColumnWidths.of(maxWidth)
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .verticalScroll(rememberScrollState())
                .background(LineColor)
                .padding(Line),
            verticalArrangement = LineSpacing,
        ) {
            gridSections.forEach { section -> StoreBlock(section, widths) }
        }
    }
}

@Composable
fun GenerateGridLayout(schedule: List<LocationsScheduleVm>) {
    BoxWithConstraints(modifier = Modifier.fillMaxSize().reportFirstDraw()) {
        val widths = ColumnWidths.of(maxWidth)
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .verticalScroll(rememberScrollState())
        ) {
            schedule.forEachIndexed { index, locationSchedule ->
                GenerateScheduleGrid(locationSchedule, widths, isFirst = index == 0)
            }
        }
    }
}

@Composable
private fun GenerateScheduleGrid(schedule: LocationsScheduleVm, widths: ColumnWidths, isFirst: Boolean) {
    val gridSection = remember(schedule) {
        Extensions.logExecutionTime("GenerateScheduleGrid") {
            createScheduleGrid(schedule)
        }
    }
    if (gridSection.employees.isEmpty()) return

    // Each store is its own grid; grids after the first drop the top padding so the line between
    // two stores stays 1dp thick.
    Box(
        modifier = Modifier
            .background(LineColor)
            .padding(start = Line, top = if (isFirst) Line else 0.dp, end = Line, bottom = Line)
    ) {
        StoreBlock(gridSection, widths)
    }
}

/** One store: the store cell spanning all employee rows, then a name/start/end row per employee. */
@Composable
private fun StoreBlock(section: StoreGridSection, widths: ColumnWidths) {
    Row(horizontalArrangement = LineSpacing) {
        StoreCell(section.storeName, Modifier.size(widths.store, section.storeNameHeight.dp))
        // Same height as the store cell: the column would otherwise add whole-pixel gaps to its size.
        Column(
            modifier = Modifier.height(section.storeNameHeight.dp),
            verticalArrangement = LineSpacing,
        ) {
            section.employees.forEach { employee ->
                Row(
                    modifier = Modifier.height(ROW_HEIGHT.dp),
                    horizontalArrangement = LineSpacing,
                ) {
                    NameCell(employee.name, Modifier.width(widths.name).fillMaxHeight())
                    TimeCell(employee.startTime, Modifier.width(widths.start).fillMaxHeight())
                    TimeCell(employee.endTime, Modifier.width(widths.end).fillMaxHeight())
                }
            }
        }
    }
}

@Composable
private fun StoreCell(store: String, modifier: Modifier) {
    Box(
        modifier = modifier
            .background(Color.White)
            .padding(start = 24.dp),
        contentAlignment = Alignment.Center,
    ) {
        BasicText(text = store, style = StoreTextStyle)
    }
}

@Composable
private fun NameCell(name: String, modifier: Modifier) {
    // Avatar and name are offset from the cell edge (12dp padding, 24dp avatar, 12dp spacing) instead of
    // using padding + spacedBy, which round each 12dp gap to whole pixels and push the name ~2px right.
    // As on MAUI, a long name is not clipped by its cell: it runs into the 1dp line and the start-time
    // cell, drawn later, covers the rest.
    Box(
        modifier = modifier.background(Color.White),
        contentAlignment = Alignment.CenterStart,
    ) {
        Image(
            painter = painterResource(R.drawable.no_photo),
            contentDescription = null,
            modifier = Modifier
                .padding(start = 12.dp)
                .size(24.dp),
        )
        BasicText(
            text = name,
            style = NameTextStyle,
            maxLines = 1,
            softWrap = false,
            overflow = TextOverflow.Visible,
            modifier = Modifier
                .padding(start = 48.dp)
                .wrapContentWidth(Alignment.Start, unbounded = true),
        )
    }
}

@Composable
private fun TimeCell(time: String, modifier: Modifier) {
    Box(
        modifier = modifier.background(Color.White),
        contentAlignment = Alignment.Center,
    ) {
        BasicText(text = time, style = TimeTextStyle, maxLines = 1, softWrap = false)
    }
}

@Composable
fun GenerateAbsoluteLayout(schedule: List<LocationsScheduleVm>) {
    BoxWithConstraints(modifier = Modifier.fillMaxSize().reportFirstDraw()) {
        val widths = ColumnWidths.of(maxWidth)
        var totalHeight = Line
        schedule.forEach { if (it.EmployeeSchedules.isNotEmpty()) totalHeight += storeHeight(it.EmployeeSchedules.size) + Line }

        Box(
            modifier = Modifier
                .fillMaxWidth()
                .verticalScroll(rememberScrollState())
        ) {
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(totalHeight)
                    .background(LineColor)
            ) {
                var positionY = Line
                schedule.forEach { locationSchedule ->
                    val employeeCount = locationSchedule.EmployeeSchedules.size
                    if (employeeCount > 0) {
                        GenerateEmployeeRowsAbsoluteLayout(locationSchedule, widths, positionY)
                        positionY += storeHeight(employeeCount) + Line
                    }
                }
            }
        }
    }
}

/** Places one store's cells at absolute offsets, starting at [positionY]. */
@Composable
private fun GenerateEmployeeRowsAbsoluteLayout(
    schedule: LocationsScheduleVm,
    widths: ColumnWidths,
    positionY: Dp,
) {
    val employeeCount = schedule.EmployeeSchedules.size
    val storeX = Line
    val nameX = storeX + widths.store + Line
    val startX = nameX + widths.name + Line
    val endX = startX + widths.start + Line

    StoreCell(
        schedule.Store,
        Modifier
            .offset(x = storeX, y = positionY)
            .size(widths.store, storeHeight(employeeCount))
    )

    schedule.EmployeeSchedules.forEachIndexed { i, employee ->
        val rowY = positionY + (ROW_HEIGHT.dp + Line) * i
        NameCell(employee.Name, Modifier.offset(x = nameX, y = rowY).size(widths.name, ROW_HEIGHT.dp))
        TimeCell(employee.StartTime, Modifier.offset(x = startX, y = rowY).size(widths.start, ROW_HEIGHT.dp))
        TimeCell(employee.EndTime, Modifier.offset(x = endX, y = rowY).size(widths.end, ROW_HEIGHT.dp))
    }
}


fun createSingleGrid(schedule: List<LocationsScheduleVm>): List<StoreGridSection> {
    return schedule.map { locationSchedule ->
        val employeeCount = locationSchedule.EmployeeSchedules.size
        val storeNameHeight = employeeCount * ROW_HEIGHT + (employeeCount - 1)
        
        StoreGridSection(
            storeName = locationSchedule.Store,
            storeNameHeight = storeNameHeight,
            employees = locationSchedule.EmployeeSchedules.map { employee ->
                EmployeeRow(
                    name = employee.Name,
                    startTime = employee.StartTime,
                    endTime = employee.EndTime
                )
            }
        )
    }
}

data class StoreGridSection(
    val storeName: String,
    val storeNameHeight: Int,
    val employees: List<EmployeeRow>
)

data class EmployeeRow(
    val name: String,
    val startTime: String,
    val endTime: String
)

fun createScheduleGrid(schedule: LocationsScheduleVm): StoreGridSection {
    val employeeCount = schedule.EmployeeSchedules.size
    val storeNameHeight = employeeCount * ROW_HEIGHT + (employeeCount - 1)
    
    return StoreGridSection(
        storeName = schedule.Store,
        storeNameHeight = storeNameHeight,
        employees = schedule.EmployeeSchedules.map { employee ->
            EmployeeRow(
                name = employee.Name,
                startTime = employee.StartTime,
                endTime = employee.EndTime
            )
        }
    )
}

