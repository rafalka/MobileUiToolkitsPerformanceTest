import 'package:flutter_test/flutter_test.dart';

import 'package:ui_performance_test/main.dart';

void main() {
  testWidgets('Main page shows navigation buttons', (WidgetTester tester) async {
    await tester.pumpWidget(const MyApp());

    expect(find.text('Open LocationGridTestPage'), findsOneWidget);
    expect(find.text('Open LanguageBenchmarksPage'), findsOneWidget);
    expect(find.text('Open FrameworkBenchmarksPage'), findsOneWidget);
  });
}
