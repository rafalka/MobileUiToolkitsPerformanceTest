import React, {
  ReactElement,
  useCallback,
  useLayoutEffect,
  useRef,
  useState,
} from 'react';
import {
  Image,
  LayoutChangeEvent,
  ScrollView,
  StyleSheet,
  Text,
  useWindowDimensions,
  View,
} from 'react-native';

import { Extensions } from '../extensions';
import {
  LocationsScheduleVm,
  ScheduleEmployeeVm,
  TestSpec,
} from '../models/models';
import { CommitSignal } from '../perfFrame';
import {
  BUTTONS_ROW_HEIGHT,
  HorizontalTestLauncher,
  SummaryBar,
  useTestRunner,
} from './testRunner';

export const LOCATION_GRID_TITLE = 'Location Grid (React Native)';

const noPhoto = require('../../assets/no_photo.png');

// Reference look (MAUI Controls "Generate Single Grid"): a table whose lines are the LightGray grid
// background showing through 1px padding/spacing around white cells; columns 2*,2*,1*,1*, rows 40.
const ROW_HEIGHT = 40;
const LINE = 1;
const LINE_COLOR = '#D3D3D3';
/** OpenSans-Regular.ttf in android/app/src/main/assets/fonts; bold is synthesized as on Android Views. */
const FONT_FAMILY = 'OpenSans-Regular';

/** Column widths for a table of [width], as a 2*,2*,1*,1* grid with 1px padding and spacing lays them out. */
function columnWidths(width: number): [number, number, number, number] {
  const unit = (width - 2 * LINE - 3 * LINE) / 6;
  return [unit * 2, unit * 2, unit, unit];
}

function storeHeight(employeeCount: number): number {
  return employeeCount * ROW_HEIGHT + (employeeCount - 1) * LINE;
}

/**
 * Root of generated test UI. Completes the commit signal that was armed when it first rendered,
 * once React has committed it (useLayoutEffect runs after the Fabric commit, before the UI thread
 * mounts and draws it).
 */
function GeneratedRoot({ children }: { children: React.ReactNode }) {
  const [signal] = useState(() => CommitSignal.current);
  useLayoutEffect(() => {
    signal?.complete();
  }, [signal]);
  return <>{children}</>;
}

function StoreCell({
  store,
  width,
  height,
}: {
  store: string;
  width: number;
  height: number;
}) {
  return (
    <View style={[styles.storeCell, { width, height }]}>
      <Text style={styles.storeText}>{store}</Text>
    </View>
  );
}

function NameCell({
  employee,
  width,
}: {
  employee: ScheduleEmployeeVm;
  width: number;
}) {
  return (
    <View style={[styles.nameCell, { width }]}>
      <Image source={noPhoto} style={styles.avatar} fadeDuration={0} />
      <Text style={styles.nameText} numberOfLines={1} ellipsizeMode="clip">
        {employee.name}
      </Text>
    </View>
  );
}

function TimeCell({ text, width }: { text: string; width: number }) {
  return (
    <View style={[styles.timeCell, { width }]}>
      <Text style={styles.timeText} numberOfLines={1}>
        {text}
      </Text>
    </View>
  );
}

/** One store: the store cell spanning all employee rows, then a name/start/end row per employee. */
function StoreBlock({
  schedule,
  widths,
}: {
  schedule: LocationsScheduleVm;
  widths: number[];
}) {
  const employees = schedule.employeeSchedules;
  return (
    <View style={styles.row}>
      <StoreCell
        store={schedule.store}
        width={widths[0]}
        height={storeHeight(employees.length)}
      />
      <View style={styles.rows}>
        {employees.map((employee, i) => (
          <View
            key={i}
            style={[styles.employeeRow, i > 0 && styles.rowSpacing]}
          >
            <NameCell employee={employee} width={widths[1]} />
            <TimeCell text={employee.startTime} width={widths[2]} />
            <TimeCell text={employee.endTime} width={widths[3]} />
          </View>
        ))}
      </View>
    </View>
  );
}

/** The whole schedule as one table: a LightGray container whose 1px padding and gaps form the lines. */
function SingleGrid({
  schedule,
  width,
}: {
  schedule: LocationsScheduleVm[];
  width: number;
}) {
  const widths = columnWidths(width);
  const blocks: ReactElement[] = [];
  for (const store of schedule) {
    if (store.employeeSchedules.length === 0) {
      continue;
    }
    blocks.push(
      <View
        key={blocks.length}
        style={blocks.length > 0 ? styles.rowSpacing : undefined}
      >
        <StoreBlock schedule={store} widths={widths} />
      </View>,
    );
  }
  return <View style={styles.grid}>{blocks}</View>;
}

/** Test page for creating location grid layouts based on schedule data. */
export function LocationGridTestPage() {
  const [pageContent, setPageContent] = useState<ReactElement | null>(null);
  const scheduleRef = useRef<LocationsScheduleVm[] | null>(null);
  // Column widths come from the measured test area (like Flutter's LayoutBuilder and Compose's
  // constraints); the window width is only a fallback before the first layout.
  const { width: windowWidth } = useWindowDimensions();
  const windowWidthRef = useRef(windowWidth);
  windowWidthRef.current = windowWidth;
  const areaWidthRef = useRef<number | null>(null);

  const clearPreviousTestUi = useCallback(() => setPageContent(null), []);
  const runner = useTestRunner({ uiTest: true, clearPreviousTestUi });

  const prepareTestEnvironment = useCallback(async () => {
    if (scheduleRef.current === null) {
      // A load or parse failure propagates to the runner, which reports the run as failed
      // instead of timing an empty grid.
      const json = await Extensions.loadTextAsset('LocationSchedules.json');
      scheduleRef.current = LocationsScheduleVm.listFromJson(json);
    }
    setPageContent(null);
  }, []);

  const generateSingleScheduleGrid = useCallback(() => {
    Extensions.logExecutionTime(() => {
      const grid = Extensions.logExecutionTime(
        () => (
          <GeneratedRoot>
            <SingleGrid
              schedule={scheduleRef.current!}
              width={areaWidthRef.current ?? windowWidthRef.current}
            />
          </GeneratedRoot>
        ),
        'generateSingleGrid',
      );
      Extensions.logExecutionTime(
        () => setPageContent(grid),
        'Adding generated view to page',
      );
    }, 'GenerateSingleGrid');
  }, []);

  const areaLogged = useRef(false);
  const onTestAreaLayout = useCallback((e: LayoutChangeEvent) => {
    const { width: w, height: h } = e.nativeEvent.layout;
    areaWidthRef.current = w;
    if (areaLogged.current) {
      return;
    }
    areaLogged.current = true;
    Extensions.logLine(
      `${Extensions.linePrefix}Test area: ${w.toFixed(0)} x ${h.toFixed(0)} dp`,
    );
  }, []);

  const [tests] = useState<TestSpec[]>(() => [
    {
      title: 'Generate Single Grid',
      description: 'Generate Single Grid',
      testAction: generateSingleScheduleGrid,
      prepareAction: prepareTestEnvironment,
    },
  ]);

  return (
    <View style={styles.page}>
      <ScrollView
        horizontal
        style={styles.launchers}
        contentContainerStyle={styles.launchersContent}
      >
        {tests.map(test => (
          <HorizontalTestLauncher
            key={test.title}
            test={test}
            lastTime={runner.lastExecutionTimes[test.title]}
            disabled={runner.isRunning}
            onPress={() => runner.runTest(test)}
          />
        ))}
      </ScrollView>
      {/* Same layout in every app: 88dp test buttons, the test area filling the rest of the page,
          and a 48dp one-line summary at the bottom. */}
      <View style={styles.testArea} onLayout={onTestAreaLayout}>
        <ScrollView>{pageContent}</ScrollView>
      </View>
      <SummaryBar text={runner.outputText} details={runner.details} />
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1 },
  testArea: { flex: 1, width: '100%', overflow: 'hidden' },
  // Tall enough for a button plus its "last/avg" label underneath.
  launchers: { height: BUTTONS_ROW_HEIGHT, flexGrow: 0 },
  launchersContent: { paddingHorizontal: 16, paddingVertical: 8 },
  grid: {
    backgroundColor: LINE_COLOR,
    padding: LINE,
    alignItems: 'flex-start',
  },
  row: { flexDirection: 'row', alignItems: 'flex-start' },
  rows: { marginLeft: LINE },
  rowSpacing: { marginTop: LINE },
  employeeRow: { flexDirection: 'row', height: ROW_HEIGHT },
  storeCell: {
    backgroundColor: '#FFFFFF',
    paddingLeft: 24,
    alignItems: 'center',
    justifyContent: 'center',
  },
  storeText: {
    fontFamily: FONT_FAMILY,
    fontSize: 14,
    fontWeight: 'bold',
    color: '#000000',
    textAlign: 'center',
  },
  nameCell: {
    height: ROW_HEIGHT,
    paddingLeft: 12,
    backgroundColor: '#FFFFFF',
    flexDirection: 'row',
    alignItems: 'center',
  },
  avatar: { width: 24, height: 24, marginRight: 12 },
  nameText: {
    flexShrink: 1,
    fontFamily: FONT_FAMILY,
    fontSize: 13,
    fontWeight: 'bold',
    color: '#000000',
  },
  timeCell: {
    marginLeft: LINE,
    height: ROW_HEIGHT,
    backgroundColor: '#FFFFFF',
    alignItems: 'center',
    justifyContent: 'center',
  },
  timeText: { fontFamily: FONT_FAMILY, fontSize: 13, color: '#000000' },
});
