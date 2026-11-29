import 'package:flutter/material.dart';
import '../extensions.dart';
import 'framework_benchmarks_page.dart';
import 'language_benchmarks_page.dart';
import 'location_grid_test_page.dart';

/// Main page that displays a list of buttons to navigate to different test pages.
class MainPage extends StatelessWidget {
  const MainPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text(Extensions.appTitle),
      ),
      body: ListView(
        padding: const EdgeInsets.all(30),
        children: [
          _buildNavigationButton(
            context,
            'Open LocationGridTestPage',
            LocationGridTestPage.title,
            const LocationGridTestPage(),
          ),
          _buildNavigationButton(
            context,
            'Open LanguageBenchmarksPage',
            LanguageBenchmarksPage.title,
            const LanguageBenchmarksPage(),
          ),
          _buildNavigationButton(
            context,
            'Open FrameworkBenchmarksPage',
            FrameworkBenchmarksPage.title,
            const FrameworkBenchmarksPage(),
          ),
        ],
      ),
    );
  }

  Widget _buildNavigationButton(
    BuildContext context,
    String text,
    String pageTitle,
    Widget page,
  ) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 25),
      child: SizedBox(
        width: double.infinity,
        child: ElevatedButton(
          onPressed: () {
            Extensions.logLine(
                '${Extensions.longLine}\n${Extensions.linePrefix}Opening test page: $pageTitle');
            Navigator.push(
              context,
              MaterialPageRoute(builder: (context) => page),
            );
          },
          child: Text(text),
        ),
      ),
    );
  }
}
