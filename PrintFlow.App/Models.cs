using System.Text.Json.Serialization;

namespace PrintFlow;

public enum ImageScaleMode { Fit, Fill, FitWidth }
public enum PageOrientationMode { Auto, Portrait, Landscape }
public enum DuplexMode { Simplex, LongEdge, ShortEdge }
public enum ColorMode { Color, Grayscale }

public sealed class PrintItem
{
    public required string FilePath { get; init; }
    public string FileName => Path.GetFileName(FilePath);
    public string? ConvertedPdfPath { get; set; }
    public string RenderPath => ConvertedPdfPath ?? FilePath;
    public bool IsOffice => OfficeConverter.GetApplication(FilePath) is not null;
    public bool IsPdf => IsOffice || Path.GetExtension(FilePath).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
    public int PageCount { get; set; } = 1;
    public string Status { get; set; } = "就绪";
    public bool CanRetry { get; set; }
    public string Type => OfficeConverter.GetApplication(FilePath) is string app
        ? app == "PowerPoint" ? "PPT" : app
        : IsPdf ? "PDF" : "图片";
}

public sealed class PrintOptions
{
    public string PrinterName { get; set; } = "";
    public int Copies { get; set; } = 1;
    public DuplexMode Duplex { get; set; } = DuplexMode.Simplex;
    public PageOrientationMode Orientation { get; set; } = PageOrientationMode.Auto;
    public ImageScaleMode ScaleMode { get; set; } = ImageScaleMode.Fit;
    public ColorMode Color { get; set; } = ColorMode.Color;
    public string PaperName { get; set; } = "";
    public string PageRange { get; set; } = "全部";
    public decimal MarginLeftMm { get; set; } = 5;
    public decimal MarginRightMm { get; set; } = 5;
    public decimal MarginTopMm { get; set; } = 5;
    public decimal MarginBottomMm { get; set; } = 5;
}

public sealed class AppSettings
{
    public string LastPrinter { get; set; } = "";
    public int Copies { get; set; } = 1;
    [JsonConverter(typeof(JsonStringEnumConverter))] public DuplexMode Duplex { get; set; } = DuplexMode.Simplex;
    [JsonConverter(typeof(JsonStringEnumConverter))] public PageOrientationMode Orientation { get; set; } = PageOrientationMode.Auto;
    [JsonConverter(typeof(JsonStringEnumConverter))] public ImageScaleMode ScaleMode { get; set; } = ImageScaleMode.Fit;
    public decimal MarginLeftMm { get; set; } = 5;
    public decimal MarginRightMm { get; set; } = 5;
    public decimal MarginTopMm { get; set; } = 5;
    public decimal MarginBottomMm { get; set; } = 5;
}

public sealed record PrintProgress(int Completed, int Total, string FileName, string Message);
public sealed record PrintBatchResult(int Sent, int Failed, int Uncertain, int Remaining);
