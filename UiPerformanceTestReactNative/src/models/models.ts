/**
 * Represents an employee schedule entry with basic shift information.
 * Contains the employee's name, start time, and end time for a specific shift.
 */
export class ScheduleEmployeeVm {
  constructor(
    /** The full name of the employee. */
    readonly name: string,
    /** Shift start, typically "HH:MM AM/PM" (e.g. "9:30 AM"). */
    readonly startTime: string,
    /** Shift end, typically "HH:MM AM/PM" (e.g. "5:30 PM"). */
    readonly endTime: string,
  ) {}

  static fromJson(json: any): ScheduleEmployeeVm {
    return new ScheduleEmployeeVm(
      json.Name as string,
      json.StartTime as string,
      json.EndTime as string,
    );
  }
}

/** A location's schedule containing all employee schedules for that store. */
export class LocationsScheduleVm {
  constructor(
    /** The store identifier and name, e.g. "100 Maple Grove". */
    readonly store: string,
    /** One entry per employee shift. */
    readonly employeeSchedules: ScheduleEmployeeVm[],
  ) {}

  static fromJson(json: any): LocationsScheduleVm {
    return new LocationsScheduleVm(
      json.Store as string,
      (json.EmployeeSchedules as any[]).map(ScheduleEmployeeVm.fromJson),
    );
  }

  /** Parses the shared LocationSchedules.json document. */
  static listFromJson(json: string): LocationsScheduleVm[] {
    return (JSON.parse(json) as any[]).map(LocationsScheduleVm.fromJson);
  }
}

/**
 * A test case that can be executed with timing and logging: a title, a description, the timed
 * action, and optional untimed prepare / finalize actions.
 */
export type TestSpec = {
  title: string;
  description: string;
  testAction: () => Promise<void> | void;
  prepareAction?: () => Promise<void> | void;
  finalizeAction?: () => Promise<void> | void;
};
