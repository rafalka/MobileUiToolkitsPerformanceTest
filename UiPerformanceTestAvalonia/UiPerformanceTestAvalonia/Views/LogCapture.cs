#nullable enable

using System;
using System.IO;
using System.Text;

namespace UiPerformanceTestAvalonia.Views;

/// <summary>
/// Copies everything written to <see cref="Console.Out"/> (the performance log) into a buffer while
/// a test runs, so the page can show it under "Details…". Appending is synchronous and cheap, so it
/// does not add UI-thread work to the measured time.
/// </summary>
public static class LogCapture
{
    private static readonly object Gate = new();
    private static StringBuilder? _target;
    private static bool _installed;

    /// <summary>Starts copying console output into <paramref name="target"/>.</summary>
    public static void Begin(StringBuilder target)
    {
        lock (Gate)
        {
            if (!_installed)
            {
                Console.SetOut(new CapturingWriter(Console.Out));
                _installed = true;
            }
            _target = target;
        }
    }

    /// <summary>Stops copying console output.</summary>
    public static void End()
    {
        lock (Gate)
            _target = null;
    }

    private static void Append(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        StringBuilder? target;
        lock (Gate)
            target = _target;
        if (target == null)
            return;
        // The page locks the same builder when it clears or reads it.
        lock (target)
            target.Append(text);
    }

    private sealed class CapturingWriter(TextWriter inner) : TextWriter
    {
        public override Encoding Encoding => inner.Encoding;

        public override void Write(char value)
        {
            inner.Write(value);
            Append(value.ToString());
        }

        public override void Write(string? value)
        {
            inner.Write(value);
            Append(value);
        }

        public override void WriteLine(string? value)
        {
            inner.WriteLine(value);
            Append(value + "\n");
        }

        public override void WriteLine()
        {
            inner.WriteLine();
            Append("\n");
        }

        public override void Flush() => inner.Flush();
    }
}
