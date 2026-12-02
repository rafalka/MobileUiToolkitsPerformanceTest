import { Extensions } from '../extensions';
import { BenchmarkSink } from './benchmarkSink';
import { LanguageBenchmarkSettings } from './languageBenchmarkSettings';

/**
 * JavaScript (Hermes) language-level microbenchmarks. Same algorithms as the other apps; workload
 * sizes come from LanguageBenchmarks.json.
 *
 * JavaScript has one number type (IEEE double), so integer sums are doubles here; the largest sum
 * (Integer for-loop, ~1.25e15) is still exact.
 */
let settingsValue: LanguageBenchmarkSettings | null = null;
let loadPromise: Promise<void> | null = null;

export interface IAdder {
  add(a: number, b: number): number;
}

class Adder implements IAdder {
  add(a: number, b: number): number {
    return a + b;
  }
}

/**
 * Plain module-level function, exported so it escapes the module and the compiler cannot treat
 * it as a known single-use callee (JavaScript has no "never inline" annotation).
 */
export function nonInlineAdd(a: number, b: number): number {
  return a + b;
}

export const LanguageBenchmarks = {
  get settings(): LanguageBenchmarkSettings {
    if (settingsValue === null) {
      throw new Error(
        `${LanguageBenchmarkSettings.assetFileName} has not been loaded. Call ensureSettingsAsync first.`,
      );
    }
    return settingsValue;
  },

  ensureSettingsAsync(): Promise<void> {
    if (settingsValue !== null) {
      return Promise.resolve();
    }
    return (loadPromise ??= (async () => {
      const json = await Extensions.loadTextAsset(
        LanguageBenchmarkSettings.assetFileName,
      );
      settingsValue = LanguageBenchmarkSettings.fromJson(json);
      Extensions.logLine(
        `${Extensions.linePrefix} Loaded ${LanguageBenchmarkSettings.assetFileName}`,
      );
    })().catch(e => {
      loadPromise = null;
      throw e;
    }));
  },

  integerForLoop(): void {
    const iterations = LanguageBenchmarks.settings.integerLoopIterations;
    let sum = 0;
    for (let i = 0; i < iterations; i++) {
      sum += i;
    }
    BenchmarkSink.consume(sum);
  },

  floatingPointOps(): void {
    const iterations = LanguageBenchmarks.settings.floatingPointIterations;
    let acc = 1.0;
    for (let i = 1; i <= iterations; i++) {
      acc = acc * 1.0000001 + i * 0.0000001;
      acc /= 1.00000005;
    }
    BenchmarkSink.consumeDouble(acc);
  },

  directMethodCalls(): void {
    const iterations = LanguageBenchmarks.settings.methodCallIterations;
    let sum = 0;
    for (let i = 0; i < iterations; i++) {
      sum = nonInlineAdd(sum, 1);
    }
    BenchmarkSink.consume(sum);
  },

  virtualMethodCalls(): void {
    const iterations = LanguageBenchmarks.settings.methodCallIterations;
    const adder: IAdder = new Adder();
    let sum = 0;
    for (let i = 0; i < iterations; i++) {
      sum = adder.add(sum, 1);
    }
    BenchmarkSink.consume(sum);
  },

  arrayFillAndSum(): void {
    const count = LanguageBenchmarks.settings.arrayElementCount;
    const data = new Int32Array(count);
    for (let i = 0; i < data.length; i++) {
      data[i] = i;
    }

    let sum = 0;
    for (let i = 0; i < data.length; i++) {
      sum += data[i];
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(data);
  },

  /** Reuses one heap buffer across outer iterations (same algorithm on every framework). */
  bufferReuseOps(): void {
    const {
      spanOuterIterations: outerIterations,
      spanElementCount: elementCount,
    } = LanguageBenchmarks.settings;
    const buffer = new Int32Array(elementCount);
    let total = 0;

    for (let outer = 0; outer < outerIterations; outer++) {
      for (let i = 0; i < buffer.length; i++) {
        buffer[i] = i + outer;
      }

      let sum = 0;
      for (let i = 0; i < buffer.length; i++) {
        sum += buffer[i];
      }
      total ^= sum; // eslint-disable-line no-bitwise
    }

    BenchmarkSink.consume(total);
    BenchmarkSink.consumeObject(buffer);
  },

  /** Element-wise fill, copy, and sum of two heap int buffers (same algorithm everywhere). */
  memoryFillAndCopy(): void {
    const count = LanguageBenchmarks.settings.unsafeElementCount;
    const source = new Int32Array(count);
    const destination = new Int32Array(count);

    for (let i = 0; i < count; i++) {
      source[i] = i;
    }

    for (let i = 0; i < count; i++) {
      destination[i] = source[i];
    }

    let sum = 0;
    for (let i = 0; i < count; i++) {
      sum += destination[i];
    }

    BenchmarkSink.consume(sum);
    BenchmarkSink.consumeObject(destination);
  },
};
