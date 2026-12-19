using System;
using SkiaSharp;
using System.Runtime.InteropServices;

namespace EmojiFolderIcon.Core;

public static class EmojiColorizer
{
    public static void ColorizeMonochrome(SKPixmap pixmap)
    {
        var pixels = pixmap.GetPixelSpan();
        bool visible = false;
        for (int y = 0; y < pixmap.Height; y++)
        for (int x = 0; x < pixmap.Width; x++)
        {
            int i = y * pixmap.RowBytes + x * 4;
            if (pixels[i + 3] < 16) continue;
            visible = true;
            if (Math.Abs(pixels[i] - pixels[i + 1]) > 3 ||
                Math.Abs(pixels[i + 1] - pixels[i + 2]) > 3)
                return;
        }
        if (!visible) return;

        byte[] colored = pixels.ToArray();
        for (int y = 0; y < pixmap.Height; y++)
        for (int x = 0; x < pixmap.Width; x++)
        {
            int i = y * pixmap.RowBytes + x * 4;
            int alpha = colored[i + 3];
            int brightness = colored[i];
            colored[i] = (byte)((alpha * 80 + brightness * 100) / 255);
            colored[i + 1] = (byte)((alpha * 45 + brightness * 100) / 255);
            colored[i + 2] = (byte)((alpha * 145 + brightness * 100) / 255);
        }
        Marshal.Copy(colored, 0, pixmap.GetPixels(), colored.Length);
    }
}
