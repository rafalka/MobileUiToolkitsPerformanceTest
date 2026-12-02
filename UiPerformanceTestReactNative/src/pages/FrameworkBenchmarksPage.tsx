import React from 'react';

import { FrameworkBenchmarks } from '../benchmarks/frameworkBenchmarks';
import { Extensions } from '../extensions';
import { TestSpec } from '../models/models';
import { BenchmarkPage } from './BenchmarkPage';
import { RUN_ALL_TITLE } from './testRunner';

export const FRAMEWORK_BENCHMARKS_TITLE = 'Framework Benchmarks (JavaScript)';

/** JavaScript / React Native framework microbenchmarks (collections, strings, allocation, file I/O, JSON). */
const tests: TestSpec[] = [
  {
    title: RUN_ALL_TITLE,
    description: 'Runs every framework microbenchmark in sequence',
    testAction: () => {}, // replaced by BenchmarkPage
  },
  {
    title: 'List<>',
    description: `Add and enumerate ${FrameworkBenchmarks.collectionElementCount} ints`,
    testAction: () =>
      Extensions.logExecutionTime(
        FrameworkBenchmarks.listAddAndEnumerate,
        'List add and enumerate',
      ),
  },
  {
    title: 'Array Resize/Copy',
    description: `Grow and copy ${FrameworkBenchmarks.collectionElementCount} ints`,
    testAction: () =>
      Extensions.logExecutionTime(
        FrameworkBenchmarks.arrayResizeAndCopy,
        'Array resize and copy',
      ),
  },
  {
    title: 'Dictionary',
    description: `Insert and lookup ${FrameworkBenchmarks.dictionaryEntryCount} entries`,
    testAction: () =>
      Extensions.logExecutionTime(
        FrameworkBenchmarks.dictionaryInsertAndLookup,
        'Dictionary insert and lookup',
      ),
  },
  {
    title: 'Strings',
    description: 'Naive concatenation vs array join',
    testAction: () => FrameworkBenchmarks.stringConcatVsBuilder(),
  },
  {
    title: 'Memory Allocation',
    description: `Allocate ${FrameworkBenchmarks.allocationObjectCount} objects; log Hermes heap delta`,
    testAction: () =>
      Extensions.logExecutionTime(
        FrameworkBenchmarks.allocationPressure,
        'Managed allocation pressure',
      ),
  },
  {
    title: 'File I/O',
    description: `Write/read ${
      FrameworkBenchmarks.filePayloadBytes / (1024 * 1024)
    } MiB in temp directory`,
    testAction: () => FrameworkBenchmarks.fileWriteAndRead(),
  },
  {
    title: 'JSON LocationSchedules',
    description: 'Load asset and deserialize LocationSchedules.json',
    testAction: () => FrameworkBenchmarks.jsonDeserializeLocationSchedules(),
  },
];

export function FrameworkBenchmarksPage({ onClose }: { onClose: () => void }) {
  return <BenchmarkPage tests={tests} onClose={onClose} />;
}
