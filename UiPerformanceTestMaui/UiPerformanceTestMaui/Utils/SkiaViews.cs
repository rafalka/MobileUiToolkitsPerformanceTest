#nullable enable

using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace UiPerformanceTestMaui.Utils;

/// <summary>
/// SkiaSharp canvas view that renders a single line of text inside a MAUI layout cell.
/// </summary>
public class SkiaTextView : SKCanvasView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(SkiaTextView),
        string.Empty,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(
        nameof(FontSize),
        typeof(float),
        typeof(SkiaTextView),
        13f,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty IsBoldProperty = BindableProperty.Create(
        nameof(IsBold),
        typeof(bool),
        typeof(SkiaTextView),
        false,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor),
        typeof(Color),
        typeof(SkiaTextView),
        Colors.Black,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty BackgroundColorProperty = BindableProperty.Create(
        nameof(BackgroundColor),
        typeof(Color),
        typeof(SkiaTextView),
        Colors.Transparent,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty PaddingProperty = BindableProperty.Create(
        nameof(Padding),
        typeof(Thickness),
        typeof(SkiaTextView),
        default(Thickness),
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty HorizontalTextAlignmentProperty = BindableProperty.Create(
        nameof(HorizontalTextAlignment),
        typeof(TextAlignment),
        typeof(SkiaTextView),
        TextAlignment.Start,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty VerticalTextAlignmentProperty = BindableProperty.Create(
        nameof(VerticalTextAlignment),
        typeof(TextAlignment),
        typeof(SkiaTextView),
        TextAlignment.Center,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty ClipTextProperty = BindableProperty.Create(
        nameof(ClipText),
        typeof(bool),
        typeof(SkiaTextView),
        false,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty WrapTextProperty = BindableProperty.Create(
        nameof(WrapText),
        typeof(bool),
        typeof(SkiaTextView),
        false,
        propertyChanged: OnVisualPropertyChanged);

    /// <summary>
    /// When <see langword="true"/>, text wraps at spaces to the view width (like a wrapping <see cref="Label"/>).
    /// </summary>
    public bool WrapText
    {
        get => (bool)GetValue(WrapTextProperty);
        set => SetValue(WrapTextProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public float FontSize
    {
        get => (float)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public bool IsBold
    {
        get => (bool)GetValue(IsBoldProperty);
        set => SetValue(IsBoldProperty, value);
    }

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public new Color BackgroundColor
    {
        get => (Color)GetValue(BackgroundColorProperty);
        set => SetValue(BackgroundColorProperty, value);
    }

    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public TextAlignment HorizontalTextAlignment
    {
        get => (TextAlignment)GetValue(HorizontalTextAlignmentProperty);
        set => SetValue(HorizontalTextAlignmentProperty, value);
    }

    public TextAlignment VerticalTextAlignment
    {
        get => (TextAlignment)GetValue(VerticalTextAlignmentProperty);
        set => SetValue(VerticalTextAlignmentProperty, value);
    }

    /// <summary>
    /// When <see langword="true"/>, text is clipped to the view bounds instead of overflowing.
    /// </summary>
    public bool ClipText
    {
        get => (bool)GetValue(ClipTextProperty);
        set => SetValue(ClipTextProperty, value);
    }

    public SkiaTextView()
    {
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        SizeChanged += (_, _) => InvalidateSurface();
    }

    private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (SkiaTextView)bindable;
        view.InvalidateMeasure();
        view.InvalidateSurface();
    }

    /// <summary>
    /// Reports the text size (plus padding) like a <see cref="Label"/>, so the view gets a non-zero
    /// size in auto-sized containers such as <see cref="HorizontalStackLayout"/>.
    /// </summary>
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        using var font = MauiSkiaExtensions.CreateLabelFont(FontSize, IsBold);
        var horizontalPadding = Padding.Left + Padding.Right;
        var text = Text ?? string.Empty;
        var lines = WrapText && !double.IsInfinity(widthConstraint)
            ? SkiaTextBlock.Wrap(text, font, (float)(widthConstraint - horizontalPadding))
            : [text];
        var textWidth = lines.Max(line => SkiaTextBlock.MeasureAdvance(line, font));
        var width = WidthRequest >= 0 ? WidthRequest : textWidth + horizontalPadding;
        var height = HeightRequest >= 0
            ? HeightRequest
            : SkiaTextBlock.BlockHeight(font, lines.Count) + Padding.Top + Padding.Bottom;
        return new Size(Math.Min(width, widthConstraint), Math.Min(height, heightConstraint));
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var info = e.Info;
        var scale = SkiaViewHelpers.GetDrawingScale(info, Width);
        var logicalWidth = SkiaViewHelpers.GetLogicalWidth(info, scale, Width);
        var logicalHeight = SkiaViewHelpers.GetLogicalHeight(info, scale, Height);

        canvas.Clear(SKColors.Transparent);

        canvas.Save();
        try
        {
            canvas.Scale(scale);

            if (BackgroundColor != Colors.Transparent)
            {
                using var backgroundPaint = new SKPaint { Color = SkiaViewHelpers.ToSkColor(BackgroundColor) };
                canvas.DrawRect(0, 0, logicalWidth, logicalHeight, backgroundPaint);
            }

            if (string.IsNullOrEmpty(Text))
            {
                return;
            }

            var contentRect = new SKRect(
                (float)Padding.Left,
                (float)Padding.Top,
                logicalWidth - (float)Padding.Right,
                logicalHeight - (float)Padding.Bottom);

            if (contentRect.Width <= 0 || contentRect.Height <= 0)
            {
                return;
            }

            using var font = MauiSkiaExtensions.CreateLabelFont(FontSize, IsBold);
            using var paint = new SKPaint
            {
                IsAntialias = true,
                Color = SkiaViewHelpers.ToSkColor(TextColor)
            };

            if (ClipText)
            {
                canvas.Save();
                canvas.ClipRect(contentRect);
            }

            SkiaTextBlock.Draw(canvas, Text, contentRect, font, paint,
                HorizontalTextAlignment, VerticalTextAlignment, WrapText);

            if (ClipText)
            {
                canvas.Restore();
            }
        }
        finally
        {
            canvas.Restore();
        }
    }
}

/// <summary>
/// SkiaSharp canvas view that renders a platform image inside a MAUI layout cell.
/// </summary>
public class SkiaImageView : SKCanvasView
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source),
        typeof(string),
        typeof(SkiaImageView),
        MauiSkiaExtensions.NoPhotoFileName,
        propertyChanged: OnVisualPropertyChanged);

    public string Source
    {
        get => (string)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public SkiaImageView()
    {
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        SizeChanged += (_, _) => InvalidateSurface();
    }

    private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SkiaImageView)bindable).InvalidateSurface();

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var info = e.Info;
        var scale = SkiaViewHelpers.GetDrawingScale(info, Width);
        var logicalWidth = SkiaViewHelpers.GetLogicalWidth(info, scale, Width);
        var logicalHeight = SkiaViewHelpers.GetLogicalHeight(info, scale, Height);

        canvas.Clear(SKColors.Transparent);

        canvas.Save();
        try
        {
            canvas.Scale(scale);

            var bitmap = MauiSkiaExtensions.GetOrLoadPlatformImageBitmap(Source);
            if (bitmap is not null)
            {
                canvas.DrawBitmap(bitmap, new SKRect(0, 0, logicalWidth, logicalHeight), SKSamplingOptions.Default);
                return;
            }

            using var paint = new SKPaint
            {
                Color = SKColor.Parse("#9A9EAD"),
                IsAntialias = true,
                Style = SKPaintStyle.Fill
            };
            canvas.DrawCircle(logicalWidth / 2f, logicalHeight / 2f, Math.Min(logicalWidth, logicalHeight) / 2f, paint);
        }
        finally
        {
            canvas.Restore();
        }
    }
}

internal static class SkiaViewHelpers
{
    internal static float GetDrawingScale(SKImageInfo info, double viewWidth)
    {
        if (viewWidth > 0 && info.Width > 0)
        {
            return info.Width / (float)viewWidth;
        }

        var density = (float)DeviceDisplay.MainDisplayInfo.Density;
        return density > 0 ? density : 1f;
    }

    internal static float GetLogicalWidth(SKImageInfo info, float scale, double viewWidth) =>
        viewWidth > 0 ? (float)viewWidth : info.Width / scale;

    internal static float GetLogicalHeight(SKImageInfo info, float scale, double viewHeight) =>
        viewHeight > 0 ? (float)viewHeight : info.Height / scale;

    internal static SKColor ToSkColor(Color color) =>
        new(
            (byte)(color.Red * 255),
            (byte)(color.Green * 255),
            (byte)(color.Blue * 255),
            (byte)(color.Alpha * 255));
}

/// <summary>
/// Lays out and draws text the way an Android <c>TextView</c> (MAUI <see cref="Label"/>) does:
/// word wrapping, per-line horizontal alignment, and vertical centering of the line block whose
/// first/last lines include the font's top/bottom padding (<c>includeFontPadding</c>).
/// </summary>
internal static class SkiaTextBlock
{
    /// <summary>Splits <paramref name="text"/> into lines that fit <paramref name="maxWidth"/>, breaking at spaces.</summary>
    public static IReadOnlyList<string> Wrap(string text, SKFont font, float maxWidth)
    {
        if (maxWidth <= 0 || MeasureAdvance(text, font) <= maxWidth)
            return [text];

        var lines = new List<string>();
        var words = text.Split(' ');
        var current = string.Empty;
        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && MeasureAdvance(candidate, font) > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
            lines.Add(current);
        return lines;
    }

    /// <summary>
    /// Text advance width. Synthetic bold does not change advances on Android, while Skia's measure of an
    /// emboldened font includes the extra stroke, so the measure uses the regular outline.
    /// </summary>
    public static float MeasureAdvance(string text, SKFont font)
    {
        if (!font.Embolden)
            return font.MeasureText(text);

        font.Embolden = false;
        try
        {
            return font.MeasureText(text);
        }
        finally
        {
            font.Embolden = true;
        }
    }

    /// <summary>Height of <paramref name="lineCount"/> lines laid out like an Android <c>StaticLayout</c>.</summary>
    public static float BlockHeight(SKFont font, int lineCount)
    {
        var m = font.Metrics;
        return m.Bottom - m.Top + (lineCount - 1) * (m.Descent - m.Ascent);
    }

    /// <summary>
    /// Draws <paramref name="text"/> inside <paramref name="rect"/>; wraps when <paramref name="wrap"/> is set,
    /// otherwise draws one line (callers clip when it must not overflow).
    /// </summary>
    public static void Draw(SKCanvas canvas, string text, SKRect rect, SKFont font, SKPaint paint,
        TextAlignment horizontal, TextAlignment vertical, bool wrap)
    {
        var lines = wrap ? Wrap(text, font, rect.Width) : [text];
        var m = font.Metrics;
        var blockHeight = BlockHeight(font, lines.Count);
        var top = vertical switch
        {
            TextAlignment.Start => rect.Top,
            TextAlignment.End => rect.Bottom - blockHeight,
            _ => rect.MidY - blockHeight / 2f,
        };

        var baseline = top - m.Top;
        var lineStep = m.Descent - m.Ascent;
        foreach (var line in lines)
        {
            var (x, align) = horizontal switch
            {
                TextAlignment.Center => (rect.MidX, SKTextAlign.Center),
                TextAlignment.End => (rect.Right, SKTextAlign.Right),
                _ => (rect.Left, SKTextAlign.Left),
            };
            canvas.DrawText(line, x, baseline, align, font, paint);
            baseline += lineStep;
        }
    }
}
