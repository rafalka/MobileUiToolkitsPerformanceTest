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
      ),
      home: const MainPage(),
    );
  }
}
