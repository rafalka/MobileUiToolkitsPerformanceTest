import type { TurboModule } from 'react-native';
import { TurboModuleRegistry } from 'react-native';

/**
 * App-local TurboModule used by the performance tests (Android implementation in
 * android/app/src/main/java/.../perf/PerfFrameModule.kt).
 */
export interface Spec extends TurboModule {
  /**
   * Resolves on the UI thread right after the next Choreographer frame's traversal (measure,
   * layout and draw). Called after React has committed new content, so that frame mounts and
   * draws it.
   */
  awaitFrameDrawn(): Promise<void>;

  /** Runs a JVM garbage collection (System.gc / runFinalization / gc). */
  collectGarbage(): void;
}

export default TurboModuleRegistry.get<Spec>('PerfFrame');
