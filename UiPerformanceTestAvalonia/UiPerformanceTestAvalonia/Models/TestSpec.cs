#nullable enable

using System;
using System.Threading.Tasks;

namespace UiPerformanceTestAvalonia.Models;

public record TestSpec(string Title, string Description, Func<Task> TestAction, Func<Task>? PrepareAction = null, Func<Task>? FinalizeAction = null);
