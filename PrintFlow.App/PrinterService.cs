using System.Drawing.Printing;
using System.Runtime.InteropServices;

namespace PrintFlow;

public sealed record PrinterInfo(string Name, bool IsValid, bool CanDuplex, bool SupportsColor, string StatusText);

public static class PrinterService
{
    public static IReadOnlyList<PrinterInfo> GetPrinters()
    {
        var result = new List<PrinterInfo>();
        foreach (string name in PrinterSettings.InstalledPrinters)
        {
            var settings = new PrinterSettings { PrinterName = name };
            var state = GetSpoolerStatus(name);
            var capability = settings.CanDuplex ? "支持双面" : "仅单面";
            result.Add(new(name, settings.IsValid, settings.CanDuplex, settings.SupportsColor,
                settings.IsValid ? $"{state} · {capability}" : "驱动不可用"));
        }
        return result;
    }

    public static IReadOnlyList<string> GetPaperNames(string printerName)
    {
        var settings = new PrinterSettings { PrinterName = printerName };
        return settings.PaperSizes.Cast<PaperSize>().Select(p => p.PaperName).Distinct().ToArray();
    }

    public static float GetPaperAspectRatio(string printerName, string paperName)
    {
        var size = GetPaperSizeMillimeters(printerName, paperName);
        return Math.Min(size.Width, size.Height) / Math.Max(size.Width, size.Height);
    }

    public static SizeF GetPaperSizeMillimeters(string printerName, string paperName)
    {
        var settings = new PrinterSettings { PrinterName = printerName };
        var paper = settings.PaperSizes.Cast<PaperSize>().FirstOrDefault(p => p.PaperName == paperName);
        if (paper is null || paper.Width <= 0 || paper.Height <= 0) return new SizeF(210, 297);
        const float hundredthsInchToMillimeters = 25.4f / 100f;
        return new SizeF(paper.Width * hundredthsInchToMillimeters, paper.Height * hundredthsInchToMillimeters);
    }

    private static string GetSpoolerStatus(string printerName)
    {
        if (!OpenPrinter(printerName, out var handle, IntPtr.Zero)) return "状态未知";
        try
        {
            GetPrinter(handle, 2, IntPtr.Zero, 0, out var needed);
            if (needed <= 0) return "状态未知";
            var buffer = Marshal.AllocHGlobal(needed);
            try
            {
                if (!GetPrinter(handle, 2, buffer, needed, out _)) return "状态未知";
                var info = Marshal.PtrToStructure<PrinterInfo2>(buffer);
                if ((info.Status & 0x00000080) != 0) return "离线";
                if ((info.Status & 0x00000002) != 0) return "错误";
                if ((info.Status & 0x00000010) != 0) return "缺纸";
                if ((info.Status & 0x00000001) != 0) return "暂停";
                if ((info.Status & 0x00000400) != 0) return "正在打印";
                return "就绪";
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        finally { ClosePrinter(handle); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PrinterInfo2
    {
        public IntPtr ServerName, PrinterName, ShareName, PortName, DriverName, Comment, Location, DevMode, SepFile, PrintProcessor, Datatype, Parameters, SecurityDescriptor;
        public uint Attributes, Priority, DefaultPriority, StartTime, UntilTime, Status, Jobs, AveragePpm;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string printerName, out IntPtr handle, IntPtr defaults);
    [DllImport("winspool.drv", EntryPoint = "GetPrinterW", SetLastError = true)]
    private static extern bool GetPrinter(IntPtr handle, uint level, IntPtr buffer, int size, out int needed);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr handle);
}
