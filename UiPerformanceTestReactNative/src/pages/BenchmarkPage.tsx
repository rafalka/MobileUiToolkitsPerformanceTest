import React from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';

import { TestSpec } from '../models/models';
import {
  CloseButton,
  OutputStrip,
  RUN_ALL_TITLE,
  useTestRunner,
  VerticalTestLauncher,
} from './testRunner';

/**
 * Host page for non-UI (language / framework) benchmarks: vertical test buttons and a log strip,
 * without a content area for rendered views. The first test may be "Run All", which runs every
 * other test in sequence.
 */
export function BenchmarkPage({
  tests,
  onClose,
}: {
  tests: TestSpec[];
  onClose: () => void;
}) {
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
      <OutputStrip text={runner.outputText} maxLines={16} />
      <CloseButton onClose={onClose} />
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1 },
  list: { paddingHorizontal: 12, paddingTop: 12 },
});
