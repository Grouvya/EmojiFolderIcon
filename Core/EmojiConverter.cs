using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace EmojiFolderIcon.Core
{
    public enum CustomImageBackground
    {
        Keep,
        White,
        Black
    }

    /// <summary>
    /// Renders a Unicode emoji into a full-color Windows icon file (.ico) or a PNG preview.
    ///
    /// The system text stack (GDI+, Direct2D/DirectWrite, WPF FormattedText) renders
    /// Segoe UI Emoji as monochrome brush-tinted outlines on this OS, even though the
    /// font contains full-color tables (COLR/CPAL/CBDT/EBDT/EBLC). SkiaSharp's own text
    /// engine, with <c>EmbeddedBitmaps</c> enabled, uses the font's color bitmap (CBDT)
    /// glyphs and therefore renders the emoji in true color.
    /// </summary>
    public class EmojiConverter
    {
        private const string EmojiFont = "Segoe UI Emoji";
        private const int MasterSize = 512;
        private const float MasterFontSize = 256f;
        private const float FitRatio = 0.86f; // glyph occupies at most this fraction of each icon size (padding)
        private static readonly int[] IconSizes = { 16, 24, 32, 48, 64, 128, 256 };

        /// <summary>
        /// Renders the emoji in full color and writes a multi-size (16-256) color .ico file.
        /// </summary>
        /// <param name="emoji">The emoji character (e.g., "\U0001F680").</param>
        /// <param name="outputPath">The path where the .ico file should be saved.</param>
        public void ConvertToIcon(string emoji, string outputPath)
        {
            if (string.IsNullOrEmpty(outputPath))
                throw new ArgumentException("Output path is required.", nameof(outputPath));

            using var master = RenderMaster(emoji);
            byte[][] payloads = new byte[IconSizes.Length][];
            for (int i = 0; i < IconSizes.Length; i++)
            {
                int size = IconSizes[i];
                byte[] bgra = master.HasGlyph
                    ? RenderSizeBgraBottomUp(master, size)
                    : new byte[size * size * 4]; // fully transparent entry
                payloads[i] = BuildBmpPayload(size, bgra);
            }

            WriteIco(outputPath, payloads);
            Console.WriteLine($"Converted emoji to {outputPath} ({IconSizes.Length} sizes)");
        }

        /// <summary>
        /// Renders the emoji in full color to a square PNG image (for previews or verification).
        /// </summary>
        /// <param name="emoji">The emoji character (e.g., "\U0001F604").</param>
        /// <param name="outputPath">The path where the .png file should be saved.</param>
        /// <param name="size">The square output size in pixels (default 256).</param>
        public void RenderPng(string emoji, string outputPath, int size = 256)
        {
            if (string.IsNullOrEmpty(outputPath))
                throw new ArgumentException("Output path is required.", nameof(outputPath));
            if (size <= 0)
                size = 256;

            using var master = RenderMaster(emoji);
            using var dst = SKSurface.Create(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
            DrawCentered(dst, master, size);
            dst.Canvas.Flush();

            using var image = dst.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(outputPath, data.ToArray());
            Console.WriteLine($"Rendered emoji to {outputPath} ({size}x{size})");
        }

        /// <summary>
        /// Renders the emoji in full color to a frozen WPF <see cref="System.Windows.Media.Imaging.BitmapSource"/>
        /// (premultiplied BGRA) suitable for binding to an <c>Image.Source</c>. Safe to create on a
        /// background thread and share across UI threads because the result is frozen.
        /// </summary>
        /// <param name="emoji">The emoji character.</param>
        /// <param name="size">The square output size in pixels (default 96). The <c>Image</c> scales it down.</param>
        public System.Windows.Media.Imaging.BitmapSource RenderBitmapSource(string emoji, int size = 96)
        {
            emoji ??= string.Empty;
            if (size <= 0)
                size = 96;

            using var master = RenderMaster(emoji);
            using var dst = SKSurface.Create(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
            DrawCentered(dst, master, size);
            dst.Canvas.Flush();

            return ToBitmapSource(dst);
        }

        private static System.Windows.Media.Imaging.BitmapSource ToBitmapSource(SKSurface dst)
        {
            var pixmap = dst.PeekPixels();
            int w = pixmap.Width;
            int h = pixmap.Height;
            int stride = w * 4;
            var span = pixmap.GetPixelSpan();

            // Skia outputs premultiplied RGBA (top-down). WPF's PremultipliedBgra32 wants
            // premultiplied BGRA — same alpha model, just swap R and B channels.
            byte[] bgra = new byte[h * stride];
            for (int y = 0; y < h; y++)
            {
                int src = y * pixmap.RowBytes;
                int d = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int si = src + x * 4;
                    int di = d + x * 4;
                    bgra[di] = span[si + 2];   // B
                    bgra[di + 1] = span[si + 1]; // G
                    bgra[di + 2] = span[si];     // R
                    bgra[di + 3] = span[si + 3]; // A
                }
            }

            var source = System.Windows.Media.Imaging.BitmapSource.Create(
                w, h, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, bgra, stride);
            source.Freeze();
            return source;
        }

        /// <summary>
        /// Renders the emoji once at high resolution in full color and crops it to its
        /// non-transparent bounding box so each output size can be cleanly centered.
        /// </summary>
        private sealed class MasterRender : IDisposable
        {
            public MasterRender(SKImage image, bool hasGlyph, int minX, int minY, int width, int height)
            {
                Image = image;
                HasGlyph = hasGlyph;
                MinX = minX;
                MinY = minY;
                Width = width;
                Height = height;
            }

            public SKImage Image { get; }
            public bool HasGlyph { get; }
            public int MinX { get; }
            public int MinY { get; }
            public int Width { get; }
            public int Height { get; }

            public void Dispose() => Image.Dispose();
        }

        private static MasterRender RenderMaster(string emoji)
        {
            emoji ??= string.Empty;
            using var masterSurface = SKSurface.Create(MasterSize, MasterSize, SKColorType.Rgba8888, SKAlphaType.Premul);

            // A generous, non-clipping starting position is used; the glyph is re-centered
            // precisely by cropping to its bounds below. If the family falls back to a
            // non-emoji typeface, the glyph simply renders (possibly monochrome) or is empty.
            if (emoji.Length > 0)
            {
                var typeface = SKFontManager.Default.MatchFamily(EmojiFont);
                using var shaper = new SKShaper(typeface);
                using var paint = new SKPaint
                {
                    Typeface = typeface,
                    TextSize = MasterFontSize,
                    IsEmbeddedBitmapText = true,
                    IsAntialias = true,
                    Color = SKColors.Black
                };
                masterSurface.Canvas.DrawShapedText(shaper, emoji, (MasterSize - MasterFontSize) / 2f, (MasterSize * 3) / 4f, paint);
            }
            masterSurface.Canvas.Flush();

            int minX = MasterSize, minY = MasterSize, maxX = -1, maxY = -1;
            var boundsPixmap = masterSurface.PeekPixels();
            var boundsSpan = boundsPixmap.GetPixelSpan();
            int boundsRowBytes = boundsPixmap.RowBytes;
            for (int y = 0; y < MasterSize; y++)
            {
                int srcRow = y * boundsRowBytes;
                for (int x = 0; x < MasterSize; x++)
                {
                    if (boundsSpan[srcRow + x * 4 + 3] > 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            bool hasGlyph = maxX >= minX && maxY >= minY;
            int bw = hasGlyph ? maxX - minX + 1 : 0;
            int bh = hasGlyph ? maxY - minY + 1 : 0;

            return new MasterRender(masterSurface.Snapshot(), hasGlyph, minX, minY, bw, bh);
        }

        /// <summary>
        /// Scales the cropped glyph into a centered, padded <c>size</c>x<size> surface.
        /// </summary>
        private static void DrawCentered(SKSurface dst, MasterRender master, int size)
        {
            if (!master.HasGlyph)
                return;
            float desired = size * FitRatio;
            float scale = desired / Math.Max(master.Width, master.Height);
            float dw = master.Width * scale;
            float dh = master.Height * scale;
            float dx = (size - dw) / 2f;
            float dy = (size - dh) / 2f;

            var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
            dst.Canvas.DrawImage(
                master.Image,
                new SKRect(master.MinX, master.MinY, master.MinX + master.Width, master.MinY + master.Height),
                new SKRect(dx, dy, dx + dw, dy + dh),
                paint);
            dst.Canvas.Flush();
        }

        /// <summary>
        /// Renders a size from the master and returns the pixels as straight-alpha BGRA, bottom-up.
        /// </summary>
        private static byte[] RenderSizeBgraBottomUp(MasterRender master, int size)
        {
            using var dst = SKSurface.Create(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
            DrawCentered(dst, master, size);
            return ExtractBgraBottomUp(dst);
        }

        /// <summary>
        /// Reads a surface's premultiplied RGBA (top-down) pixels and converts them to
        /// straight-alpha BGRA in bottom-up (BMP) row order.
        /// </summary>
        private static byte[] ExtractBgraBottomUp(SKSurface surface)
        {
            var pixmap = surface.PeekPixels();
            int w = pixmap.Width;
            int h = pixmap.Height;
            int rowBytes = pixmap.RowBytes;
            var span = pixmap.GetPixelSpan();

            byte[] bgra = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                int srcRow = y * rowBytes;
                int dstRow = (h - 1 - y) * w * 4; // BMP rows are bottom-up
                for (int x = 0; x < w; x++)
                {
                    int si = srcRow + x * 4;
                    int di = dstRow + x * 4;
                    int r = span[si];
                    int g = span[si + 1];
                    int b = span[si + 2];
                    int a = span[si + 3];
                    if (a == 0)
                        continue; // transparent: leave zeros
                    // Un-premultiply, then store as BGRA (straight alpha).
                    bgra[di] = (byte)Math.Min(255, b * 255 / a);
                    bgra[di + 1] = (byte)Math.Min(255, g * 255 / a);
                    bgra[di + 2] = (byte)Math.Min(255, r * 255 / a);
                    bgra[di + 3] = (byte)a;
                }
            }
            return bgra;
        }

        /// <summary>
        /// Wraps a bottom-up BGRA pixel buffer in a 32bpp icon BMP.
        ///
        /// Per the ICO convention the BITMAPINFOHEADER height is twice the pixel height
        /// (color rows + AND-mask rows) and a 1bpp AND mask follows the color rows. For
        /// 32bpp icons the AND mask is all zeros because the alpha channel supplies
        /// transparency. Omitting this (biHeight = h, no mask) makes some loaders — and
        /// the 256px entry in particular — read the height as half its true value.
        /// </summary>
        private static byte[] BuildBmpPayload(int size, byte[] bgraBottomUp)
        {
            int w = size;
            int h = size;
            int andRowBytes = ((w + 31) / 32) * 4; // AND-mask row (1bpp) padded to a 4-byte boundary
            int pixelBytes = h * (w * 4);
            int andBytes = h * andRowBytes;
            byte[] payload = new byte[40 + pixelBytes + andBytes];
            int o = 0;
            WriteInt32(payload, ref o, 40);                    // biSize
            WriteInt32(payload, ref o, (uint)w);               // biWidth
            WriteInt32(payload, ref o, (uint)(2 * h));         // biHeight (color rows + AND-mask rows)
            WriteInt16(payload, ref o, 1);                     // biPlanes
            WriteInt16(payload, ref o, 32);                    // biBitCount
            WriteInt32(payload, ref o, 0);                     // biCompression (BI_RGB)
            WriteInt32(payload, ref o, (uint)(pixelBytes + andBytes)); // biSizeImage
            WriteInt32(payload, ref o, 0);                     // biXPelsPerMeter
            WriteInt32(payload, ref o, 0);                     // biYPelsPerMeter
            WriteInt32(payload, ref o, 0);                     // biClrUsed
            WriteInt32(payload, ref o, 0);                     // biClrImportant
            // Color data (bottom-up BGRA). The trailing AND-mask bytes are already zero.
            Buffer.BlockCopy(bgraBottomUp, 0, payload, o, bgraBottomUp.Length);
            return payload;
        }

        /// <summary>
        /// Writes an ICO container: ICONDIR header, one directory entry per size, then the
        /// BMP payloads back-to-back. Offsets start at 6 + 16*N.
        /// </summary>
        private static void WriteIco(string outputPath, byte[][] payloads)
        {
            int n = payloads.Length;
            int headerSize = 6 + 16 * n;
            int[] offsets = new int[n];
            int off = headerSize;
            for (int i = 0; i < n; i++)
            {
                offsets[i] = off;
                off += payloads[i].Length;
            }

            using (var stream = new FileStream(outputPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(stream))
            {
                stream.SetLength(0);
                bw.Write((ushort)0);   // reserved
                bw.Write((ushort)1);   // type = 1 (icon)
                bw.Write((ushort)n);   // count
                for (int i = 0; i < n; i++)
                {
                    int size = IconSizes[i];
                    byte w = size >= 256 ? (byte)0 : (byte)size; // 0 means 256
                    byte h = size >= 256 ? (byte)0 : (byte)size;
                    bw.Write(w);
                    bw.Write(h);
                    bw.Write((byte)0);                 // colorCount
                    bw.Write((byte)0);                 // reserved
                    bw.Write((ushort)1);               // planes
                    bw.Write((ushort)32);              // bitCount
                    bw.Write((uint)payloads[i].Length); // bytesInRes
                    bw.Write((uint)offsets[i]);          // imageOffset
                }
                for (int i = 0; i < n; i++)
                    bw.Write(payloads[i]);
            }
            File.SetAttributes(outputPath, File.GetAttributes(outputPath) | FileAttributes.Hidden);
        }

        private static void WriteInt16(byte[] data, ref int offset, ushort value)
        {
            data[offset] = (byte)(value & 0xFF);
            data[offset + 1] = (byte)((value >> 8) & 0xFF);
            offset += 2;
        }

        private static void WriteInt32(byte[] data, ref int offset, uint value)
        {
            data[offset] = (byte)(value & 0xFF);
            data[offset + 1] = (byte)((value >> 8) & 0xFF);
            data[offset + 2] = (byte)((value >> 16) & 0xFF);
            data[offset + 3] = (byte)((value >> 24) & 0xFF);
            offset += 4;
        }

        /// <summary>
        /// Converts a custom image (PNG, JPG, BMP, etc.) to a multi-size Windows icon file (.ico).
        /// </summary>
        /// <param name="imagePath">Path to the input image file.</param>
        /// <param name="outputPath">The path where the .ico file should be saved.</param>
        public void ConvertImageToIcon(string imagePath, string outputPath, CustomImageBackground background = CustomImageBackground.Keep)
        {
            if (string.IsNullOrEmpty(outputPath))
                throw new ArgumentException("Output path is required.", nameof(outputPath));

            using var originalBitmap = LoadCustomImage(imagePath, background);
            byte[][] payloads = new byte[IconSizes.Length][];
            for (int i = 0; i < IconSizes.Length; i++)
            {
                int size = IconSizes[i];
                using var surface = RenderCustomImage(originalBitmap, size, background);
                payloads[i] = BuildBmpPayload(size, ExtractBgraBottomUp(surface));
            }

            WriteIco(outputPath, payloads);
            Console.WriteLine($"Converted image to {outputPath} ({IconSizes.Length} sizes)");
        }

        public System.Windows.Media.Imaging.BitmapSource RenderCustomImagePreview(
            string imagePath, CustomImageBackground background = CustomImageBackground.Keep, int size = 128)
        {
            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size));
            using var image = LoadCustomImage(imagePath, background);
            using var surface = RenderCustomImage(image, size, background);
            return ToBitmapSource(surface);
        }

        private static SKBitmap LoadCustomImage(string imagePath, CustomImageBackground background)
        {
            if (background != CustomImageBackground.Keep && background != CustomImageBackground.White &&
                background != CustomImageBackground.Black)
                throw new ArgumentOutOfRangeException(nameof(background));
            if (!File.Exists(imagePath))
                throw new FileNotFoundException($"Image file not found: {imagePath}");
            using var stream = File.OpenRead(imagePath);
            using var codec = SKCodec.Create(stream)
                ?? throw new InvalidOperationException("Failed to decode image. Ensure it's a valid image format.");
            var bitmap = SKBitmap.Decode(codec)
                ?? throw new InvalidOperationException("Failed to decode image bitmap.");
            try
            {
                if (background != CustomImageBackground.Keep)
                    RemoveEdgeBackground(bitmap, background);
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        private static void RemoveEdgeBackground(SKBitmap bitmap, CustomImageBackground background)
        {
            int width = bitmap.Width;
            int height = bitmap.Height;
            SKColor[] pixels = bitmap.Pixels;
            var visited = new bool[pixels.Length];
            var pending = new Queue<int>();

            void Enqueue(int x, int y)
            {
                int index = y * width + x;
                if (visited[index])
                    return;
                var color = pixels[index];
                bool matches = color.Alpha == 0 || (background == CustomImageBackground.White
                    ? color.Red >= 239 && color.Green >= 239 && color.Blue >= 239
                    : color.Red <= 16 && color.Green <= 16 && color.Blue <= 16);
                if (!matches)
                    return;
                visited[index] = true;
                pending.Enqueue(index);
            }

            for (int x = 0; x < width; x++) { Enqueue(x, 0); Enqueue(x, height - 1); }
            for (int y = 0; y < height; y++) { Enqueue(0, y); Enqueue(width - 1, y); }
            while (pending.Count > 0)
            {
                int index = pending.Dequeue();
                int x = index % width;
                int y = index / width;
                pixels[index] = SKColors.Transparent;
                if (x > 0) Enqueue(x - 1, y);
                if (x + 1 < width) Enqueue(x + 1, y);
                if (y > 0) Enqueue(x, y - 1);
                if (y + 1 < height) Enqueue(x, y + 1);
            }
            bitmap.Pixels = pixels;
        }

        private static SKSurface RenderCustomImage(SKBitmap source, int targetSize, CustomImageBackground background)
        {
            var dst = SKSurface.Create(targetSize, targetSize, SKColorType.Rgba8888, SKAlphaType.Premul);
            float scale = targetSize / (float)Math.Max(source.Width, source.Height);
            float scaledWidth = source.Width * scale;
            float scaledHeight = source.Height * scale;
            float offsetX = (targetSize - scaledWidth) / 2f;
            float offsetY = (targetSize - scaledHeight) / 2f;

            dst.Canvas.Clear(background == CustomImageBackground.Keep ? SKColors.White : SKColors.Transparent);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
            dst.Canvas.DrawBitmap(source, 
                new SKRect(0, 0, source.Width, source.Height),
                new SKRect(offsetX, offsetY, offsetX + scaledWidth, offsetY + scaledHeight),
                paint);
            dst.Canvas.Flush();

            return dst;
        }
    }
}
