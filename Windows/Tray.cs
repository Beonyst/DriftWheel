using System.Diagnostics;
namespace DriftWheel;

internal sealed class Tray : ApplicationContext
{
    readonly NotifyIcon icon = new();
    readonly ContextMenuStrip menu = new();
    readonly string file;
    readonly InputHook hook;
    readonly Hotkey shortcut;
    Appearance ui;
    readonly Control dispatcher = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
    Config config;
    Editor? editor;
    readonly Icon logo;
    internal Tray(string path, bool smoke, EventWaitHandle settings)
    {
        file = path;
        config = Config.Load(file);
        ui = Appearance.From(config);
        if (smoke) config.Current.ScrollEnabled = false;
        logo = new Icon(typeof(Tray), "DriftWheel.ico");
        icon.Icon = logo;
        icon.ContextMenuStrip = menu;
        icon.DoubleClick += (_, _) => Open();
        icon.Visible = true;
        dispatcher.CreateControl();
        void Report(string message)
        {
            Trace.WriteLine(message);
            if (smoke) Environment.ExitCode = 1;
            else icon.ShowBalloonTip(2000, "DriftWheel", message, ToolTipIcon.Info);
        }
        hook = new InputHook(config, message => dispatcher.BeginInvoke(() => Report(message)));
        shortcut = new Hotkey(() =>
        {
            hook.Toggle();
            Report(hook.Paused ? ui.T("Пауза", "Paused") : ui.T("Включено", "Enabled"));
        });
        if (!shortcut.Change(config.Hotkey, () => { }))
            Report(ui.T("Горячая клавиша недоступна. Выберите другую в настройках.",
                "Shortcut unavailable. Choose a different one in Settings."));
        menu.Opening += (_, _) => Populate();
        Populate();
        timer.Tick += (_, _) =>
        {
            if (!smoke && settings.WaitOne(0)) Open();
            string current = hook.Effective;
            icon.Text = hook.Paused ? ui.T("DriftWheel · пауза", "DriftWheel · paused") :
                "DriftWheel · " + current[..Math.Min(40, current.Length)];
        };
        timer.Start();
        if (smoke)
        {
            var form = new Editor(Config.Load(file), Save) { Icon = logo };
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
        ui.Menu(menu);
        menu.Items.Add(hook.Paused ? ui.T("Включить", "Enable") : ui.T("Пауза", "Pause"), null, (_, _) => hook.Toggle());
        var profiles = new ToolStripMenuItem(ui.T("Основной профиль", "Default profile"));
        ui.Menu(profiles.DropDown);
        foreach (var name in config.Profiles.Keys.Where(n => config.Profiles[n].TargetExe == null))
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
        menu.Items.Add(ui.T("Настройки…", "Settings…"), null, (_, _) => Open());
        menu.Items.Add(ui.T("Открыть JSON", "Open JSON"), null, (_, _) => Try(() => Process.Start(new ProcessStartInfo(file) { UseShellExecute = true })));
        menu.Items.Add(ui.T("Перечитать JSON", "Reload JSON"), null, (_, _) => Try(() => Apply(Config.Load(file), false))).Enabled = editor == null;
        menu.Items.Add(ui.T("Выход", "Exit"), null, (_, _) => ExitThread());
    }

    static void Try(Action action)
    {
        try { action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "DriftWheel"); }
    }
    void Open() => Try(() =>
    {
        if (editor == null)
        {
            editor = new Editor(Config.Load(file), Save, ExitThread) { Icon = logo };
            editor.FormClosed += (_, _) => editor = null;
            editor.Show();
        }
        editor.Activate();
    });
    void Save(Config next) => Apply(next, true);
    void Apply(Config next, bool persist)
    {
        var style = Appearance.From(next);
        if (!shortcut.Change(next.Hotkey, () => { if (persist) next.Save(file); }))
            throw new InvalidOperationException(style.T("Сочетание занято или недоступно. Выберите другое.",
                "That shortcut is taken or unavailable. Choose another."));
        ui = style;
        hook.Apply(config = next);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            shortcut.Dispose();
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
