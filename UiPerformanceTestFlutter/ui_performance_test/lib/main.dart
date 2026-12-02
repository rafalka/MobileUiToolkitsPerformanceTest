import 'package:flutter/material.dart';
import 'extensions.dart';
import 'pages/main_page.dart';

void main() {
  runApp(const MyApp());
  print('${Extensions.longLine}\n${Extensions.linePrefix}Starting application: ${Extensions.appTitle}');
}

class MyApp extends StatelessWidget {
  const MyApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: Extensions.appTitle,
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: Colors.deepPurple),
        useMaterial3: true,
        // 56dp like the title bars of the other apps (Material 3 defaults to 64dp), so the test
        // areas stay similar across the suite.
        appBarTheme: const AppBarTheme(toolbarHeight: 56),
      ),
      home: const MainPage(),
    );
  }
}
