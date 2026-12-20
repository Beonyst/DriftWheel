using System.Diagnostics;
using System.Runtime.InteropServices;
namespace DriftWheel;

internal sealed class Tray : ApplicationContext
{
    readonly NotifyIcon icon = new();
    readonly ContextMenuStrip menu = new();
    readonly string file;
    readonly InputHook hook;
    readonly Control dispatcher = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
    Config config;
    Editor? editor;
    readonly Icon logo;
    [DllImport("user32")] static extern bool DestroyIcon(nint icon);
    static Icon Logo()
    {
        using var b = new Bitmap(64, 64);
        using var g = Graphics.FromImage(b);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.FillEllipse(Brushes.MidnightBlue, 1, 1, 62, 62);
        using var pen = new Pen(Color.Turquoise, 7);
        g.DrawBezier(pen, 10, 42, 35, 42, 24, 20, 54, 20);
        nint handle = b.GetHicon();
        using var shared = Icon.FromHandle(handle);
        var copy = (Icon)shared.Clone();
        DestroyIcon(handle);
        return copy;
    }

    internal Tray(string path, bool smoke, EventWaitHandle settings)
    {
        file = path;
        config = Config.Load(file);
        if (smoke) config.Current.ScrollEnabled = false;
        logo = Logo();
        icon.Icon = logo;
        icon.ContextMenuStrip = menu;
        icon.DoubleClick += (_, _) => Open();
        icon.Visible = true;
        dispatcher.CreateControl();
        hook = new InputHook(config, message => dispatcher.BeginInvoke(() =>
        {
            Trace.WriteLine(message);
            if (smoke) Environment.ExitCode = 1;
            else icon.ShowBalloonTip(2000, "DriftWheel", message, ToolTipIcon.Info);
        }));
        menu.Opening += (_, _) => Populate();
        Populate();
        timer.Tick += (_, _) =>
        {
            if (!smoke && settings.WaitOne(0)) Open();
            icon.Text = hook.Paused ? "DriftWheel · пауза" : "DriftWheel · " + config.Active[..Math.Min(40, config.Active.Length)];
        };
        timer.Start();
        if (smoke)
        {
            var form = new Editor(Config.Load(file), Save);
            form.CreateControl();
            using var bmp = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bmp, form.ClientRectangle);
            form.Dispose();
            int ticks = 0;
            timer.Tick += (_, _) => { if (++ticks == 28) ExitThread(); };
        }
    }

    void Populate()
    {
        while (menu.Items.Count > 0) menu.Items[0].Dispose();
        menu.Items.Add(hook.Paused ? "Включить" : "Пауза", null, (_, _) => hook.Toggle());
        var profiles = new ToolStripMenuItem("Профиль");
        foreach (var name in config.Profiles.Keys)
        {
            var item = new ToolStripMenuItem(name) { Checked = name == config.Active, Enabled = editor == null };
            item.Click += (_, _) => Try(() =>
            {
                var next = Config.Load(file);
                next.Active = name;
                Save(next);
            });
            profiles.DropDownItems.Add(item);
        }
        menu.Items.Add(profiles);
        menu.Items.Add("Настройки…", null, (_, _) => Open());
        menu.Items.Add("Открыть JSON", null, (_, _) => Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }));
        menu.Items.Add("Перечитать JSON", null, (_, _) => Try(() => hook.Apply(config = Config.Load(file)))).Enabled = editor == null;
        menu.Items.Add("Выход", null, (_, _) => ExitThread());
    }

    static void Try(Action action)
    {
        try { action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "DriftWheel"); }
    }
    void Open() => Try(() =>
    {
        if (editor == null)
        {
            editor = new Editor(Config.Load(file), Save);
            editor.FormClosed += (_, _) => editor = null;
            editor.Show();
        }
        editor.Activate();
    });
    void Save(Config next)
    {
        next.Save(file);
        hook.Apply(config = Config.Load(file));
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            hook.Dispose();
            editor?.Dispose();
            dispatcher.Dispose();
            icon.Dispose();
            menu.Dispose();
            logo.Dispose();
        }
        base.Dispose(disposing);
    }
}
