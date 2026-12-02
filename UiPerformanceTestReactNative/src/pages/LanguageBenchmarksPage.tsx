import React from 'react';

import { LanguageBenchmarks } from '../benchmarks/languageBenchmarks';
import { Extensions } from '../extensions';
import { TestSpec } from '../models/models';
import { BenchmarkPage } from './BenchmarkPage';
import { RUN_ALL_TITLE } from './testRunner';

export const LANGUAGE_BENCHMARKS_TITLE =
  'Language Benchmarks (JavaScript / Hermes)';

const prepare = LanguageBenchmarks.ensureSettingsAsync;
const settings = () => LanguageBenchmarks.settings;

/**
 * JavaScript language microbenchmarks (loops, floating point, call overhead, typed-array memory).
 * Workload sizes are read from LanguageBenchmarks.json.
 */
const tests: TestSpec[] = [
  {
    title: RUN_ALL_TITLE,
    description:
      'Runs every language microbenchmark (sizes from LanguageBenchmarks.json)',
    testAction: () => {}, // replaced by BenchmarkPage
    prepareAction: prepare,
  },
  {
    title: 'Integer Loop',
    description: 'Sum integers; iteration count from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.integerForLoop,
        `Integer for-loop (${settings().integerLoopIterations} iterations)`,
      ),
    prepareAction: prepare,
  },
  {
    title: 'Floating Point',
    description:
      'Multiply/add/divide; iteration count from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.floatingPointOps,
        `Floating-point ops (${settings().floatingPointIterations} iterations)`,
      ),
    prepareAction: prepare,
  },
  {
    title: 'Direct Calls',
    description:
      'Module-level function calls; count from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.directMethodCalls,
        `Direct method calls (${settings().methodCallIterations})`,
      ),
    prepareAction: prepare,
  },
  {
    title: 'Virtual Calls',
    description:
      'Interface method calls on a class instance; count from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.virtualMethodCalls,
        `Virtual method calls (${settings().methodCallIterations})`,
      ),
    prepareAction: prepare,
  },
  {
    title: 'Array Memory',
    description: 'Fill and sum Int32Array; size from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.arrayFillAndSum,
        `Array fill and sum (${settings().arrayElementCount} ints)`,
      ),
    prepareAction: prepare,
  },
  {
    title: 'Buffer Reuse',
    description:
      'Reuse one Int32Array across outer iterations; sizes from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.bufferReuseOps,
        `Buffer reuse (${settings().spanOuterIterations} x ${
          settings().spanElementCount
        })`,
      ),
    prepareAction: prepare,
  },
  {
    title: 'Memory Fill/Copy',
    description:
      'Element-wise Int32Array fill and copy; size from LanguageBenchmarks.json',
    testAction: () =>
      Extensions.logExecutionTime(
        LanguageBenchmarks.memoryFillAndCopy,
        `Memory fill and copy (${settings().unsafeElementCount} ints)`,
      ),
    prepareAction: prepare,
  },
];

export function LanguageBenchmarksPage({ onClose }: { onClose: () => void }) {
  return <BenchmarkPage tests={tests} onClose={onClose} />;
}
