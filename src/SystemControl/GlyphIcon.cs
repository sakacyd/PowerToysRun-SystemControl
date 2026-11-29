using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Community.PowerToys.Run.Plugin.SystemControl;

internal static class GlyphIcon
{
    private const int Size = 24;
    private const int Scale = 2;

    public static ImageSource Create(char glyph, Color color)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var text = new FormattedText(
                glyph.ToString(),
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe Fluent Icons"),
                20,
                new SolidColorBrush(color),
                1.0);

            // Left alignment keeps glyph ink inside the 24px bitmap; Center shifts it left and clips the charging bolt.
            context.DrawText(text, new Point(Size / 2.0 - text.Width / 2.0, 1));
        }

        var pixels = Size * Scale;
        var bitmap = new RenderTargetBitmap(pixels, pixels, 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
