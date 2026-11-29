/// Represents an employee schedule entry with basic shift information.
/// Contains the employee's name, start time, and end time for a specific shift.
class ScheduleEmployeeVm {
  /// The full name of the employee.
  final String name;

  /// The start time of the employee's shift.
  /// Format is typically "HH:MM AM/PM" (e.g., "9:30 AM").
  final String startTime;

  /// The end time of the employee's shift.
  /// Format is typically "HH:MM AM/PM" (e.g., "5:30 PM").
  final String endTime;

  ScheduleEmployeeVm({
    required this.name,
    required this.startTime,
    required this.endTime,
  });

  factory ScheduleEmployeeVm.fromJson(Map<String, dynamic> json) {
    return ScheduleEmployeeVm(
      name: json['Name'] as String,
      startTime: json['StartTime'] as String,
      endTime: json['EndTime'] as String,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'Name': name,
      'StartTime': startTime,
      'EndTime': endTime,
    };
  }
}

