using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace PrintFlow;

public sealed class PreviewCanvas : Control
{
    private Image? _image;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? PreviewImage { get => _image; set { var old = _image; _image = value; old?.Dispose(); Invalidate(); } }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public bool IsPdf { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public ImageScaleMode ScaleMode { get; set; } = ImageScaleMode.Fit;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public PageOrientationMode Orientation { get; set; } = PageOrientationMode.Auto;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public float PaperAspectRatio { get; set; } = 210f / 297f;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public SizeF PaperSizeMillimeters { get; set; } = new(210, 297);
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public decimal MarginLeftMm { get; set; } = 5;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public decimal MarginRightMm { get; set; } = 5;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public decimal MarginTopMm { get; set; } = 5;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public decimal MarginBottomMm { get; set; } = 5;

    public PreviewCanvas() { DoubleBuffered = true; BackColor = Color.FromArgb(229, 233, 240); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var landscape = Orientation == PageOrientationMode.Landscape || (Orientation == PageOrientationMode.Auto && _image is { Width: > 0 } && _image.Width > _image.Height);
        var portraitRatio = PaperAspectRatio is > 0.15f and < 1f ? PaperAspectRatio : 210f / 297f;
        var ratio = landscape ? 1f / portraitRatio : portraitRatio;
        var available = new RectangleF(28, 24, Math.Max(10, ClientSize.Width - 56), Math.Max(10, ClientSize.Height - 48));
        var pageHeight = available.Height;
        var pageWidth = pageHeight * ratio;
        if (pageWidth > available.Width) { pageWidth = available.Width; pageHeight = pageWidth / ratio; }
        var page = new RectangleF((ClientSize.Width - pageWidth) / 2f, (ClientSize.Height - pageHeight) / 2f, pageWidth, pageHeight);
        using var shadow = new SolidBrush(Color.FromArgb(35, 20, 30, 50));
        e.Graphics.FillRectangle(shadow, page.X + 5, page.Y + 6, page.Width, page.Height);
        e.Graphics.FillRectangle(Brushes.White, page);
        e.Graphics.DrawRectangle(Pens.Silver, Rectangle.Round(page));
        if (_image is null) { DrawEmpty(e.Graphics, page); return; }

        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var paperWidth = Math.Max(1f, landscape ? PaperSizeMillimeters.Height : PaperSizeMillimeters.Width);
        var paperHeight = Math.Max(1f, landscape ? PaperSizeMillimeters.Width : PaperSizeMillimeters.Height);
        var content = new RectangleF(
            page.Left + page.Width * (float)MarginLeftMm / paperWidth,
            page.Top + page.Height * (float)MarginTopMm / paperHeight,
            page.Width * Math.Max(0, 1f - ((float)MarginLeftMm + (float)MarginRightMm) / paperWidth),
            page.Height * Math.Max(0, 1f - ((float)MarginTopMm + (float)MarginBottomMm) / paperHeight));
        var scaleX = content.Width / _image.Width;
        var scaleY = content.Height / _image.Height;
        var scale = IsPdf || ScaleMode == ImageScaleMode.Fit ? Math.Min(scaleX, scaleY) :
            ScaleMode == ImageScaleMode.Fill ? Math.Max(scaleX, scaleY) : scaleX;
        var target = new RectangleF(content.X + (content.Width - _image.Width * scale) / 2f, content.Y,
            _image.Width * scale, _image.Height * scale);
        if (ScaleMode != ImageScaleMode.FitWidth) target.Y = content.Y + (content.Height - target.Height) / 2f;
        var state = e.Graphics.Save();
        e.Graphics.SetClip(page);
        e.Graphics.DrawImage(_image, target);
        e.Graphics.Restore(state);
    }

    private static void DrawEmpty(Graphics graphics, RectangleF page)
    {
        const string text = "选择文件后显示打印预览";
        using var font = new Font("Microsoft YaHei UI", 10);
        var size = graphics.MeasureString(text, font);
        graphics.DrawString(text, font, Brushes.Gray, page.X + (page.Width - size.Width) / 2, page.Y + (page.Height - size.Height) / 2);
    }

    protected override void Dispose(bool disposing) { if (disposing) { _image?.Dispose(); _image = null; } base.Dispose(disposing); }
}
