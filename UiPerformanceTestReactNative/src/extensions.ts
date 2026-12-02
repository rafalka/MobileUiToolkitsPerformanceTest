import { Platform } from 'react-native';
import {
  MainBundlePath,
  readFile,
  readFileAssets,
} from '@dr.pogodin/react-native-fs';

/** React Native's high-resolution clock (global `performance`). */
declare const performance: { now(): number };

/** Log text of the running test, shown by the page's "Details…" button; null when not capturing. */
let capture: string[] | null = null;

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
    capture?.push(message);
  },

  /** Starts copying log output into a fresh buffer (one test run). */
  beginCapture(): void {
    capture = [];
  },

  /** Stops copying log output and returns what was captured. */
  endCapture(): string {
    const text = capture?.join('\n') ?? '';
    capture = null;
    return text;
  },

  /** Log lines of a captured run without the decorative separators and prefixes. */
  detailLines(captured: string): string[] {
    return captured
      .split('\n')
      .map(line => {
        let text = line.trim();
        if (text.length === 0 || /^\u25ac+$/.test(text)) {
          return '';
        }
        if (text.startsWith(Extensions.linePrefix)) {
          text = text.substring(Extensions.linePrefix.length).trimStart();
        }
        return text;
      })
      .filter(line => line.length > 0);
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
    Extensions.logLine(
      `${Extensions.longLine}\n${Extensions.linePrefix} Executing "${name}"...`,
    );
    const start = performance.now();
    try {
      return action();
    } finally {
      const elapsed = Extensions.elapsedMs(start);
      Extensions.logLine(
        `${Extensions.shortLine}\n${Extensions.linePrefix} "${name}" execution completed in ${elapsed} ms\n${Extensions.longLine}`,
      );
    }
  },

  async logExecutionTimeAsync<T>(
    action: () => Promise<T>,
    name: string,
  ): Promise<T> {
    Extensions.logLine(
      `${Extensions.longLine}\n${Extensions.linePrefix} Executing "${name}"...`,
    );
    const start = performance.now();
    try {
      return await action();
    } finally {
      const elapsed = Extensions.elapsedMs(start);
      Extensions.logLine(
        `${Extensions.shortLine}\n${Extensions.linePrefix} "${name}" execution completed in ${elapsed} ms\n${Extensions.longLine}`,
      );
    }
  },
};
