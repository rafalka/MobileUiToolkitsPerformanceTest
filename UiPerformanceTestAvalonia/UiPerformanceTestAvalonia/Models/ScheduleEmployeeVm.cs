#nullable enable

using System.Collections.Generic;

namespace UiPerformanceTestAvalonia.Models;

[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
public record ScheduleEmployeeVm(string Name, string StartTime, string EndTime);

[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
public record DetailedScheduleEmployeeVm(
    string Name,
    string StartTime,
    string EndTime,
    string Target,
    string Break)
    : ScheduleEmployeeVm(Name, StartTime, EndTime);

public class LocationsScheduleVm
{
    public required string Store { get; set; }
    public List<ScheduleEmployeeVm> EmployeeSchedules { get; set; } = [];
}
