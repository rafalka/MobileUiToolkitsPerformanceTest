/**
 * Holds values produced by microbenchmarks so the engine cannot eliminate the measured work
 * as dead code.
 */
export const BenchmarkSink = {
  intValue: 0,
  doubleValue: 0,
  objectValue: null as unknown,

  consume(value: number): void {
    BenchmarkSink.intValue = value;
  },

  consumeDouble(value: number): void {
    BenchmarkSink.doubleValue = value;
  },

  consumeObject(value: unknown): void {
    BenchmarkSink.objectValue = value;
  },
};
