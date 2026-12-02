import NativePerfFrame from '../specs/NativePerfFrame';

declare const global: { gc?: () => void };

/**
 * Waits until the next frame has been mounted, laid out and drawn on the UI thread.
 * Falls back to two animation frames where the native module is not available (iOS).
 */
export function awaitFrameDrawn(): Promise<void> {
  if (NativePerfFrame) {
    return NativePerfFrame.awaitFrameDrawn();
  }
  return new Promise(resolve =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );
}

/** Best-effort GC before a timed run: the Hermes heap (when `gc` is exposed) and the JVM heap. */
export function collectGarbage(): void {
  if (typeof global.gc === 'function') {
    global.gc();
  }
  NativePerfFrame?.collectGarbage();
}

/**
 * Signals that generated test UI has been committed by React (render, Yoga layout and the Fabric
 * commit are done; the UI thread has not mounted or drawn it yet).
 *
 * The page arms the signal right before a timed run; the generated root captures the armed signal
 * when it first renders and completes it from `useLayoutEffect`. Content rendered for an earlier run
 * never completes a later run's signal.
 */
export class CommitSignal {
  private static pending: CommitSignal | null = null;

  readonly promise: Promise<void>;
  private resolve!: () => void;

  private constructor() {
    this.promise = new Promise<void>(resolve => {
      this.resolve = resolve;
    });
  }

  static arm(): CommitSignal {
    const signal = new CommitSignal();
    CommitSignal.pending = signal;
    return signal;
  }

  static disarm(): void {
    CommitSignal.pending = null;
  }

  /** Signal armed for the run that is rendering now, or null. */
  static get current(): CommitSignal | null {
    return CommitSignal.pending;
  }

  complete(): void {
    if (CommitSignal.pending === this) {
      CommitSignal.pending = null;
    }
    this.resolve();
  }
}
