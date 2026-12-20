using System.Diagnostics;
namespace DriftWheel;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args is ["--example", var path])
        {
            var c = new Config();
            c.Current.Apps["excel.exe"] = new(true, 1.2, 75, true);
            c.Current.Apps["example.exe"] = new(false);
            c.Save(path);
            return;
        }
        bool smoke = args.Contains("--smoke");
        using var settings = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\DriftWheel.Settings");
        using var mutex = new Mutex(true, "Local\\DriftWheel", out bool first);
        if (!first)
        {
            if (!smoke) settings.Set();
            else Environment.ExitCode = 2;
            return;
        }
        string folder = smoke ? Directory.CreateTempSubdirectory().FullName :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriftWheel");
        try
        {
            Directory.CreateDirectory(folder);
            Trace.Listeners.Add(new TextWriterTraceListener(Path.Combine(folder, "drift.log")));
            Trace.AutoFlush = true;
            if (args.Contains("--settings")) settings.Set();
            using var tray = new Tray(Path.Combine(folder, "config.json"), smoke, settings);
            Application.Run(tray);
        }
        catch (Exception ex)
        {
            Environment.ExitCode = 1;
            Trace.WriteLine(ex);
            if (!smoke) MessageBox.Show(ex.Message, "DriftWheel");
        }
        finally
        {
            Trace.Close();
            if (smoke && Environment.ExitCode == 0)
            {
                File.Delete(Path.Combine(folder, "config.json"));
                File.Delete(Path.Combine(folder, "drift.log"));
                Directory.Delete(folder);
            }
        }
    }
}
