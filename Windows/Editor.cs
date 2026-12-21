namespace DriftWheel;

internal sealed class Editor : Form
{
    readonly ComboBox device = new(), curve = new();
    readonly NumericUpDown[] fields = new NumericUpDown[4];
    readonly Graph graph = new();
    Profile profile;
    bool binding;
    Motion Current => device.SelectedIndex switch
    {
        1 => profile.Horizontal,
        2 => profile.Touchpad,
        3 => profile.TouchpadHorizontal,
        _ => profile.Mouse
    };

    internal Editor(Config config, Action<Config> save)
    {
        profile = config.Current;
        Text = "DriftWheel   /   " + config.Active;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(780, 604);
        AutoScroll = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(244, 247, 251);
        ForeColor = Color.FromArgb(24, 38, 64);
        Font = new Font("Segoe UI", 10);
        StartPosition = FormStartPosition.CenterScreen;
        void Put(Control c, int x, int y, int w, int h = 30)
        {
            c.SetBounds(x, y, w, h);
            Controls.Add(c);
        }
        Put(new Label { Text = "DriftWheel", Font = new Font("Segoe UI", 18, FontStyle.Bold) }, 24, 16, 230, 44);
        device.DropDownStyle = curve.DropDownStyle = ComboBoxStyle.DropDownList;
        device.Items.AddRange(["Мышь · вертикаль", "Мышь · горизонталь", "Тачпад · вертикаль", "Тачпад · горизонталь"]);
        curve.Items.AddRange(["Линейная", "Кубическая", "Пятая степень", "Пружина", "Своя кривая Безье"]);
        Put(device, 280, 24, 475);
        Put(graph, 280, 75, 475, 440);
        Put(new Label { Text = "Разгон" }, 24, 74, 230, 22);
        Put(curve, 24, 98, 230);
        string[] labels = ["Время разгона, мс", "Затухание τ, мс", "Скорость, ед/с", "Множитель шага"];
        decimal[] min = [1, 1, 120, .05m], max = [1000, 2000, 60000, 10];
        for (int i = 0; i < 4; i++)
        {
            Put(new Label { Text = labels[i] }, 24, 145 + i * 64, 235, 23);
            var field = fields[i] = new NumericUpDown
            {
                Minimum = min[i],
                Maximum = max[i],
                DecimalPlaces = 2,
                Increment = i == 3 ? .05m : i == 2 ? 100 : 1
            };
            Put(field, 24, 169 + i * 64, 230);
            field.ValueChanged += (_, _) => Changed();
        }
        var shift = new CheckBox { Text = "Shift → горизонталь", Checked = profile.ShiftHorizontal };
        Put(shift, 24, 409, 230);
        shift.CheckedChanged += (_, _) => profile.ShiftHorizontal = shift.Checked;
        var preview = new Button { Text = "Пробный шаг" };
        Put(preview, 360, 538, 180, 42);
        preview.Click += (_, _) => graph.Play();
        var apply = new Button { Text = "Сохранить", BackColor = Color.FromArgb(31, 83, 187), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        Put(apply, 575, 538, 180, 42);
        apply.Click += (_, _) =>
        {
            try { save(config); Close(); } catch (Exception ex) { MessageBox.Show(ex.Message); }
        };
        void LoadMotion()
        {
            binding = true;
            var m = Current;
            double[] values = [m.AccelTime, m.DecelTau, m.MaxSpeed, m.StepMultiplier];
            for (int i = 0; i < 4; i++) fields[i].Value = (decimal)values[i];
            curve.SelectedIndex = (int)m.Easing;
            ConfigurePreview();
            binding = false;
        }
        var reset = new Button { Text = "Вернуть к заводским настройкам" };
        Put(reset, 24, 538, 314, 42);
        reset.Click += (_, _) =>
        {
            if (MessageBox.Show(this,
                "Сбросить все профили, исключения и горячую клавишу?\n\n" +
                "Изменения вступят в силу после нажатия «Сохранить». Чтобы отменить сброс, закройте окно без сохранения.",
                "Заводские настройки", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            config = new Config();
            profile = config.Current;
            Text = "DriftWheel   /   " + config.Active;
            shift.Checked = profile.ShiftHorizontal;
            LoadMotion();
        };
        device.SelectedIndexChanged += (_, _) => LoadMotion();
        graph.Custom = () => curve.SelectedIndex = (int)Curve.CustomBezier;
        curve.SelectedIndexChanged += (_, _) => Changed();
        device.SelectedIndex = 0;
    }

    void ConfigurePreview() =>
        graph.Configure(Current, device.SelectedIndex is 1 or 3, device.SelectedIndex >= 2);

    void Changed()
    {
        if (binding) return;
        var m = Current;
        m.AccelTime = (double)fields[0].Value;
        m.DecelTau = (double)fields[1].Value;
        m.MaxSpeed = (double)fields[2].Value;
        m.StepMultiplier = (double)fields[3].Value;
        m.Easing = (Curve)curve.SelectedIndex;
        ConfigurePreview();
    }
}
