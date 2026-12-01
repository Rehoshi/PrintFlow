using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PrintFlow;

internal static class OfficeConverter
{
    public const string FilePatterns = "*.docx;*.pptx;*.xlsx";

    public static string? GetApplication(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".docx" => "Word",
        ".pptx" => "PowerPoint",
        ".xlsx" => "Excel",
        _ => null
    };

    public static Task ConvertAsync(string source, string destination)
    {
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { Convert(source, destination); result.SetResult(); }
            catch (Exception ex) { result.SetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }

    private static void Convert(string source, string destination)
    {
        var name = GetApplication(source) ?? throw new NotSupportedException();
        var type = Type.GetTypeFromProgID($"{name}.Application");
        if (type is null)
            throw new InvalidOperationException($"请安装桌面版 Microsoft {name}，或先将文件导出为 PDF。");

        // PowerPoint can return an existing application instance.
        bool alreadyRunning = name == "PowerPoint" && IsPowerPointRunning();
        dynamic? app = null;
        dynamic? files = null;
        dynamic? document = null;
        int? previousSecurity = null;
        try
        {
            app = Activator.CreateInstance(type) ?? throw new InvalidOperationException($"无法启动 {name}。");
            previousSecurity = (int)app.AutomationSecurity;
            app.AutomationSecurity = 3; // msoAutomationSecurityForceDisable

            switch (name)
            {
                case "Word":
                    app.DisplayAlerts = 0;
                    files = app.Documents;
                    document = files.Open(source, ConfirmConversions: false, ReadOnly: true,
                        AddToRecentFiles: false, PasswordDocument: "", Visible: false, NoEncodingDialog: true);
                    document.ExportAsFixedFormat(destination, 17); // wdExportFormatPDF
                    break;
                case "PowerPoint":
                    files = app.Presentations;
                    if (alreadyRunning)
                        EnsurePresentationIsClosed(files, source);
                    document = files.Open(source, -1, 0, 0); // ReadOnly, Untitled, WithWindow
                    document.SaveCopyAs(destination, 32); // ppSaveAsPDF
                    break;
                case "Excel":
                    app.DisplayAlerts = false;
                    app.EnableEvents = false;
                    files = app.Workbooks;
                    document = files.Open(source, UpdateLinks: 0, ReadOnly: true, Password: "", AddToMru: false);
                    document.ExportAsFixedFormat(0, destination, IgnorePrintAreas: false); // xlTypePDF
                    break;
            }

            if (!File.Exists(destination) || new FileInfo(destination).Length == 0)
                throw new InvalidOperationException($"{name} 没有生成 PDF。");
        }
        catch (COMException ex)
        {
            throw new InvalidOperationException($"{name} 转换失败。请确认桌面应用已激活，文件可正常打开并导出。{ex.Message}", ex);
        }
        finally
        {
            if (document is not null)
            {
                TryCleanup(() =>
                {
                    if (name == "Word") document.Close(0);
                    else if (name == "Excel") document.Close(false);
                    else document.Close();
                });
                Release(document);
            }
            Release(files);
            if (app is not null)
            {
                if (previousSecurity is int security) TryCleanup(() => app.AutomationSecurity = security);
                if (!alreadyRunning)
                    TryCleanup(() => { if (name == "Word") app.Quit(0); else app.Quit(); });
                Release(app);
            }
        }
    }

    private static bool IsPowerPointRunning()
    {
        var processes = Process.GetProcessesByName("POWERPNT");
        foreach (var process in processes) process.Dispose();
        return processes.Length > 0;
    }

    private static void EnsurePresentationIsClosed(dynamic presentations, string path)
    {
        int count = presentations.Count;
        for (int index = 1; index <= count; index++)
        {
            dynamic presentation = presentations.Item(index);
            try
            {
                if (string.Equals((string)presentation.FullName, path, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("请先关闭 PowerPoint 中已打开的同一文件，再重新导入。");
            }
            finally { Release(presentation); }
        }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
    }

    private static void TryCleanup(Action action)
    {
        try { action(); }
        catch (COMException) { }
    }
}
