import 'package:flutter/material.dart';

import '../extensions.dart';
import '../models/test_spec.dart';
import 'performance_test_runner.dart';

/// Host page for UI performance scenarios: horizontal test buttons, a test area for generated
/// views filling the rest of the page, and a one-line summary with a Details button.
abstract class UiBenchmarkBasePage extends StatefulWidget {
  const UiBenchmarkBasePage({super.key});

  String get pageTitle;

  List<TestSpec> getTests() => [];
}

abstract class UiBenchmarkBasePageState<T extends UiBenchmarkBasePage>
    extends State<T> with PerformanceTestRunner {
  Widget? pageContent;

  @override
  bool get reportUiRenderingSplit => true;

  /// Height of the test buttons row, the same in every app of the suite.
  static const double buttonsRowHeight = 88;


  @override
  void clearPreviousTestUi() {
    setState(() {
      pageContent = null;
    });
  }

  @override
  void initState() {
    super.initState();
    initPerformanceTests(widget.getTests());
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.pageTitle),
      ),
      // Same layout in every app: 88dp test buttons, the test area filling the rest of the page,
      // and a 48dp one-line summary at the bottom.
      body: Column(
        children: [
          // Tall enough for a button plus its "last/avg" label underneath.
          SizedBox(
            height: buttonsRowHeight,
            child: ListView(
              scrollDirection: Axis.horizontal,
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
              children: tests
                  .map(
                    (test) => buildHorizontalTestLauncher(
                      test,
                      () => runTest(test),
                    ),
                  )
                  .toList(),
            ),
          ),
          Expanded(
            child: LayoutBuilder(builder: (context, constraints) {
              logTestAreaSize(constraints.maxWidth, constraints.maxHeight);
              return ClipRect(
                child: SingleChildScrollView(
                  child: pageContent ?? const SizedBox(),
                ),
              );
            }),
          ),
          // The summary is the last row: keep it above the system navigation bar.
          SafeArea(top: false, child: buildSummaryBar()),
        ],
      ),
    );
  }

  void setPageContent(Widget content) {
    setState(() {
      pageContent = content;
    });
  }

  void addViewToPage(Widget view) {
    Extensions.logExecutionTime(
      () => setPageContent(view),
      'Adding generated view to page',
    );
  }

  void createAndAddViewToPage(Widget Function() generateView) {
    final view = Extensions.logExecutionTime(generateView, 'generateView');
    addViewToPage(view);
  }
}
