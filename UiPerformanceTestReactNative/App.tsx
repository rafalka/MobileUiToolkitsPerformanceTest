import React, { useCallback, useEffect, useState } from 'react';
import {
  BackHandler,
  Pressable,
  ScrollView,
  StatusBar,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';

import { Extensions } from './src/extensions';
import {
  FRAMEWORK_BENCHMARKS_TITLE,
  FrameworkBenchmarksPage,
} from './src/pages/FrameworkBenchmarksPage';
import {
  LANGUAGE_BENCHMARKS_TITLE,
  LanguageBenchmarksPage,
} from './src/pages/LanguageBenchmarksPage';
import {
  LOCATION_GRID_TITLE,
  LocationGridTestPage,
} from './src/pages/LocationGridTestPage';
import { AppButton } from './src/pages/testRunner';

type PageId = 'grid' | 'language' | 'framework';

const pages: { id: PageId; buttonText: string; title: string }[] = [
  {
    id: 'grid',
    buttonText: 'Open LocationGridTestPage',
    title: LOCATION_GRID_TITLE,
  },
  {
    id: 'language',
    buttonText: 'Open LanguageBenchmarksPage',
    title: LANGUAGE_BENCHMARKS_TITLE,
  },
  {
    id: 'framework',
    buttonText: 'Open FrameworkBenchmarksPage',
    title: FRAMEWORK_BENCHMARKS_TITLE,
  },
];

/** Minimal stack of one: the main page, or one test page (app-bar back arrow / Android back). */
function App() {
  const [page, setPage] = useState<PageId | null>(null);

  const openPage = useCallback((id: PageId, title: string) => {
    Extensions.logLine(
      `${Extensions.longLine}\n${Extensions.linePrefix}Opening test page: ${title}`,
    );
    setPage(id);
  }, []);

  const closePage = useCallback(() => setPage(null), []);

  useEffect(() => {
    const subscription = BackHandler.addEventListener(
      'hardwareBackPress',
      () => {
        if (page === null) {
          return false;
        }
        setPage(null);
        return true;
      },
    );
    return () => subscription.remove();
  }, [page]);

  const title =
    page === null ? Extensions.appTitle : pages.find(p => p.id === page)!.title;

  return (
    <SafeAreaProvider>
      <StatusBar barStyle="dark-content" />
      <SafeAreaView style={styles.root}>
        <View style={styles.appBar}>
          {page !== null && (
            <Pressable onPress={closePage} hitSlop={12} style={styles.back}>
              <Text style={styles.appBarTitle}>←</Text>
            </Pressable>
          )}
          <Text style={styles.appBarTitle} numberOfLines={1}>
            {title}
          </Text>
        </View>
        {page === null && (
          <ScrollView contentContainerStyle={styles.mainList}>
            {pages.map(p => (
              <AppButton
                key={p.id}
                title={p.buttonText}
                onPress={() => openPage(p.id, p.title)}
                style={styles.mainButton}
              />
            ))}
          </ScrollView>
        )}
        {page === 'grid' && <LocationGridTestPage />}
        {page === 'language' && <LanguageBenchmarksPage />}
        {page === 'framework' && <FrameworkBenchmarksPage />}
      </SafeAreaView>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: '#FFFBFE' },
  appBar: {
    height: 56,
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 16,
  },
  back: { marginRight: 16 },
  appBarTitle: { fontSize: 22, color: '#1C1B1F' },
  mainList: { padding: 30 },
  mainButton: { marginBottom: 25 },
});

export default App;
