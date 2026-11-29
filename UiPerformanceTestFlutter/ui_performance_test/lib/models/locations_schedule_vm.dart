import 'schedule_employee_vm.dart';

/// Represents a location's schedule containing all employee schedules for that store.
/// This model groups employee schedules by store location, allowing for efficient
/// display and management of schedules organized by physical location.
class LocationsScheduleVm {
  /// The store identifier and name.
  /// Format is typically "XXX Store Name" (e.g., "100 Maple Grove").
  final String store;

  /// The list of employee schedules for this store.
  /// Each entry represents a single employee's shift schedule.
  final List<ScheduleEmployeeVm> employeeSchedules;

  LocationsScheduleVm({
    required this.store,
    required this.employeeSchedules,
  });

  factory LocationsScheduleVm.fromJson(Map<String, dynamic> json) {
    return LocationsScheduleVm(
      store: json['Store'] as String,
      employeeSchedules: (json['EmployeeSchedules'] as List)
          .map((e) => ScheduleEmployeeVm.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'Store': store,
      'EmployeeSchedules':
          employeeSchedules.map((e) => e.toJson()).toList(),
    };
  }
}

