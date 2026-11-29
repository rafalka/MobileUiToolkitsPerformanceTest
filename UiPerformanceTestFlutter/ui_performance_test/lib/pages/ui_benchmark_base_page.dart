import 'package:flutter/material.dart';

import '../extensions.dart';
import '../models/test_spec.dart';
import 'performance_test_runner.dart';

/// Host page for UI performance scenarios: horizontal test buttons, a content area for
/// generated views, and a short output strip.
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

  @override
  int get maxOutputLines => 5;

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
      body: Column(
        children: [
          // Tall enough for a button plus its "last/avg" label underneath.
          SizedBox(
            height: 88,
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
            child: SingleChildScrollView(
              child: pageContent ?? const SizedBox(),
            ),
          ),
          buildOutputStrip(),
          buildCloseButton(),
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
