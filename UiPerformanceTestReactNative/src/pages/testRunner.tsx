import React, { useCallback, useRef, useState } from 'react';
import {
  Modal,
  StyleProp,
  ViewStyle,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';

import { Extensions } from '../extensions';
import { TestSpec } from '../models/models';
import { awaitFrameDrawn, collectGarbage, CommitSignal } from '../perfFrame';

export const RUN_ALL_TITLE = 'Run All';

/** Height of the test buttons row, the same in every app of the suite. */
export const BUTTONS_ROW_HEIGHT = 88;
/** Height of the one-line summary row, the same in every app of the suite. */
export const SUMMARY_ROW_HEIGHT = 48;

/** How long a UI test waits for its generated content to be committed (as Compose's first-draw timeout). */
const COMMIT_TIMEOUT_MS = 10_000;

/** Resolves true when [promise] settles first, false after [ms] milliseconds. */
function settlesWithin(promise: Promise<void>, ms: number): Promise<boolean> {
  return new Promise(resolve => {
    const timer = setTimeout(() => resolve(false), ms);
    promise.then(() => {
      clearTimeout(timer);
      resolve(true);
    });
  });
}

function logException(e: unknown): void {
  Extensions.logLine(
    `${Extensions.longLine}\n${Extensions.linePrefix} EXCEPTION:\n${Extensions.linePrefix} ${e}\n${Extensions.shortLine}`,
  );
}

type RunnerOptions = {
  /** UI pages wait for the generated content to be committed and drawn, and log the split. */
  uiTest: boolean;
  /** Drops the previous generated UI before a timed run (UI pages only). */
  clearPreviousTestUi?: () => void;
};

/**
 * Shared timed-test runner: prepare/run/finalize, stopwatch logging, last-execution labels, and
 * "Run All" over child tests. Mirrors the PerformanceTestRunner of the Flutter app.
 */
export function useTestRunner(options: RunnerOptions) {
  const [outputText, setOutputText] = useState('');
  const [details, setDetails] = useState('');
  const [lastExecutionTimes, setLastExecutionTimes] = useState<
    Record<string, string>
  >({});
  const [isRunning, setIsRunning] = useState(false);
  const stats = useRef(new Map<string, { sum: number; count: number }>());
  // Synchronous guard: isRunning (state) only disables the buttons on the next render.
  const running = useRef(false);
  const optionsRef = useRef(options);
  optionsRef.current = options;

  const reportLastExecutionTime = useCallback(
    (title: string, elapsed: number) => {
      const previous = stats.current.get(title) ?? { sum: 0, count: 0 };
      const next = { sum: previous.sum + elapsed, count: previous.count + 1 };
      stats.current.set(title, next);
      const average = Math.floor(next.sum / next.count);
      setLastExecutionTimes(times => ({
        ...times,
        [title]: `last: ${elapsed} ms, avg: ${average} ms`,
      }));
    },
    [],
  );

  /** Drops the previous generated UI and lets that removal be drawn before the clock starts. */
  const clearAndCollect = useCallback(async () => {
    const { uiTest, clearPreviousTestUi } = optionsRef.current;
    clearPreviousTestUi?.();
    if (uiTest) {
      await awaitFrameDrawn();
      await awaitFrameDrawn();
    }
    collectGarbage();
  }, []);

  const runAllChildTests = useCallback(
    async (tests: TestSpec[]) => {
      for (const test of tests) {
        if (test.title === RUN_ALL_TITLE) {
          continue;
        }
        await test.prepareAction?.();
        await clearAndCollect();

        const start = Extensions.now();
        await test.testAction();
        reportLastExecutionTime(test.title, Extensions.elapsedMs(start));
      }
    },
    [clearAndCollect, reportLastExecutionTime],
  );

  const runTest = useCallback(
    async (test: TestSpec) => {
      if (running.current) {
        return;
      }
      running.current = true;
      const { uiTest } = optionsRef.current;
      const output = `Starting test ${test.title}: ${test.description}`;
      Extensions.beginCapture();
      Extensions.logLine(
        `${Extensions.longLine}\n${Extensions.linePrefix}${output}`,
      );
      setOutputText(output);
      setIsRunning(true);

      try {
        await test.prepareAction?.();

        // Drop previous generated UI, then GC, before timing the next run.
        await clearAndCollect();
        if (!uiTest) {
          // Let React render the "Starting test" state first, so it does not interleave with
          // the awaits of async benchmarks.
          await awaitFrameDrawn();
        }

        const commit = uiTest ? CommitSignal.arm() : null;
        const start = Extensions.now();
        let prePaintTime = 0;
        try {
          await test.testAction();
          if (commit) {
            // React renders, lays out (Yoga) and commits the new tree; the UI thread then mounts,
            // measures, lays out and draws it in its next frame.
            // If the generated root never commits (render error, early unmount), give up after
            // the timeout instead of leaving the page stuck, as the Compose app does.
            if (await settlesWithin(commit.promise, COMMIT_TIMEOUT_MS)) {
              prePaintTime = Extensions.elapsedMs(start);
              await awaitFrameDrawn();
            } else {
              Extensions.logLine(
                `${
                  Extensions.linePrefix
                }Generated UI was not committed within ${
                  COMMIT_TIMEOUT_MS / 1000
                }s`,
              );
            }
          }
        } catch (e) {
          logException(e);
        } finally {
          CommitSignal.disarm();
        }
        const totalTime = Extensions.elapsedMs(start);

        reportLastExecutionTime(test.title, totalTime);

        const message = uiTest
          ? `UI rendering: ${totalTime - prePaintTime}ms\n${
              Extensions.linePrefix
            }Test completed in ${totalTime}ms`
          : `Test completed in ${totalTime}ms`;
        Extensions.logLine(
          `${Extensions.linePrefix}${message}\n${Extensions.longLine}`,
        );
        setOutputText(`Test completed in ${totalTime}ms`);

        await test.finalizeAction?.();
      } catch (e) {
        // Prepare (e.g. asset loading) or finalize failed: report it instead of timing anything.
        logException(e);
        setOutputText(`Test failed: ${e}`);
      } finally {
        setDetails(Extensions.endCapture());
        setIsRunning(false);
        running.current = false;
      }
    },
    [clearAndCollect, reportLastExecutionTime],
  );

  return {
    outputText,
    details,
    lastExecutionTimes,
    isRunning,
    runTest,
    runAllChildTests,
  };
}

/**
 * One-line summary of the current / last test, with a "Details…" button that shows every log line
 * of the last test in a popup.
 */
export function SummaryBar({
  text,
  details,
}: {
  text: string;
  details: string;
}) {
  const [visible, setVisible] = useState(false);
  const lines = visible ? Extensions.detailLines(details) : [];
  return (
    <View style={styles.summaryBar}>
      <Text style={styles.summaryText} numberOfLines={1}>
        {text}
      </Text>
      <AppButton title="Details…" onPress={() => setVisible(true)} />
      <Modal
        visible={visible}
        transparent
        animationType="none"
        onRequestClose={() => setVisible(false)}
      >
        <View style={styles.modalBackdrop}>
          <View style={styles.modalCard}>
            <Text style={styles.modalTitle}>Details</Text>
            <ScrollView style={styles.modalBody}>
              <Text style={styles.outputText}>
                {lines.length > 0 ? lines.join('\n') : 'No test has run yet.'}
              </Text>
            </ScrollView>
            <AppButton title="Close" onPress={() => setVisible(false)} />
          </View>
        </View>
      </Modal>
    </View>
  );
}

export function AppButton({
  title,
  onPress,
  disabled,
  style,
}: {
  title: string;
  onPress: () => void;
  disabled?: boolean;
  style?: StyleProp<ViewStyle>;
}) {
  return (
    <Pressable
      onPress={onPress}
      disabled={disabled}
      style={({ pressed }) => [
        styles.button,
        pressed && styles.buttonPressed,
        disabled && styles.buttonDisabled,
        style,
      ]}
    >
      <Text style={styles.buttonText}>{title}</Text>
    </Pressable>
  );
}

export function HorizontalTestLauncher({
  test,
  lastTime,
  disabled,
  onPress,
}: {
  test: TestSpec;
  lastTime?: string;
  disabled: boolean;
  onPress: () => void;
}) {
  return (
    <View style={styles.horizontalLauncher}>
      <AppButton title={test.title} onPress={onPress} disabled={disabled} />
      <Text style={styles.timeText}>{lastTime ?? ''}</Text>
    </View>
  );
}

export function VerticalTestLauncher({
  test,
  lastTime,
  disabled,
  onPress,
}: {
  test: TestSpec;
  lastTime?: string;
  disabled: boolean;
  onPress: () => void;
}) {
  return (
    <View style={styles.verticalLauncher}>
      <AppButton
        title={test.title}
        onPress={onPress}
        disabled={disabled}
        style={styles.flex}
      />
      <Text style={[styles.timeText, styles.verticalTime]}>
        {lastTime ?? ''}
      </Text>
    </View>
  );
}

export const styles = StyleSheet.create({
  flex: { flex: 1 },
  button: {
    backgroundColor: '#EDE7F6',
    borderRadius: 20,
    paddingHorizontal: 20,
    paddingVertical: 10,
    alignItems: 'center',
    justifyContent: 'center',
  },
  buttonPressed: { backgroundColor: '#D1C4E9' },
  buttonDisabled: { opacity: 0.5 },
  buttonText: { color: '#4A148C', fontSize: 14, fontWeight: '500' },
  outputText: { fontSize: 12, color: '#000000' },
  summaryBar: {
    height: SUMMARY_ROW_HEIGHT,
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 8,
  },
  summaryText: { flex: 1, fontSize: 12, color: '#000000', marginRight: 8 },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.4)',
    justifyContent: 'center',
    padding: 24,
  },
  modalCard: {
    backgroundColor: '#FFFFFF',
    borderRadius: 16,
    padding: 16,
    maxHeight: '90%',
  },
  modalTitle: { fontSize: 18, color: '#000000', marginBottom: 8 },
  modalBody: { marginBottom: 12 },
  horizontalLauncher: { marginRight: 16, alignItems: 'center' },
  verticalLauncher: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 10,
  },
  timeText: { fontSize: 11, color: '#9E9E9E', textAlign: 'center' },
  verticalTime: { width: 110, marginLeft: 12, textAlign: 'right' },
});
