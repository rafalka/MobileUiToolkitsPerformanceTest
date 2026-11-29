import 'package:flutter/material.dart';

import '../models/test_spec.dart';
import 'performance_test_runner.dart';

/// Host page for non-UI (language / framework) benchmarks: vertical test buttons and a
/// log strip, without a content area for rendered views.
abstract class BenchmarkBasePage extends StatefulWidget {
  const BenchmarkBasePage({super.key});

  String get pageTitle;

  List<TestSpec> getTests() => [];
}

abstract class BenchmarkBasePageState<T extends BenchmarkBasePage> extends State<T>
    with PerformanceTestRunner {
  @override
  bool get reportUiRenderingSplit => false;

  @override
  int get maxOutputLines => 16;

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
          Expanded(
            child: ListView(
              padding: const EdgeInsets.fromLTRB(12, 12, 12, 0),
              children: tests
                  .map(
                    (test) => buildVerticalTestLauncher(
                      test,
                      () => runTest(test),
                    ),
                  )
                  .toList(),
            ),
          ),
          buildOutputStrip(),
          buildCloseButton(),
        ],
      ),
    );
  }
}
