namespace PrintFlow;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length >= 1 && args[0] is "--self-test" or "--office-self-test")
        {
            try
            {
                if (args[0] == "--office-self-test") SelfTestRunner.VerifyOfficeImport(args[1..]);
                else SelfTestRunner.Run();
                return 0;
            }
            catch (Exception exception)
            {
                try
                {
                    File.WriteAllText(
                        Path.Combine(AppContext.BaseDirectory, "PrintFlow-self-test-error.txt"),
                        exception.ToString());
                }
                catch { }
                return 1;
            }
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Classic);
        if (args.Length >= 2 && args[0].Equals("--screenshot", StringComparison.OrdinalIgnoreCase))
        {
            using var form = new MainForm();
            form.Show();
            Application.DoEvents();
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            bitmap.Save(Path.GetFullPath(args[1]));
            form.Close();
            return 0;
        }
        Application.Run(new MainForm());
        return 0;
    }
}
