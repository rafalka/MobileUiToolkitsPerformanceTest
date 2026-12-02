import { Platform } from 'react-native';
import {
  MainBundlePath,
  readFile,
  readFileAssets,
} from '@dr.pogodin/react-native-fs';

/** React Native's high-resolution clock (global `performance`). */
declare const performance: { now(): number };

/**
 * Logging and timing helpers shared by every test page. Messages use the same format as the
 * other apps of the suite, so parse-perf-logcat.py can read them (logcat tag `ReactNativeJS`).
 */
export const Extensions = {
  /** Display / log name used for app-start events and launcher titles. */
  appTitle: 'UI Perf Test React Native',

  shortLine: '▬▬▬▬▬▬',
  longLine: '▬▬▬▬▬▬▬▬▬▬▬▬',
  linePrefix: '█ ',

  logLine(message: string): void {
    console.log(message);
  },

  /** Milliseconds since an arbitrary origin, with sub-millisecond resolution. */
  now(): number {
    return performance.now();
  },

  /** Whole milliseconds elapsed since [start], truncated like the other apps' stopwatches. */
  elapsedMs(start: number): number {
    return Math.floor(performance.now() - start);
  },

  /**
   * Loads a text file packaged with the app: Android assets (android/app/src/main/assets), or
   * the main bundle on iOS.
   */
  loadTextAsset(name: string): Promise<string> {
    return Platform.OS === 'android'
      ? readFileAssets(name, 'utf8')
      : readFile(`${MainBundlePath}/${name}`, 'utf8');
  },

  logExecutionTime<T>(action: () => T, name: string): T {
    console.log(
      `${Extensions.longLine}\n${Extensions.linePrefix} Executing "${name}"...`,
    );
    const start = performance.now();
    try {
      return action();
    } finally {
      const elapsed = Extensions.elapsedMs(start);
      console.log(
        `${Extensions.shortLine}\n${Extensions.linePrefix} "${name}" execution completed in ${elapsed} ms\n${Extensions.longLine}`,
      );
    }
  },

  async logExecutionTimeAsync<T>(
    action: () => Promise<T>,
    name: string,
  ): Promise<T> {
    console.log(
      `${Extensions.longLine}\n${Extensions.linePrefix} Executing "${name}"...`,
    );
    const start = performance.now();
    try {
      return await action();
    } finally {
      const elapsed = Extensions.elapsedMs(start);
      console.log(
        `${Extensions.shortLine}\n${Extensions.linePrefix} "${name}" execution completed in ${elapsed} ms\n${Extensions.longLine}`,
      );
    }
  },
};
