using System.Text;

namespace PrintFlow;

internal static class SelfTestRunner
{
    public static void VerifyOfficeImport(string[] sources)
    {
        if (sources.Length == 0) throw new ArgumentException("No Office fixtures supplied.");
        var temporary = Directory.CreateTempSubdirectory("PrintFlow-Office-Test-");
        try
        {
            var renderer = new DocumentRenderer();
            foreach (var source in sources)
            {
                var pdf = Path.Combine(temporary.FullName, $"{Guid.NewGuid():N}.pdf");
                OfficeConverter.ConvertAsync(Path.GetFullPath(source), pdf).GetAwaiter().GetResult();
                if (renderer.GetPageCount(pdf) != 1) throw new InvalidOperationException($"Unexpected page count: {source}");
                using var page = renderer.Render(pdf, 0, 96);
                var hasInk = Enumerable.Range(0, page.Height / 4).Any(y =>
                    Enumerable.Range(0, page.Width / 4).Any(x => page.GetPixel(x * 4, y * 4).GetBrightness() < 0.6f));
                if (!hasInk) throw new InvalidOperationException($"Blank Office export: {source}");
            }
        }
        finally { temporary.Delete(recursive: true); }
    }

    public static void Run()
    {
        VerifyBatchHandling();
        var tempDirectory = Path.Combine(Path.GetTempPath(), "PrintFlow-SelfTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);
        try
        {
            var pdfPath = Path.Combine(tempDirectory, "test.pdf");
            CreatePdf(pdfPath);
            var renderer = new DocumentRenderer();
            if (renderer.GetPageCount(pdfPath) != 1)
                throw new InvalidOperationException("无法读取测试 PDF 的页数。");
            using var bitmap = renderer.Render(pdfPath, 0, 96);
            if (bitmap.Width < 100 || bitmap.Height < 100)
                throw new InvalidOperationException("测试 PDF 的预览尺寸异常。");
            VerifyOverlays(bitmap, grayscale: false);
            using var printBitmap = renderer.Render(pdfPath, 0, 220, grayscale: true);
            VerifyOverlays(printBitmap, grayscale: true);
        }
        finally
        {
            try { Directory.Delete(tempDirectory, true); } catch { }
        }
    }

    private static void VerifyBatchHandling()
    {
        PrintItem[] items =
        [
            new() { FilePath = "unreadable.jpg" },
            new() { FilePath = "partially-sent.jpg" },
            new() { FilePath = "sent.jpg" },
            new() { FilePath = "remaining.jpg" }
        ];
        using var cancellation = new CancellationTokenSource();
        var logEntries = 0;
        var result = PrintService.RunBatch(items, (item, attempt) =>
        {
            if (item == items[0]) throw new IOException("Unreadable");
            if (item == items[1])
            {
                attempt.MayHaveSubmittedPages = true;
                throw new IOException("Interrupted");
            }
            cancellation.Cancel();
        }, (_, _) => logEntries++, null, cancellation.Token);
        if (result != new PrintBatchResult(1, 1, 1, 1) || logEntries != 3 ||
            !items.Where(item => item.CanRetry).SequenceEqual([items[0]]) ||
            items[3].Status != "就绪")
            throw new InvalidOperationException("批量续打、重试或取消检查失败。");
    }

    private static void VerifyOverlays(Bitmap bitmap, bool grayscale)
    {
        // Samples lie at the centers of the stamp and form appearance rectangles.
        var stamp = bitmap.GetPixel(bitmap.Width * 230 / 595, bitmap.Height * 182 / 842);
        var widget = bitmap.GetPixel(bitmap.Width * 330 / 595, bitmap.Height * 182 / 842);
        if (grayscale ? stamp.G > 180 : stamp.R < 200 || stamp.G > 40)
            throw new InvalidOperationException("PDF 印章批注没有渲染。");
        if (grayscale ? widget.R > 180 : widget.B < 200 || widget.R > 40)
            throw new InvalidOperationException("PDF 表单字段没有渲染。");
    }

    private static void CreatePdf(string path)
    {
        const string content = "BT /F1 24 Tf 72 720 Td (PrintFlow PDF Test) Tj ET";
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [8 0 R] >> >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R /Annots [6 0 R 8 0 R] >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Type /Annot /Subtype /Stamp /Rect [200 640 260 680] /F 4 /AP << /N 7 0 R >> >>",
            Appearance("1 0 0 rg 0 0 60 40 re f"),
            "<< /Type /Annot /Subtype /Widget /FT /Btn /Ff 65536 /T (TestField) /P 3 0 R /Rect [300 640 360 680] /F 4 /AP << /N 9 0 R >> >>",
            Appearance("0 0 1 rg 0 0 60 40 re f")
        ];

        using var stream = File.Create(path);
        void Write(string value) => stream.Write(Encoding.ASCII.GetBytes(value));
        Write("%PDF-1.4\n");
        var offsets = new List<long> { 0 };
        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(stream.Position);
            Write($"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }
        var xref = stream.Position;
        Write($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1)) Write($"{offset:0000000000} 00000 n \n");
        Write($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
    }

    private static string Appearance(string content) =>
        $"<< /Type /XObject /Subtype /Form /BBox [0 0 60 40] /Resources << >> /Length {content.Length} >>\nstream\n{content}\nendstream";
}
