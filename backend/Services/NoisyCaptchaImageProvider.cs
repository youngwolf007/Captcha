using DNTCaptcha.Core;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace CaptchaApi.Services;

public class NoisyCaptchaImageProvider : ICaptchaImageProvider
{
    private readonly CaptchaImageProvider _inner;

    public NoisyCaptchaImageProvider(IRandomNumberProvider randomNumberProvider, IOptions<DNTCaptchaOptions> options)
        => _inner = new CaptchaImageProvider(randomNumberProvider, options);

    public byte[] DrawCaptcha(string text, string foreColor, string backColor, float fontSize, string fontName)
    {
        var imageBytes = _inner.DrawCaptcha(text, foreColor, backColor, fontSize, fontName);
        return AddVisualNoise(imageBytes);
    }

    private static byte[] AddVisualNoise(byte[] imageBytes)
    {
        using var bitmap = SKBitmap.Decode(imageBytes);
        using var canvas = new SKCanvas(bitmap);

        var rng = new Random();
        int w = bitmap.Width;
        int h = bitmap.Height;

        // 2–3 thin lines
        int lineCount = rng.Next(2, 4);
        for (int i = 0; i < lineCount; i++)
        {
            using var paint = new SKPaint
            {
                Color = new SKColor(
                    (byte)rng.Next(100, 180),
                    (byte)rng.Next(100, 180),
                    (byte)rng.Next(100, 180),
                    (byte)rng.Next(50, 80)),    // very faint
                StrokeWidth = 1,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke
            };
            canvas.DrawLine(rng.Next(0, w), rng.Next(0, h), rng.Next(0, w), rng.Next(0, h), paint);
        }

        // 1 arc
        {
            int rx = rng.Next(w / 3, w);
            int ry = rng.Next(h / 3, h);
            var rect = new SKRect(
                rng.Next(-rx / 2, w - rx / 2),
                rng.Next(-ry / 2, h - ry / 2),
                rng.Next(rx / 2, w + rx / 2),
                rng.Next(ry / 2, h + ry / 2));

            using var paint = new SKPaint
            {
                Color = new SKColor(
                    (byte)rng.Next(100, 180),
                    (byte)rng.Next(100, 180),
                    (byte)rng.Next(100, 180),
                    (byte)rng.Next(45, 70)),
                StrokeWidth = 1,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke
            };
            canvas.DrawArc(rect, rng.Next(0, 360), rng.Next(60, 150), false, paint);
        }

        // 10–15 tiny dots
        int dotCount = rng.Next(10, 16);
        for (int i = 0; i < dotCount; i++)
        {
            using var paint = new SKPaint
            {
                Color = new SKColor(
                    (byte)rng.Next(80, 200),
                    (byte)rng.Next(80, 200),
                    (byte)rng.Next(80, 200),
                    (byte)rng.Next(50, 90)),
                Style = SKPaintStyle.Fill
            };
            canvas.DrawCircle(rng.Next(0, w), rng.Next(0, h), 1, paint);
        }

        canvas.Flush();

        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}
