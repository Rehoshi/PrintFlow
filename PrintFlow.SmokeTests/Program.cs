using PrintFlow;
using System.Drawing.Imaging;
using System.Text;

var temp = Path.Combine(Path.GetTempPath(), "PrintFlow-SmokeTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    var imagePath = Path.Combine(temp, "test.jpg");
    using (var image = new Bitmap(600, 1000))
    using (var graphics = Graphics.FromImage(image))
    {
        graphics.Clear(Color.White);
        graphics.DrawRectangle(new Pen(Color.RoyalBlue, 12), 30, 30, 540, 940);
        graphics.DrawString("PrintFlow Image Test", new Font("Arial", 28), Brushes.Black, 90, 450);
        image.Save(imagePath, ImageFormat.Jpeg);
    }

    var pdfPath = Path.Combine(temp, "test.pdf");
    CreatePdf(pdfPath);
    var renderer = new DocumentRenderer();
    if (renderer.GetPageCount(pdfPath) != 1) throw new Exception("PDF page count failed.");
    using var pdfPreview = renderer.Render(pdfPath, 0, 96);
    using var imagePreview = renderer.Render(imagePath, 0, 96);
    if (pdfPreview.Width < 100 || imagePreview.Height != 1000) throw new Exception("Render dimensions invalid.");
    if (!PageRangeParser.Parse("1", 1).SequenceEqual([0])) throw new Exception("Page range parser failed.");
    Console.WriteLine($"PDF render: {pdfPreview.Width}x{pdfPreview.Height}");
    Console.WriteLine($"Image render: {imagePreview.Width}x{imagePreview.Height}");
    Console.WriteLine($"Printers detected: {PrinterService.GetPrinters().Count}");
    Console.WriteLine("PrintFlow smoke tests: PASS");
}
finally
{
    try { Directory.Delete(temp, true); } catch { }
}

static void CreatePdf(string path)
{
    var content = "BT /F1 24 Tf 72 720 Td (PrintFlow PDF Test) Tj ET";
    var objects = new[]
    {
        "<< /Type /Catalog /Pages 2 0 R >>",
        "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
        "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>",
        $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}\nendstream",
        "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
    };
    using var stream = File.Create(path);
    void Write(string value) { var bytes = Encoding.ASCII.GetBytes(value); stream.Write(bytes); }
    Write("%PDF-1.4\n");
    var offsets = new List<long> { 0 };
    for (var i = 0; i < objects.Length; i++) { offsets.Add(stream.Position); Write($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
    var xref = stream.Position;
    Write($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
    foreach (var offset in offsets.Skip(1)) Write($"{offset:0000000000} 00000 n \n");
    Write($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
}
