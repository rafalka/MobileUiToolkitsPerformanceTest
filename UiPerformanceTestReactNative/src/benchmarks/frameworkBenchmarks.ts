import {
  exists,
  readFile,
  TemporaryDirectoryPath,
  unlink,
  writeFile,
} from '@dr.pogodin/react-native-fs';

import { Extensions } from '../extensions';
import { LocationsScheduleVm } from '../models/models';
import { BenchmarkSink } from './benchmarkSink';

declare const HermesInternal:
  | { getInstrumentedStats?: () => Record<string, number> }
  | undefined;

class AllocationPayload {
  constructor(
    readonly id: number,
    readonly value: number,
    readonly label: string,
  ) {}
}

/** Bytes allocated on the Hermes heap so far, or null when the engine does not report it. */
function allocatedHeapBytes(): number | null {
  try {
    const stats =
      typeof HermesInternal !== 'undefined'
        ? HermesInternal?.getInstrumentedStats?.()
        : undefined;
    const value = stats?.js_totalAllocatedBytes;
    return typeof value === 'number' ? value : null;
  } catch {
    return null;
  }
}

/**
 * JavaScript / React Native framework microbenchmarks covering collections, strings, allocation
 * volume, file I/O (@dr.pogodin/react-native-fs), and JSON deserialization of the shared
 * LocationSchedules.json asset.
 */
export const FrameworkBenchmarks = {
  collectionElementCount: 2_000_000,
  dictionaryEntryCount: 500_000,
  stringConcatIterations: 10_000,
  allocationObjectCount: 500_000,
  filePayloadBytes: 2 * 1024 * 1024,

  listAddAndEnumerate(): void {
    const list: number[] = [];
    for (let i = 0; i < FrameworkBenchmarks.collectionElementCount; i++) {
      list.push(i);
    }

    let sum = 0;
    for (const value of list) {
      sum += value;
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(list);
  },

  arrayResizeAndCopy(): void {
    const count = FrameworkBenchmarks.collectionElementCount;
    let capacity = 0;
    let length = 0;
    let source = new Int32Array(0);
    for (let i = 0; i < count; i++) {
      if (i === capacity) {
        const newCapacity = capacity === 0 ? 4 : capacity * 2;
        const resized = new Int32Array(newCapacity);
        for (let j = 0; j < length; j++) {
          resized[j] = source[j];
        }
        source = resized;
        capacity = newCapacity;
      }
      source[i] = i;
      length = i + 1;
    }

    const trimmed = new Int32Array(count);
    for (let i = 0; i < count; i++) {
      trimmed[i] = source[i];
    }
    source = trimmed;

    const destination = new Int32Array(count);
    for (let i = 0; i < count; i++) {
      destination[i] = source[i];
    }

    let sum = 0;
    for (let i = 0; i < destination.length; i++) {
      sum += destination[i];
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(destination);
  },

  dictionaryInsertAndLookup(): void {
    const map = new Map<number, number>();
    for (let i = 0; i < FrameworkBenchmarks.dictionaryEntryCount; i++) {
      map.set(i, i * 3);
    }

    let sum = 0;
    for (let i = 0; i < FrameworkBenchmarks.dictionaryEntryCount; i++) {
      sum += map.get(i)!;
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(map);
  },

  stringConcatVsBuilder(): void {
    Extensions.logExecutionTime(
      FrameworkBenchmarks.naiveStringConcat,
      'Naive string concatenation',
    );
    Extensions.logExecutionTime(
      FrameworkBenchmarks.stringBuilderAppend,
      'StringBuilder append',
    );
  },

  naiveStringConcat(): void {
    let text = '';
    for (let i = 0; i < FrameworkBenchmarks.stringConcatIterations; i++) {
      text += 'x';
    }
    BenchmarkSink.consume(text.length);
    BenchmarkSink.consumeObject(text);
  },

  /** JavaScript has no StringBuilder; collecting parts and joining once is the idiomatic equivalent. */
  stringBuilderAppend(): void {
    const parts: string[] = [];
    for (let i = 0; i < FrameworkBenchmarks.stringConcatIterations; i++) {
      parts.push('x');
    }
    const text = parts.join('');
    BenchmarkSink.consume(text.length);
    BenchmarkSink.consumeObject(text);
  },

  allocationPressure(): void {
    const before = allocatedHeapBytes();

    const count = FrameworkBenchmarks.allocationObjectCount;
    const holders = new Array<AllocationPayload>(count);
    for (let i = 0; i < count; i++) {
      holders[i] = new AllocationPayload(i, i * 2, String(i));
    }

    const after = allocatedHeapBytes();
    if (before !== null && after !== null) {
      Extensions.logLine(
        `${Extensions.linePrefix} Approx allocated: ${Math.max(
          0,
          after - before,
        )} bytes (Hermes heap)`,
      );
    } else {
      Extensions.logLine(
        `${Extensions.linePrefix} Approx allocated: unavailable on this engine`,
      );
    }

    let checksum = 0;
    for (let i = 0; i < holders.length; i++) {
      checksum += holders[i].id;
    }
    BenchmarkSink.consume(checksum);
    BenchmarkSink.consumeObject(holders);
  },

  async fileWriteAndRead(): Promise<void> {
    const path = `${TemporaryDirectoryPath}/uiperf-bench-${Date.now()}.bin`;
    const payload = new Uint8Array(FrameworkBenchmarks.filePayloadBytes);
    for (let i = 0; i < payload.length; i++) {
      payload[i] = i & 0xff; // eslint-disable-line no-bitwise
    }

    try {
      await Extensions.logExecutionTimeAsync(
        () => writeFile(path, payload.buffer),
        'RNFS.writeFile',
      );

      let roundTrip: ArrayBuffer | null = null;
      await Extensions.logExecutionTimeAsync(async () => {
        roundTrip = await readFile(path, 'ArrayBuffer');
      }, 'RNFS.readFile');

      const length = (roundTrip as ArrayBuffer | null)?.byteLength ?? -1;
      if (length !== payload.length) {
        throw new Error('File round-trip length mismatch.');
      }

      BenchmarkSink.consume(length);
      BenchmarkSink.consumeObject(roundTrip);
    } finally {
      if (await exists(path)) {
        await unlink(path);
      }
    }
  },

  async jsonDeserializeLocationSchedules(): Promise<void> {
    const json = await Extensions.logExecutionTimeAsync(
      () => Extensions.loadTextAsset('LocationSchedules.json'),
      'Load LocationSchedules.json asset',
    );

    const schedules = Extensions.logExecutionTime(
      () => LocationsScheduleVm.listFromJson(json),
      'Deserialize LocationSchedules.json',
    );

    const employeeCount = schedules.reduce(
      (sum, s) => sum + s.employeeSchedules.length,
      0,
    );
    Extensions.logLine(
      `${Extensions.linePrefix} Stores: ${schedules.length}; Employees: ${employeeCount}; JSON chars: ${json.length}`,
    );

    BenchmarkSink.consume(schedules.length);
    BenchmarkSink.consumeObject(schedules);
  },
};
