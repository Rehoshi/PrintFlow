using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Diagnostics;

namespace PrintFlow;

public sealed class PrintService(DocumentRenderer renderer, SettingsService settingsService)
{
    public Task<PrintBatchResult> PrintBatchAsync(IReadOnlyList<PrintItem> items, PrintOptions options, IProgress<PrintProgress>? progress, CancellationToken token)
    {
        var snapshot = items.ToArray();
        return Task.Run(() => RunBatch(snapshot, (item, attempt) => PrintOne(item, options, attempt),
            (item, message) => settingsService.Log($"{options.PrinterName}\t{item.FilePath}\t{options.Copies}份\t{options.Duplex}\t{message}"),
            progress, token));
    }

    internal sealed class PrintAttempt
    {
        public bool MayHaveSubmittedPages { get; set; }
        public TimeSpan RenderTime { get; set; }
        public TimeSpan PrintTime { get; set; }
    }

    internal static PrintBatchResult RunBatch(IReadOnlyList<PrintItem> items, Action<PrintItem, PrintAttempt> print,
        Action<PrintItem, string> log, IProgress<PrintProgress>? progress, CancellationToken token)
    {
        int sent = 0, failed = 0, uncertain = 0;
        for (int index = 0; index < items.Count && !token.IsCancellationRequested; index++)
        {
            var item = items[index];
            var attempt = new PrintAttempt();
            progress?.Report(new(index, items.Count, item.FileName, "正在渲染并发送"));
            item.CanRetry = false;
            string? error = null;
            try
            {
                print(item, attempt);
                item.Status = "已发送";
                sent++;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                if (attempt.MayHaveSubmittedPages)
                {
                    item.Status = "待核对";
                    uncertain++;
                }
                else
                {
                    item.Status = "失败";
                    item.CanRetry = true;
                    failed++;
                }
            }
            log(item, $"{item.Status}\t渲染={attempt.RenderTime.TotalMilliseconds:F0} ms\t绘制及提交={(attempt.PrintTime - attempt.RenderTime).TotalMilliseconds:F0} ms\t{error}");
            progress?.Report(new(index + 1, items.Count, item.FileName, item.Status));
        }
        return new(sent, failed, uncertain, items.Count - sent - failed - uncertain);
    }

    private void PrintOne(PrintItem item, PrintOptions options, PrintAttempt attempt)
    {
        if (item.IsOffice && item.ConvertedPdfPath is null)
            throw new InvalidOperationException("Office 文件尚未成功导入，请移除后重新添加。");
        var path = item.RenderPath;
        using var document = new PrintDocument { DocumentName = item.FileName, PrintController = new StandardPrintController() };
        document.PrinterSettings.PrinterName = options.PrinterName;
        if (!document.PrinterSettings.IsValid) throw new InvalidOperationException("所选打印机驱动不可用，请检查连接或重新安装驱动。");
        if (options.Duplex != DuplexMode.Simplex && !document.PrinterSettings.CanDuplex) throw new InvalidOperationException("所选打印机或驱动不支持双面打印。");
        document.PrinterSettings.Copies = (short)Math.Clamp(options.Copies, 1, 99);
        document.PrinterSettings.Collate = true;
        document.PrinterSettings.Duplex = options.Duplex switch
        {
            DuplexMode.LongEdge => Duplex.Vertical,
            DuplexMode.ShortEdge => Duplex.Horizontal,
            _ => Duplex.Simplex
        };
        document.DefaultPageSettings.Margins = new Margins(
            MillimetersToHundredthsInch(options.MarginLeftMm),
            MillimetersToHundredthsInch(options.MarginRightMm),
            MillimetersToHundredthsInch(options.MarginTopMm),
            MillimetersToHundredthsInch(options.MarginBottomMm));
        document.DefaultPageSettings.Color = options.Color == ColorMode.Color;
        if (!string.IsNullOrWhiteSpace(options.PaperName))
        {
            var paper = document.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(p => p.PaperName == options.PaperName);
            if (paper is not null) document.DefaultPageSettings.PaperSize = paper;
        }

        var pages = item.IsPdf ? PageRangeParser.Parse(options.PageRange, renderer.GetPageCount(path)) : [0];
        var cursor = 0;
        Bitmap? currentImage = null;
        var sourceOffset = 0f;

        document.QueryPageSettings += (_, e) =>
        {
            var pageSize = renderer.GetPageSize(path, pages[Math.Min(cursor, pages.Count - 1)]);
            e.PageSettings.Landscape = options.Orientation switch
            {
                PageOrientationMode.Landscape => true,
                PageOrientationMode.Portrait => false,
                _ => pageSize.Width > pageSize.Height
            };
        };

        document.PrintPage += (_, e) =>
        {
            var graphics = e.Graphics ?? throw new InvalidOperationException("打印机驱动没有提供绘图表面。");
            if (currentImage is null)
            {
                var start = Stopwatch.GetTimestamp();
                try { currentImage = renderer.Render(path, pages[cursor], 220, options.Color == ColorMode.Grayscale); }
                finally { attempt.RenderTime += Stopwatch.GetElapsedTime(start); }
            }
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var bounds = e.MarginBounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                throw new InvalidOperationException("页边距超出所选纸张的范围。");

            attempt.MayHaveSubmittedPages = true;
            if (!item.IsPdf && options.ScaleMode == ImageScaleMode.FitWidth)
            {
                var scale = (float)bounds.Width / currentImage.Width;
                var sourceHeight = Math.Min(currentImage.Height - sourceOffset, bounds.Height / scale);
                var destinationHeight = sourceHeight * scale;
                DrawImage(graphics, currentImage, new RectangleF(bounds.Left, bounds.Top, bounds.Width, destinationHeight),
                    new RectangleF(0, sourceOffset, currentImage.Width, sourceHeight), options.Color);
                sourceOffset += sourceHeight;
                if (sourceOffset < currentImage.Height - 0.5f) { e.HasMorePages = true; return; }
                sourceOffset = 0;
            }
            else
            {
                var scaleX = (float)bounds.Width / currentImage.Width;
                var scaleY = (float)bounds.Height / currentImage.Height;
                var scale = options.ScaleMode == ImageScaleMode.Fill ? Math.Max(scaleX, scaleY) : Math.Min(scaleX, scaleY);
                var width = currentImage.Width * scale;
                var height = currentImage.Height * scale;
                var destination = new RectangleF(bounds.Left + (bounds.Width - width) / 2f, bounds.Top + (bounds.Height - height) / 2f, width, height);
                DrawImage(graphics, currentImage, destination, new RectangleF(0, 0, currentImage.Width, currentImage.Height), options.Color);
            }

            currentImage.Dispose();
            currentImage = null;
            cursor++;
            e.HasMorePages = cursor < pages.Count;
        };

        var printStart = Stopwatch.GetTimestamp();
        try { document.Print(); }
        finally
        {
            attempt.PrintTime = Stopwatch.GetElapsedTime(printStart);
            currentImage?.Dispose();
        }
    }

    private static int MillimetersToHundredthsInch(decimal millimeters) =>
        (int)Math.Round(Math.Clamp(millimeters, 0, 50) / 25.4m * 100m, MidpointRounding.AwayFromZero);

    private static void DrawImage(Graphics graphics, Image image, RectangleF destination, RectangleF source, ColorMode color)
    {
        if (color == ColorMode.Color) { graphics.DrawImage(image, destination, source, GraphicsUnit.Pixel); return; }
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix([
            [0.299f, 0.299f, 0.299f, 0, 0], [0.587f, 0.587f, 0.587f, 0, 0],
            [0.114f, 0.114f, 0.114f, 0, 0], [0, 0, 0, 1, 0], [0, 0, 0, 0, 1]
        ]));
        graphics.DrawImage(image, Rectangle.Round(destination), source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
    }
}
