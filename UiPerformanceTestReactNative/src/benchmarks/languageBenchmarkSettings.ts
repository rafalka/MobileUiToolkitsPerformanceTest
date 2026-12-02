/**
 * Workload sizes for language microbenchmarks, loaded from repository-root LanguageBenchmarks.json
 * (linked into the Android assets).
 */
export class LanguageBenchmarkSettings {
  static readonly assetFileName = 'LanguageBenchmarks.json';

  constructor(
    readonly integerLoopIterations: number,
    readonly floatingPointIterations: number,
    readonly methodCallIterations: number,
    readonly arrayElementCount: number,
    readonly spanElementCount: number,
    readonly spanOuterIterations: number,
    readonly unsafeElementCount: number,
  ) {}

  static fromJson(json: string): LanguageBenchmarkSettings {
    const decoded = JSON.parse(json);
    if (
      decoded === null ||
      typeof decoded !== 'object' ||
      Array.isArray(decoded)
    ) {
      throw new Error(
        `Failed to deserialize ${LanguageBenchmarkSettings.assetFileName}.`,
      );
    }

    const settings = new LanguageBenchmarkSettings(
      decoded.IntegerLoopIterations ?? 50_000_000,
      decoded.FloatingPointIterations ?? 20_000_000,
      decoded.MethodCallIterations ?? 30_000_000,
      decoded.ArrayElementCount ?? 2_000_000,
      decoded.SpanElementCount ?? 512,
      decoded.SpanOuterIterations ?? 200_000,
      decoded.UnsafeElementCount ?? 2_000_000,
    );
    settings.validate();
    return settings;
  }

  validate(): void {
    const checkPositive = (value: number, name: string) => {
      if (!Number.isInteger(value) || value <= 0) {
        throw new RangeError(
          `${name} must be a positive integer (was ${value}).`,
        );
      }
    };

    checkPositive(this.integerLoopIterations, 'IntegerLoopIterations');
    checkPositive(this.floatingPointIterations, 'FloatingPointIterations');
    checkPositive(this.methodCallIterations, 'MethodCallIterations');
    checkPositive(this.arrayElementCount, 'ArrayElementCount');
    checkPositive(this.spanElementCount, 'SpanElementCount');
    checkPositive(this.spanOuterIterations, 'SpanOuterIterations');
    checkPositive(this.unsafeElementCount, 'UnsafeElementCount');
  }
}
