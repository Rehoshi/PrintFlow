using PDFtoImage;
using SkiaSharp;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PrintFlow;

public sealed class DocumentRenderer
{
    public int GetPageCount(string path)
    {
        if (!IsPdf(path)) return 1;
        using var stream = File.OpenRead(path);
        return Conversion.GetPageCount(stream, leaveOpen: true);
    }

    public SizeF GetPageSize(string path, int pageIndex)
    {
        if (!IsPdf(path)) { using var image = Image.FromFile(path); return image.Size; }
        using var stream = File.OpenRead(path);
        return Conversion.GetPageSize(stream, pageIndex, leaveOpen: true);
    }

    public Bitmap Render(string path, int pageIndex, int dpi = 120, bool grayscale = false)
    {
        if (!IsPdf(path)) return LoadImage(path);
        // Visible seals can be stored as stamp annotations or as form widgets.
        var options = new RenderOptions
        {
            Dpi = dpi,
            Grayscale = grayscale,
            WithAnnotations = true,
            WithFormFill = true
        };
        using var pdf = File.OpenRead(path);
        using var bitmap = Conversion.ToImage(pdf, pageIndex, leaveOpen: true, options: options);
        using var compatible = new SKBitmap(new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(compatible)) canvas.DrawBitmap(bitmap, 0, 0, SKSamplingOptions.Default, null);
        return CopyToDrawingBitmap(compatible);
    }

    private static Bitmap CopyToDrawingBitmap(SKBitmap source)
    {
        var result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
        var area = new Rectangle(0, 0, result.Width, result.Height);
        var target = result.LockBits(area, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var sourceBytes = new byte[source.RowBytes * source.Height];
            Marshal.Copy(source.GetPixels(), sourceBytes, 0, sourceBytes.Length);
            var bytesPerRow = source.Width * 4;
            for (var row = 0; row < source.Height; row++)
                Marshal.Copy(sourceBytes, row * source.RowBytes, target.Scan0 + row * target.Stride, bytesPerRow);
        }
        finally { result.UnlockBits(target); }
        return result;
    }

    public static Bitmap LoadImage(string path)
    {
        using var source = Image.FromFile(path);
        ApplyExifOrientation(source);
        return new Bitmap(source);
    }

    private static void ApplyExifOrientation(Image image)
    {
        const int orientationId = 0x0112;
        if (!image.PropertyIdList.Contains(orientationId)) return;
        var property = image.GetPropertyItem(orientationId);
        if (property?.Value is not { Length: > 0 }) return;
        var orientation = property.Value[0];
        var flip = orientation switch
        {
            2 => RotateFlipType.RotateNoneFlipX, 3 => RotateFlipType.Rotate180FlipNone,
            4 => RotateFlipType.Rotate180FlipX, 5 => RotateFlipType.Rotate90FlipX,
            6 => RotateFlipType.Rotate90FlipNone, 7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone, _ => RotateFlipType.RotateNoneFlipNone
        };
        if (flip != RotateFlipType.RotateNoneFlipNone) image.RotateFlip(flip);
    }

    private static bool IsPdf(string path) => Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
}
