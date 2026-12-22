using System.Diagnostics;
namespace DriftWheel;

internal sealed partial class Editor
{
    void ProfilesPage()
    {
        string[] names = draft.Profiles.Keys.ToArray();
        LabelAt(T("Профили", "Profiles"), 24, 83, 370).Font = heading;
        LabelAt(T("Новый профиль для приложения", "New application profile"), 410, 83, 370).Font = heading;
        var list = Put(new ListBox { IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle, ItemHeight = 32, DrawMode = DrawMode.OwnerDrawFixed },
            24, 122, 360, 304);
        list.DrawItem += (_, e) =>
        {
            if (e.Index < 0 || e.Index >= names.Length) return;
            bool chosen = (e.State & DrawItemState.Selected) != 0;
            using var brush = new SolidBrush(chosen ? ui.Accent : ui.Surface);
            e.Graphics.FillRectangle(brush, e.Bounds);
            var rect = e.Bounds;
            rect.Inflate(-9, 0);
            TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), Font, rect,
                chosen ? Color.White : ui.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        foreach (var name in names)
            list.Items.Add(name + (name == draft.Active ? T("   ·   основной", "   ·   default") :
                draft.Profiles[name].TargetExe is string exe ? "   ·   " + exe : ""));
        list.SelectedIndex = Array.IndexOf(names, selected);

        void Move(int step)
        {
            draft.MoveProfile(selected, step);
            Render(Page.Profiles);
        }
        var up = ActionAt(T("↑ Вверх", "↑ Up"), 24, 440, 104, () => Move(-1));
        var down = ActionAt(T("↓ Вниз", "↓ Down"), 136, 440, 104, () => Move(1));
        ActionAt(T("Удалить", "Delete"), 248, 440, 136, () =>
        {
            string note = selected == draft.Active && draft.Profiles.Values.Count(v => v.TargetExe == null) == 1
                ? T("\nБудет создан новый основной профиль.", "\nA fresh default profile will be created.") : "";
            if (!Confirm(T($"Удалить профиль «{selected}»?", $"Delete profile “{selected}”?") + note)) return;
            draft.RemoveProfile(selected);
            selected = draft.Active;
            Render(Page.Profiles);
        }, "danger");
        ActionAt(T("Настроить прокрутку →", "Edit scrolling →"), 24, 491, 360, () => Render(Page.Motion));
        list.DoubleClick += (_, _) => Render(Page.Motion);
        var makeBase = ActionAt(T("Сделать основным", "Set as default"), 24, 542, 360, () =>
        {
            draft.Active = selected;
            Render(Page.Profiles);
        });
        ActionAt(T("Из запущенных процессов…", "Choose running process…"), 410, 122, 366, () =>
        {
            using var picker = new ProcessPicker(ui);
            if (picker.ShowDialog(this) == DialogResult.OK) Add(picker.Executable);
        });
        ActionAt(T("Выбрать EXE-файл…", "Browse for an EXE…"), 410, 171, 366, () =>
        {
            using var dialog = new OpenFileDialog { Filter = "Windows (*.exe)|*.exe", CheckFileExists = true, RestoreDirectory = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) Add(Path.GetFileName(dialog.FileName));
        });
        void Add(string exe)
        {
            var existing = draft.ProfileFor(exe);
            if (existing != draft.Active)
            {
                selected = existing;
                Render(Page.Profiles);
                MessageBox.Show(this, T("Этот EXE уже привязан. Выбран его профиль.", "This EXE is already assigned. Its profile is selected."), "DriftWheel");
                return;
            }
            selected = draft.AddApplication(exe, selected);
            Render(Page.Profiles);
        }
        LabelAt(T("Настройки прокрутки копируются из выбранного профиля. Привязка по имени EXE действует, пока окно активно.",
            "A new profile copies the selected scrolling settings. It is used when a window with that EXE name is active."),
            410, 224, 366, 90, true);
        var target = LabelAt("", 410, 326, 366, 54);
        target.Font = heading;
        var games = Check(T("Разрешить в играх и на весь экран", "Allow in games and full screen"),
            410, 385, 366, false, value => Profile.AllowInGames = value);
        var detail = LabelAt("", 410, 424, 366, 151, true);
        void RefreshSelection()
        {
            if (list.SelectedIndex < 0) return;
            selected = names[list.SelectedIndex];
            Text = "DriftWheel   /   " + selected;
            up.Enabled = list.SelectedIndex > 0;
            down.Enabled = list.SelectedIndex < names.Length - 1;
            var exe = Profile.TargetExe;
            makeBase.Enabled = exe == null && selected != draft.Active;
            games.Visible = exe != null;
            games.Checked = Profile.AllowInGames;
            target.Text = exe ?? T("Общий профиль", "General profile");
            detail.Text = exe == null
                ? T("Основной профиль действует для всех приложений без привязки. Выбрать его можно и в меню трея.",
                    "The default profile is used for all unassigned apps. You can also choose it from the tray.")
                : draft.GamesBlacklist.Contains(exe, StringComparer.OrdinalIgnoreCase)
                ? T("Приложение в games_blacklist. Сглаживание отключено независимо от профиля.",
                    "This app is in games_blacklist. Smoothing is disabled regardless of this profile.")
                : T("Флажок разрешает этому EXE обходить автоматическое отключение в играх. Для обычных приложений он не нужен.",
                    "This option overrides automatic game and full-screen detection for this EXE only. Leave it off for ordinary apps.");
        }
        list.SelectedIndexChanged += (_, _) => RefreshSelection();
        RefreshSelection();
    }
}

internal sealed class ProcessPicker : Form
{
    readonly ListBox names = new() { IntegralHeight = false, HorizontalScrollbar = true };
    internal string Executable => (string)names.SelectedItem!;

    internal ProcessPicker(Appearance ui)
    {
        Text = ui.T("Выбор процесса", "Choose process");
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(460, 466);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        var filter = new TextBox { PlaceholderText = ui.T("Поиск по имени EXE", "Filter by EXE name") };
        var ok = new Button { Text = ui.T("Выбрать", "Choose"), Tag = "primary", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = ui.T("Отмена", "Cancel"), DialogResult = DialogResult.Cancel };
        filter.SetBounds(18, 18, 424, 30);
        names.SetBounds(18, 60, 424, 333);
        cancel.SetBounds(162, 410, 132, 38);
        ok.SetBounds(310, 410, 132, 38);
        Controls.AddRange([filter, names, cancel, ok]);
        AcceptButton = ok;
        CancelButton = cancel;
        var all = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try { if (p.Id > 4) all.Add(p.ProcessName + ".exe"); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
        }
        void RefreshList()
        {
            names.BeginUpdate();
            names.Items.Clear();
            names.Items.AddRange(all.Where(x => x.Contains(filter.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray());
            if (names.Items.Count > 0) names.SelectedIndex = 0;
            ok.Enabled = names.SelectedIndex >= 0;
            names.EndUpdate();
        }
        names.DoubleClick += (_, _) => { if (ok.Enabled) ok.PerformClick(); };
        filter.TextChanged += (_, _) => RefreshList();
        RefreshList();
        ui.Style(this);
        Shown += (_, _) => ui.Title(this);
    }
}
