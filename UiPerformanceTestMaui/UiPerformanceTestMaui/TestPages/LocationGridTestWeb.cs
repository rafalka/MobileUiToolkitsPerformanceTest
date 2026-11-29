#nullable enable

using System.Text;
using Microsoft.Maui.Controls;
using Newtonsoft.Json;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

using static Extensions;

/// <summary>
/// Test page for creating location grid layouts using HTML and WebView.
/// Generates HTML that matches the UI structure of LocationGridTest and displays it
/// in a WebView for performance comparison with native rendering approaches.
/// </summary>
public class LocationGridTestWeb : UiBenchmarkBasePage
{
    private const int RowHeight = 40;
    private List<LocationsScheduleVm>? _schedule;

    protected override string PageTitle => "Location Grid (HTML/WebView)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate HTML Grid", "Generate HTML Grid", GenerateHtmlGrid, PrepareTestEnvironment)
    };

    private async Task PrepareTestEnvironment()
    {
        if (_schedule is null)
        {
            var json = await LoadMauiTextAsset("LocationSchedules.json");
            _schedule = JsonConvert.DeserializeObject<List<LocationsScheduleVm>>(json)!;
        }

        PageContent = null;
    }

    private async Task GenerateHtmlGrid()
    {
        var html = Extensions.LogExecutionTime(GenerateHtml);
        var webView = new WebView();
        AddViewToPage(webView);

        await webView.EnsureHandlerAsync();

        Extensions.LogExecutionTime(
            // No BaseUrl: the platform default (file:///android_asset/ on Android, the app bundle on iOS)
            // lets the page load the app's font and avatar image by file name.
            () => webView.Source = new HtmlWebViewSource { Html = html },
            "Setting WebView source");

        await webView.WaitForHtmlContentRenderedAsync();
    }

    /// <summary>
    /// Builds one CSS grid that mirrors <see cref="LocationGridTest"/>'s single MAUI <see cref="Grid"/>:
    /// a light gray grid background shows through 1px padding/gaps between white cells, columns are
    /// 2fr,2fr,1fr,1fr, rows are 40px, and each store cell spans its employee rows. Text uses the app's
    /// OpenSans font (synthetic bold, like the platform labels) and the avatar is the app's image, both
    /// loaded from the app package via the default WebView base URL.
    /// </summary>
    private string GenerateHtml()
    {
        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
        html.AppendLine("<style>");
        html.AppendLine($$"""
            @font-face {
                font-family: 'OpenSansApp';
                src: url('{{MauiSkiaExtensions.RegularFontFileName}}');
                font-weight: normal;
            }
            * {
                margin: 0;
                padding: 0;
                box-sizing: border-box;
            }
            body {
                font-family: 'OpenSansApp', sans-serif;
                color: #000;
                background-color: #fff;
                -webkit-text-size-adjust: 100%;
            }
            .grid {
                display: grid;
                grid-template-columns: 2fr 2fr 1fr 1fr;
                grid-auto-rows: {{RowHeight}}px;
                gap: 1px;
                padding: 1px;
                background-color: #d3d3d3;
            }
            .grid > div {
                background-color: #fff;
                display: flex;
                align-items: center;
                min-width: 0;
                overflow: hidden;
            }
            .store {
                justify-content: center;
                text-align: center;
                padding-left: 24px;
                font-size: 14px;
                font-weight: bold;
            }
            .grid > .name {
                padding-left: 12px;
                white-space: nowrap;
                font-size: 13px;
                font-weight: bold;
            }
            .name img {
                width: 24px;
                height: 24px;
                margin-right: 12px;
                flex-shrink: 0;
            }
            .time {
                justify-content: center;
                white-space: nowrap;
                font-size: 13px;
            }
            """);
        html.AppendLine("</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("<div class='grid'>");

        var avatar = $"<img src='{MauiSkiaExtensions.NoPhotoFileName}'>";
        foreach (var schedule in _schedule!)
        {
            var employeeCount = schedule.EmployeeSchedules.Count;
            if (employeeCount == 0)
                continue;

            html.Append("<div class='store' style='grid-row: span ").Append(employeeCount).Append("'>")
                .Append(EscapeHtml(schedule.Store)).AppendLine("</div>");

            foreach (var employee in schedule.EmployeeSchedules)
            {
                html.Append("<div class='name'>").Append(avatar).Append(EscapeHtml(employee.Name)).AppendLine("</div>");
                html.Append("<div class='time'>").Append(EscapeHtml(employee.StartTime)).AppendLine("</div>");
                html.Append("<div class='time'>").Append(EscapeHtml(employee.EndTime)).AppendLine("</div>");
            }
        }

        html.AppendLine("</div>");
        html.AppendLine(WebViewExtensions.RenderReadyScript);
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    private static string EscapeHtml(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }
}

