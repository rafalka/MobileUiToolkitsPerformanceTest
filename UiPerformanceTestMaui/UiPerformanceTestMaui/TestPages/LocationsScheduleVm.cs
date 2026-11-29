using System.Diagnostics.CodeAnalysis;

namespace UiPerformanceTestMaui.TestPages;

public class LocationsScheduleVm
{
    public required string Store { get; set; }
    public List<ScheduleEmployeeVm> EmployeeSchedules { get; set; } = [];
}


[method: SetsRequiredMembers]
public record ScheduleEmployeeVm(string Name, string StartTime, string EndTime);

[method: SetsRequiredMembers]
public record DetailedScheduleEmployeeVm(
    string Name,
    string StartTime,
    string EndTime,
    string Target,
    string Break)
    : ScheduleEmployeeVm(Name, StartTime, EndTime);