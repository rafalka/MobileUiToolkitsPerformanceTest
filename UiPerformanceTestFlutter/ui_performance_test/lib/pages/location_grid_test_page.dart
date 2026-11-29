import 'dart:convert';
import 'package:flutter/material.dart';
import '../extensions.dart';
import '../models/locations_schedule_vm.dart';
import '../models/schedule_employee_vm.dart';
import '../models/test_spec.dart';
import 'ui_benchmark_base_page.dart';

/// Test page for creating location grid layouts based on schedule data.
class LocationGridTestPage extends UiBenchmarkBasePage {
  const LocationGridTestPage({super.key});

  static const title = 'Location Grid (Flutter)';

  @override
  String get pageTitle => title;

  @override
  State<LocationGridTestPage> createState() => _LocationGridTestPageState();
}

class _LocationGridTestPageState extends UiBenchmarkBasePageState<LocationGridTestPage> {
  static const int rowHeight = 40;
  List<LocationsScheduleVm>? _schedule;

  @override
  void initState() {
    super.initState();
    // Initialize tests after state is created
    tests = [
      TestSpec(
        'Generate Single Grid',
        'Generate Single Grid',
        () async => generateSingleScheduleGrid(),
        prepareAction: prepareTestEnvironment,
      ),
      TestSpec(
        'Generate Grid layout',
        'Generate Grid layout',
        () async => generateScheduleGridLayout(),
        prepareAction: prepareTestEnvironment,
      ),
      TestSpec(
        'Generate AbsoluteLayout',
        'Generate AbsoluteLayout',
        () async => generateScheduleAbsoluteLayout(),
        prepareAction: prepareTestEnvironment,
      ),
    ];
  }

  Future<void> prepareTestEnvironment() async {
    if (_schedule == null) {
      try {
        final json = await Extensions.loadTextAsset('LocationSchedules.json');
        final List<dynamic> jsonList = jsonDecode(json);
        _schedule = jsonList
            .map((e) => LocationsScheduleVm.fromJson(e as Map<String, dynamic>))
            .toList();
      } catch (e) {
        print('Failed to load schedule data: $e');
        _schedule = [];
      }
    }
    setPageContent(const SizedBox());
  }

  void generateSingleScheduleGrid() {
    Extensions.logExecutionTime(() {
      final grid = Extensions.logExecutionTime(
          () => _generateSingleGrid(), 'generateSingleGrid');
      Extensions.logExecutionTime(
          () => setPageContent(grid), 'Adding generated view to page');
    }, 'GenerateSingleGrid');
  }

  void generateScheduleGridLayout() {
    Extensions.logExecutionTime(() {
      final layout = Extensions.logExecutionTime(
          () => _generateGridLayout(), 'generateGridLayout');
      Extensions.logExecutionTime(
          () => setPageContent(layout), 'Adding generated view to page');
    }, 'GenerateGridLayout');
  }

  void generateScheduleAbsoluteLayout() {
    Extensions.logExecutionTime(() {
      final layout = Extensions.logExecutionTime(
          () => _generateAbsoluteLayout(), 'generateAbsoluteLayout');
      Extensions.logExecutionTime(
          () => setPageContent(layout), 'Adding generated view to page');
    }, 'GenerateAbsoluteLayout');
  }

  // Reference look (MAUI Controls "Generate Single Grid"): a table whose lines are the LightGray grid
  // background showing through 1px padding/spacing around white cells; columns 2*,2*,1*,1*, rows 40.
  static const Color _lineColor = Color(0xFFD3D3D3);
  static const double _line = 1;
  static const String _fontFamily = 'OpenSans';

  /// Flutter's synthetic bold adds about 0.5px (at 2.625x) to every glyph advance; Android's does not.
  /// Tightening bold text by this ratio of the font size keeps line widths (and wrapping) as on MAUI.
  static const double _fakeBoldAdvanceRatio = 0.0145;

  /// Column widths for a table of [width], as a 2*,2*,1*,1* grid with 1px padding and spacing lays them out.
  static List<double> _columnWidths(double width) {
    final unit = (width - 2 * _line - 3 * _line) / 6;
    return [unit * 2, unit * 2, unit, unit];
  }

  static double _storeHeight(int employeeCount) =>
      employeeCount * rowHeight + (employeeCount - 1) * _line;

  Widget _generateSingleGrid() {
    return LayoutBuilder(builder: (context, constraints) {
      final widths = _columnWidths(constraints.maxWidth);
      final blocks = <Widget>[];
      for (final schedule in _schedule!) {
        if (schedule.employeeSchedules.isEmpty) continue;
        if (blocks.isNotEmpty) blocks.add(const SizedBox(height: _line));
        blocks.add(_buildStoreBlock(schedule, widths));
      }
      return Container(
        color: _lineColor,
        padding: const EdgeInsets.all(_line),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: blocks,
        ),
      );
    });
  }

  Widget _generateGridLayout() {
    return LayoutBuilder(builder: (context, constraints) {
      final widths = _columnWidths(constraints.maxWidth);
      final grids = <Widget>[];
      for (final schedule in _schedule!) {
        if (schedule.employeeSchedules.isEmpty) continue;
        // Each store is its own grid; grids after the first drop the top padding so the line
        // between two stores stays 1px thick.
        grids.add(Container(
          color: _lineColor,
          padding: grids.isEmpty
              ? const EdgeInsets.all(_line)
              : const EdgeInsets.fromLTRB(_line, 0, _line, _line),
          child: _buildStoreBlock(schedule, widths),
        ));
      }
      return Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: grids,
      );
    });
  }

  Widget _generateAbsoluteLayout() {
    return LayoutBuilder(builder: (context, constraints) {
      final totalWidth = constraints.maxWidth;
      final widths = _columnWidths(totalWidth);
      final children = <Widget>[];
      double y = _line;
      for (final schedule in _schedule!) {
        final employeeCount = schedule.employeeSchedules.length;
        if (employeeCount == 0) continue;
        final storeHeight = _storeHeight(employeeCount);
        children.add(Positioned(
          left: _line,
          top: y,
          width: widths[0],
          height: storeHeight,
          child: _createStoreCell(schedule.store),
        ));
        final nameX = _line + widths[0] + _line;
        final startX = nameX + widths[1] + _line;
        final endX = startX + widths[2] + _line;
        for (var i = 0; i < employeeCount; i++) {
          final employee = schedule.employeeSchedules[i];
          final rowY = y + i * (rowHeight + _line);
          children.add(Positioned(
            left: nameX,
            top: rowY,
            width: widths[1],
            height: rowHeight.toDouble(),
            child: _createNameContainer(employee),
          ));
          children.add(Positioned(
            left: startX,
            top: rowY,
            width: widths[2],
            height: rowHeight.toDouble(),
            child: _createTimeLabel(employee.startTime),
          ));
          children.add(Positioned(
            left: endX,
            top: rowY,
            width: widths[3],
            height: rowHeight.toDouble(),
            child: _createTimeLabel(employee.endTime),
          ));
        }
        y += storeHeight + _line;
      }
      return Container(
        color: _lineColor,
        width: totalWidth,
        height: y,
        child: Stack(children: children),
      );
    });
  }

  /// One store: the store cell spanning all employee rows, then a name/start/end row per employee.
  Widget _buildStoreBlock(LocationsScheduleVm schedule, List<double> widths) {
    final employees = schedule.employeeSchedules;
    final rows = <Widget>[];
    for (var i = 0; i < employees.length; i++) {
      if (i > 0) rows.add(const SizedBox(height: _line));
      rows.add(SizedBox(
        height: rowHeight.toDouble(),
        child: Row(
          children: [
            SizedBox(width: widths[1], child: _createNameContainer(employees[i])),
            const SizedBox(width: _line),
            SizedBox(width: widths[2], child: _createTimeLabel(employees[i].startTime)),
            const SizedBox(width: _line),
            SizedBox(width: widths[3], child: _createTimeLabel(employees[i].endTime)),
          ],
        ),
      ));
    }
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        SizedBox(
          width: widths[0],
          height: _storeHeight(employees.length),
          child: _createStoreCell(schedule.store),
        ),
        const SizedBox(width: _line),
        Column(children: rows),
      ],
    );
  }

  Widget _createStoreCell(String store) {
    return Container(
      color: Colors.white,
      padding: const EdgeInsets.only(left: 24),
      alignment: Alignment.center,
      child: Text(
        store,
        textAlign: TextAlign.center,
        style: const TextStyle(
          fontFamily: _fontFamily,
          fontSize: 14,
          fontWeight: FontWeight.bold,
          letterSpacing: -14 * _fakeBoldAdvanceRatio,
          color: Colors.black,
        ),
      ),
    );
  }

  Widget _createNameContainer(ScheduleEmployeeVm employee) {
    return Container(
      height: rowHeight.toDouble(),
      padding: const EdgeInsets.only(left: 12),
      color: Colors.white,
      child: OverflowBox(
        alignment: Alignment.centerLeft,
        maxWidth: double.infinity,
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Image.asset(
              'assets/no_photo.png',
              width: 24,
              height: 24,
              filterQuality: FilterQuality.medium,
            ),
            const SizedBox(width: 12),
            // As on MAUI, a long name is not clipped by its cell: it runs into the 1px line and the
            // start-time cell, painted later, covers the rest.
            Text(
              employee.name,
              maxLines: 1,
              softWrap: false,
              style: const TextStyle(
                fontFamily: _fontFamily,
                fontSize: 13,
                fontWeight: FontWeight.bold,
                letterSpacing: -13 * _fakeBoldAdvanceRatio,
                color: Colors.black,
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _createTimeLabel(String text) {
    return Container(
      alignment: Alignment.center,
      color: Colors.white,
      child: Text(
        text,
        maxLines: 1,
        softWrap: false,
        style: const TextStyle(
          fontFamily: _fontFamily,
          fontSize: 13,
          color: Colors.black,
        ),
      ),
    );
  }
}
