import React from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';

import { TestSpec } from '../models/models';
import {
  RUN_ALL_TITLE,
  SummaryBar,
  useTestRunner,
  VerticalTestLauncher,
} from './testRunner';

/**
 * Host page for non-UI (language / framework) benchmarks: vertical test buttons and a one-line
 * summary with a Details button, without a content area for rendered views. The first test may be "Run All", which runs every
 * other test in sequence.
 */
export function BenchmarkPage({ tests }: { tests: TestSpec[] }) {
  const runner = useTestRunner({ uiTest: false });

  const allTests = tests.map(test =>
    test.title === RUN_ALL_TITLE
      ? { ...test, testAction: () => runner.runAllChildTests(tests) }
      : test,
  );

  return (
    <View style={styles.page}>
      <ScrollView style={styles.page} contentContainerStyle={styles.list}>
        {allTests.map(test => (
          <VerticalTestLauncher
            key={test.title}
            test={test}
            lastTime={runner.lastExecutionTimes[test.title]}
            disabled={runner.isRunning}
            onPress={() => runner.runTest(test)}
          />
        ))}
      </ScrollView>
      <SummaryBar text={runner.outputText} details={runner.details} />
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1 },
  list: { paddingHorizontal: 12, paddingTop: 12 },
});
