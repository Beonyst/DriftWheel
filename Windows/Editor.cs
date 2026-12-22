using System.Diagnostics;
namespace DriftWheel;

internal sealed partial class Editor : Form
{
    enum Page { Motion, Profiles, Settings }
    Config draft;
    readonly Action<Config> save;
    readonly Action exit;
    string selected;
    int device;
    Appearance ui;
    Page page;
    Panel body = null!;
    Profile Profile => draft.Profiles[selected];
    string T(string ru, string en) => ui.T(ru, en);
    readonly Font heading, title;

    internal Editor(Config config, Action<Config> save, Action? exit = null)
    {
        draft = config;
        this.save = save;
        this.exit = exit ?? Close;
        selected = config.Active;
        ui = Appearance.From(config);
        AutoScaleMode = AutoScaleMode.None;
        AutoScroll = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10);
        heading = new Font(Font, FontStyle.Bold);
        title = new Font("Segoe UI", 17, FontStyle.Bold);
        StartPosition = FormStartPosition.Manual;
        Location = Screen.FromPoint(Cursor.Position).WorkingArea.Location;
        DpiChanged += (_, _) => BeginInvoke(() => Render(page));
        Render(Page.Motion);
    }

    TControl Put<TControl>(TControl control, int x, int y, int w, int h = 30) where TControl : Control
    {
        control.SetBounds(x, y, w, h);
        body.Controls.Add(control);
        return control;
    }

    Label LabelAt(string text, int x, int y, int w, int h = 26, bool hint = false) =>
        Put(new Label { Text = text, AutoEllipsis = true, UseMnemonic = false, Tag = hint ? "hint" : null }, x, y, w, h);

    Button ActionAt(string text, int x, int y, int w, Action action, string? kind = null, int height = 38)
    {
        var b = Put(new Button { Text = text, Tag = kind, UseMnemonic = false, Cursor = Cursors.Hand }, x, y, w, height);
        b.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "DriftWheel", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        return b;
    }

    ComboBox Choice(int x, int y, int width, string[] options, int index, Action<int> changed)
    {
        var combo = Put(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, x, y, width);
        combo.Items.AddRange(options);
        combo.SelectedIndex = index;
        combo.SelectedIndexChanged += (_, _) => changed(combo.SelectedIndex);
        return combo;
    }

    CheckBox Check(string text, int x, int y, int w, bool initial, Action<bool> change)
    {
        var box = Put(new CheckBox { Text = text, Checked = initial }, x, y, w);
        box.CheckedChanged += (_, _) => change(box.Checked);
        return box;
    }

    bool Confirm(string message) => MessageBox.Show(this, message, "DriftWheel",
        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    void Render(Page target)
    {
        SuspendLayout();
        try
        {
            page = target;
            ui = Appearance.From(draft);
            Text = "DriftWheel   /   " + selected;
            BackColor = ui.Background;
            body?.Dispose();
            body = new Panel { Size = new Size(800, 662), Font = Font };
            LabelAt("DriftWheel", 24, 16, 200, 42).Font = title;
            void Tab(Page id, string name, int x) =>
                ActionAt(name, x, 18, 152, () => Render(id), page == id ? "primary" : null);
            Tab(Page.Motion, T("Прокрутка", "Scrolling"), 300);
            Tab(Page.Profiles, T("Профили", "Profiles"), 462);
            Tab(Page.Settings, T("Настройки", "Settings"), 624);
            switch (page)
            {
                case Page.Motion: MotionPage(); break;
                case Page.Profiles: ProfilesPage(); break;
                case Page.Settings: SettingsPage(); break;
            }
            ActionAt(T("Вернуть к заводским настройкам", "Restore factory settings"), 24, 600, 316, ResetDraft);
            ActionAt(T("Отмена", "Cancel"), 460, 600, 140, Close);
            ActionAt(T("Сохранить", "Save"), 612, 600, 164, () => { save(draft); Close(); }, "primary");
            ui.Style(body);
            var scale = DeviceDpi / 96f;
            body.Scale(new SizeF(scale, scale));
            FitWindow(initial: !IsHandleCreated);
            Controls.Add(body);
            if (IsHandleCreated) ui.Title(this);
        }
        finally { ResumeLayout(true); }
    }

    void FitWindow(bool initial)
    {
        var area = Screen.FromControl(this).WorkingArea;
        var size = SizeFromClientSize(body.Size);
        int gap = LogicalToDeviceUnits(10);
        area.Inflate(-gap, -gap);
        if (size.Height > area.Height)
            size.Width += LogicalToDeviceUnits(20);
        size.Width = Math.Min(size.Width, area.Width);
        size.Height = Math.Min(size.Height, area.Height);
        // Offset the fully scaled window, not WinForms' initial 300 x 300 frame.
        int x = initial ? area.Left + (area.Width - size.Width) / 2 - LogicalToDeviceUnits(80) : Left;
        int y = initial ? area.Top + (area.Height - size.Height) / 2 - LogicalToDeviceUnits(64) : Top;
        Bounds = new Rectangle(Math.Clamp(x, area.Left, area.Right - size.Width),
            Math.Clamp(y, area.Top, area.Bottom - size.Height), size.Width, size.Height);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FitWindow(initial: true);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ui.Title(this);
    }

    void ResetDraft()
    {
        if (!Confirm(T("Сбросить все профили, привязки, исключения, язык, тему и горячую клавишу?\nИзменения применятся после сохранения.",
            "Reset all profiles, app assignments, exceptions, language, theme and shortcut?\nChanges apply when you save."))) return;
        draft = new Config();
        selected = draft.Active;
        device = 0;
        Render(Page.Motion);
    }

    void MotionPage()
    {
        var p = Profile;
        string[] names = draft.Profiles.Keys.ToArray();
        LabelAt(T("Настраиваемый профиль", "Profile to edit"), 24, 73, 255);
        Choice(24, 99, 250, names, Array.IndexOf(names, selected), i =>
        {
            selected = names[i];
            Render(Page.Motion);
        });
        Choice(301, 90, 475, ui.English
            ? ["Mouse · vertical", "Mouse · horizontal", "Touchpad · vertical", "Touchpad · horizontal"]
            : ["Мышь · вертикаль", "Мышь · горизонталь", "Тачпад · вертикаль", "Тачпад · горизонталь"],
            device, i => { device = i; Render(Page.Motion); });
        var graph = Put(new Graph { Style = ui }, 301, 138, 475, 440);
        var m = device switch { 1 => p.Horizontal, 2 => p.Touchpad, 3 => p.TouchpadHorizontal, _ => p.Mouse };
        void UpdateGraph() => graph.Configure(m, device is 1 or 3, device >= 2);
        LabelAt(T("Разгон", "Easing"), 24, 142, 246);
        var curve = Choice(24, 166, 250, ui.English
            ? ["Linear", "Ease out cubic", "Ease out quint", "Spring", "Custom Bézier"]
            : ["Линейная", "Кубическая", "Пятая степень", "Пружина", "Своя кривая Безье"],
            (int)m.Easing, i => { m.Easing = (Curve)i; UpdateGraph(); });
        graph.Custom = () => curve.SelectedIndex = (int)Curve.CustomBezier;
        void Field(string text, int y, double value, decimal min, decimal max, decimal step, Action<double> change)
        {
            LabelAt(text, 24, y, 250);
            var field = Put(new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = 2,
                Increment = step, Value = (decimal)value }, 24, y + 23, 250);
            field.ValueChanged += (_, _) => { change((double)field.Value); UpdateGraph(); };
        }
        Field(T("Время разгона, мс", "Acceleration, ms"), 208, m.AccelTime, 1, 1000, 1, v => m.AccelTime = v);
        Field(T("Затухание τ, мс", "Decay τ, ms"), 270, m.DecelTau, 1, 2000, 1, v => m.DecelTau = v);
        Field(T("Скорость, ед/с", "Speed, units/s"), 332, m.MaxSpeed, 120, 60000, 100, v => m.MaxSpeed = v);
        Field(T("Множитель шага", "Step multiplier"), 394, m.StepMultiplier, .05m, 10, .05m, v => m.StepMultiplier = v);
        Check(T("Shift → горизонталь", "Shift → horizontal"), 24, 459, 255, p.ShiftHorizontal, v => p.ShiftHorizontal = v);
        Check(T("Сглаживание включено", "Smoothing enabled"), 24, 492, 260, p.ScrollEnabled, v => p.ScrollEnabled = v);
        ActionAt(T("Пробный шаг", "Preview step"), 24, 536, 250, graph.Play);
        UpdateGraph();
    }

    void SettingsPage()
    {
        LabelAt(T("Оформление", "Appearance"), 24, 93, 700).Font = heading;
        LabelAt(T("Язык интерфейса", "Language"), 24, 139, 310);
        Choice(24, 168, 350, ["Русский", "English"], ui.English ? 1 : 0,
            i => { draft.Language = i == 0 ? "ru" : "en"; Render(Page.Settings); });
        LabelAt(T("Тема", "Theme"), 414, 139, 310);
        Choice(414, 168, 360, [T("Белая", "Light"), T("Тёмная", "Dark")], ui.Dark ? 1 : 0,
            i => { draft.Theme = i == 0 ? "light" : "dark"; Render(Page.Settings); });
        LabelAt(T("Включение и выключение прокрутки", "Toggle smooth scrolling"), 24, 237, 735).Font = heading;
        LabelAt(T("Щёлкните в поле и нажмите сочетание с Ctrl, Alt или Shift.",
            "Click the field and press a shortcut with Ctrl, Alt or Shift."), 24, 274, 748, 42, true);
        var key = Put(new TextBox { ReadOnly = true, Text = draft.Hotkey,
            AccessibleName = T("Горячая клавиша", "Shortcut") }, 24, 322, 350);
        key.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Tab) return;
            e.SuppressKeyPress = true;
            if (e.Modifiers == Keys.None || e.KeyCode is Keys.Menu or Keys.ControlKey or Keys.ShiftKey) return;
            string proposed = (e.Control ? "Ctrl+" : "") + (e.Alt ? "Alt+" : "") + (e.Shift ? "Shift+" : "") + e.KeyCode;
            if (Hotkey.Parse(proposed) != default) key.Text = draft.Hotkey = proposed;
        };
        ActionAt(T("Вернуть Ctrl+Alt+P", "Restore Ctrl+Alt+P"), 414, 316, 230,
            () => key.Text = draft.Hotkey = new Config().Hotkey);
        LabelAt(T("Удаление приложения", "Uninstall"), 24, 417, 730).Font = heading;
        string? path = Installation.Uninstaller();
        LabelAt(path != null
            ? T("Откроется мастер удаления. Настройки и журнал сохранятся.",
                "The uninstaller will open. Settings and logs will be kept.")
            : T("Установщик этой копии не найден. Для переносной версии закройте DriftWheel и удалите папку программы.",
                "No uninstaller found for this copy. For a portable copy, exit DriftWheel and delete its folder."),
            24, 451, 744, 58, true);
        ActionAt(T("Удалить программу…", "Uninstall DriftWheel…"), 24, 520, 265, () =>
        {
            if (path == null || !Confirm(T("Закрыть DriftWheel без сохранения изменений и запустить мастер удаления?",
                "Exit DriftWheel without saving and start the uninstaller?"))) return;
            if (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }) == null)
                throw new InvalidOperationException(T("Не удалось запустить удаление.", "Could not start the uninstaller."));
            exit();
        }, "danger").Enabled = path != null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { heading.Dispose(); title.Dispose(); }
        base.Dispose(disposing);
    }
}
