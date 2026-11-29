#nullable enable

using Microsoft.Maui.Controls;

namespace UiPerformanceTestMaui.Utils;

/// <summary>
/// Helpers for detecting when inline HTML in a MAUI <see cref="WebView"/> has finished layout and paint.
/// </summary>
public static class WebViewExtensions
{
    private const int PollIntervalMs = 50;

    /// <summary>
    /// Script injected into generated HTML. After DOM load (and web fonts, when supported) it waits for
    /// two animation frames, then sets <c>data-render-ready="true"</c> on the document element.
    /// </summary>
    public const string RenderReadyScript = """
        <script>
        (function(){
          function markReady(){
            var fonts=document.fonts&&document.fonts.ready;
            if(fonts){ fonts.then(paint, paint); } else { paint(); }
          }
          function paint(){
            requestAnimationFrame(function(){
              requestAnimationFrame(function(){
                document.documentElement.setAttribute('data-render-ready','true');
              });
            });
          }
          if(document.readyState==='loading'){
            document.addEventListener('DOMContentLoaded',markReady);
            window.addEventListener('load',markReady);
          } else {
            markReady();
          }
        })();
        </script>
        """;

    private const string RenderStatusScript = """
        (function(){
          if(document.documentElement.getAttribute('data-render-ready')==='true') return 'ready';
          var state=document.readyState;
          if(state==='complete') return 'dom-complete';
          if(state==='interactive'&&document.body&&document.body.children.length>0) return 'dom-interactive';
          return 'pending';
        })()
        """;

    /// <summary>
    /// Waits until the native <see cref="WebView"/> handler is created.
    /// Inline HTML on Android requires a handler before assigning <see cref="WebView.Source"/>.
    /// </summary>
    public static async Task EnsureHandlerAsync(this WebView webView, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(webView);

        while (webView.Handler is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            await Task.Delay(PollIntervalMs, cancellationToken);
        }
    }

    /// <summary>
    /// Waits until HTML assigned to the <see cref="WebView"/> is parsed, laid out, and painted.
    /// Uses JavaScript polling instead of <see cref="WebView.Navigated"/>, which is unreliable for
    /// <see cref="HtmlWebViewSource"/> on Android.
    /// </summary>
    /// <param name="webView">WebView with <see cref="WebView.Source"/> already assigned.</param>
    /// <param name="timeout">Maximum time to wait before throwing <see cref="TimeoutException"/>.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    public static async Task WaitForHtmlContentRenderedAsync(
        this WebView webView,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(webView);
        timeout ??= TimeSpan.FromSeconds(30);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout.Value);
        var ct = timeoutCts.Token;

        await EnsureHandlerAsync(webView, ct);

        var domReadyStreak = 0;
        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                var status = await EvaluateJavaScriptSafeAsync(webView, RenderStatusScript, ct);
                if (IsPaintReady(status))
                {
                    return;
                }

                if (IsDomReady(status))
                {
                    domReadyStreak++;
                    if (domReadyStreak >= 3)
                    {
                        await Task.Delay(100, ct);
                        return;
                    }
                }
                else
                {
                    domReadyStreak = 0;
                }

                await Task.Delay(PollIntervalMs, ct);
            }
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"WebView HTML content was not rendered within {timeout.Value.TotalSeconds:F0}s.");
        }
    }

    private static bool IsPaintReady(string? status) =>
        string.Equals(NormalizeJavaScriptString(status), "ready", StringComparison.Ordinal);

    private static bool IsDomReady(string? status)
    {
        var normalized = NormalizeJavaScriptString(status);
        return normalized is "dom-complete" or "dom-interactive";
    }

    private static string? NormalizeJavaScriptString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().Trim('"').Trim('\'');
    }

    private static async Task<string?> EvaluateJavaScriptSafeAsync(
        WebView webView,
        string script,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return await webView.EvaluateJavaScriptAsync(script);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }
}
