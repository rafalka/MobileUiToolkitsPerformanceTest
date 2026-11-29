import 'dart:convert';
import 'dart:io';
import 'dart:math';
import 'dart:typed_data';

import 'package:path/path.dart' as p;
import 'package:path_provider/path_provider.dart';

import '../extensions.dart';
import '../models/locations_schedule_vm.dart';
import 'benchmark_sink.dart';

/// Dart / Flutter framework microbenchmarks covering collections, strings, allocation volume,
/// file I/O, and JSON deserialization of the shared LocationSchedules.json asset.
class FrameworkBenchmarks {
  FrameworkBenchmarks._();

  static const collectionElementCount = 2000000;
  static const dictionaryEntryCount = 500000;
  static const stringConcatIterations = 10000;
  static const allocationObjectCount = 500000;
  static const filePayloadBytes = 2 * 1024 * 1024;

  static void listAddAndEnumerate() {
    final list = <int>[];
    for (var i = 0; i < collectionElementCount; i++) {
      list.add(i);
    }

    var sum = 0;
    for (final value in list) {
      sum += value;
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(list);
  }

  static void arrayResizeAndCopy() {
    var capacity = 0;
    var length = 0;
    var source = Int32List(0);
    for (var i = 0; i < collectionElementCount; i++) {
      if (i == capacity) {
        final newCapacity = capacity == 0 ? 4 : capacity * 2;
        final resized = Int32List(newCapacity);
        for (var j = 0; j < length; j++) {
          resized[j] = source[j];
        }
        source = resized;
        capacity = newCapacity;
      }
      source[i] = i;
      length = i + 1;
    }

    final trimmed = Int32List(collectionElementCount);
    for (var i = 0; i < collectionElementCount; i++) {
      trimmed[i] = source[i];
    }
    source = trimmed;

    final destination = Int32List(collectionElementCount);
    for (var i = 0; i < collectionElementCount; i++) {
      destination[i] = source[i];
    }

    var sum = 0;
    for (var i = 0; i < destination.length; i++) {
      sum += destination[i];
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(destination);
  }

  static void dictionaryInsertAndLookup() {
    final map = <int, int>{};
    for (var i = 0; i < dictionaryEntryCount; i++) {
      map[i] = i * 3;
    }

    var sum = 0;
    for (var i = 0; i < dictionaryEntryCount; i++) {
      sum += map[i]!;
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(map);
  }

  static void stringConcatVsBuilder() {
    Extensions.logExecutionTime(naiveStringConcat, 'Naive string concatenation');
    Extensions.logExecutionTime(stringBuilderAppend, 'StringBuilder append');
  }

  static void naiveStringConcat() {
    var text = '';
    for (var i = 0; i < stringConcatIterations; i++) {
      text += 'x';
    }
    BenchmarkSink.consume(text.length);
    BenchmarkSink.consumeObject(text);
  }

  static void stringBuilderAppend() {
    final buffer = StringBuffer();
    for (var i = 0; i < stringConcatIterations; i++) {
      buffer.write('x');
    }
    final text = buffer.toString();
    BenchmarkSink.consume(text.length);
    BenchmarkSink.consumeObject(text);
  }

  static void allocationPressure() {
    final beforeRss = _currentRssBytes();

    final holders = List<Object?>.filled(allocationObjectCount, null);
    for (var i = 0; i < allocationObjectCount; i++) {
      holders[i] = _AllocationPayload(i, i * 2, i.toString());
    }

    final afterRss = _currentRssBytes();
    if (beforeRss != null && afterRss != null) {
      final delta = max(0, afterRss - beforeRss);
      Extensions.logLine(
          '${Extensions.linePrefix} Process RSS delta: ${delta.toStringAsFixed(0)} bytes');
    } else {
      Extensions.logLine(
          '${Extensions.linePrefix} Process RSS delta unavailable on this platform');
    }

    var checksum = 0;
    for (var i = 0; i < holders.length; i++) {
      checksum += (holders[i] as _AllocationPayload).id;
    }
    BenchmarkSink.consume(checksum);
    BenchmarkSink.consumeObject(holders);
  }

  static Future<void> fileWriteAndRead() async {
    final tempDir = await getTemporaryDirectory();
    final path = p.join(
      tempDir.path,
      'uiperf-bench-${DateTime.now().microsecondsSinceEpoch}.bin',
    );
    final payload = Uint8List(filePayloadBytes);
    for (var i = 0; i < payload.length; i++) {
      payload[i] = i & 0xFF;
    }

    final file = File(path);
    try {
      await Extensions.logExecutionTimeAsync(
        () => file.writeAsBytes(payload, flush: true),
        'File.writeAsBytes',
      );

      late Uint8List roundTrip;
      await Extensions.logExecutionTimeAsync(() async {
        roundTrip = await file.readAsBytes();
      }, 'File.readAsBytes');

      if (roundTrip.length != payload.length) {
        throw StateError('File round-trip length mismatch.');
      }

      BenchmarkSink.consume(roundTrip.length);
      BenchmarkSink.consumeObject(roundTrip);
    } finally {
      if (await file.exists()) {
        await file.delete();
      }
    }
  }

  static Future<void> jsonDeserializeLocationSchedules() async {
    late String json;
    await Extensions.logExecutionTimeAsync(() async {
      json = await Extensions.loadTextAsset('LocationSchedules.json');
    }, 'Load LocationSchedules.json asset');

    late List<LocationsScheduleVm> schedules;
    Extensions.logExecutionTime(() {
      final decoded = jsonDecode(json) as List<dynamic>;
      schedules = decoded
          .map((e) => LocationsScheduleVm.fromJson(e as Map<String, dynamic>))
          .toList();
    }, 'Deserialize LocationSchedules.json');

    final employeeCount =
        schedules.fold<int>(0, (sum, s) => sum + s.employeeSchedules.length);
    Extensions.logLine(
        '${Extensions.linePrefix} Stores: ${schedules.length}; Employees: $employeeCount; JSON chars: ${json.length}');

    BenchmarkSink.consume(schedules.length);
    BenchmarkSink.consumeObject(schedules);
  }

  static int? _currentRssBytes() {
    try {
      return ProcessInfo.currentRss;
    } on UnsupportedError {
      return null;
    }
  }
}

class _AllocationPayload {
  _AllocationPayload(this.id, this.value, this.label);

  final int id;
  final int value;
  final String label;
}
