using System.Drawing.Drawing2D;
using System.Diagnostics;
namespace DriftWheel;

internal sealed class Graph : Control
{
    internal Appearance Style { get; set; } = new(false, false);
    Motion motion = new();
    internal Motion Motion => motion;
    internal Action Custom = () => { };
    readonly WheelOutput wheel = new();
    readonly Stopwatch elapsed = new();
    readonly System.Windows.Forms.Timer clock = new() { Interval = 16 };
    int drag, offset, simulated;
    bool horizontal, touchpad;
    static readonly string[] Items = ["Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
        "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"];
    static readonly string[] Months = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.MonthNames;
    static readonly Brush[] Colors = [Brushes.RoyalBlue, Brushes.Teal, Brushes.DarkOrange, Brushes.MediumSlateBlue];
    float S => Width / 475f;
    static PointF Pt(double x, double y) => new(25 + 425 * (float)x, 147 - 99 * (float)y);
    PointF A => Pt(Motion.X1, Motion.Y1);
    PointF B => Pt(Motion.X2, Motion.Y2);

    internal Graph()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        clock.Tick += (_, _) =>
        {
            var now = elapsed.ElapsedMilliseconds;
            while (simulated + 3 <= now && wheel.Busy)
            {
                offset += wheel.Tick(3);
                simulated += 3;
            }
            if (!wheel.Busy) clock.Stop();
            Invalidate();
        };
    }

    internal void Configure(Motion value, bool horizontal, bool touchpad)
    {
        clock.Stop();
        wheel.Reset();
        offset = simulated = 0;
        motion = value;
        this.horizontal = horizontal;
        this.touchpad = touchpad;
        Invalidate();
    }

    internal void Play()
    {
        wheel.Reset();
        wheel.Push(120, Motion, touchpad);
        simulated = 0;
        elapsed.Restart();
        clock.Start();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.ScaleTransform(S, S);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
        using var blue = new Pen(Style.Dark ? Color.CornflowerBlue : Color.RoyalBlue, 3);
        using var green = new Pen(Style.Dark ? Color.Turquoise : Color.Teal, 3);
        using var ink = new SolidBrush(Style.Ink);
        using var grid = new Pen(Style.Border);
        g.DrawString(Style.T("Разгон   ·   тяните точки для настройки Безье", "Acceleration   ·   drag the points to edit the Bézier curve"), font, ink, 20, 12);
        for (int i = 0; i <= 4; i++) g.DrawLine(grid, Pt(0, i / 4d), Pt(1, i / 4d));
        g.DrawLine(Pens.SlateGray, Pt(0, 0), A);
        g.DrawLine(Pens.SlateGray, Pt(1, 1), B);
        g.DrawLines(blue, Enumerable.Range(0, 201).Select(i => Pt(i / 200d, ScrollEngine.Ease(Motion, i / 200d))).ToArray());
        foreach (var p in new[] { A, B }) g.FillEllipse(Brushes.DarkOrange, p.X - 6, p.Y - 6, 12, 12);
        var demo = new ScrollEngine();
        demo.Push(120, Motion);
        double span = Motion.AccelTime + 4 * Motion.DecelTau;
        double peak = Math.Min(Motion.MaxSpeed, demo.PreviewSpeed(Motion.AccelTime));
        g.DrawString($"v(t)   ·   {peak:F0} {Style.T("ед/с", "units/s")}   ·   0–{span:F0} {Style.T("мс", "ms")}", font, ink, 20, 168);
        g.DrawLine(grid, 25, 275, 450, 275);
        g.DrawLines(green, Enumerable.Range(0, 426).Select(i =>
            new PointF(25 + i, 275 - 70 * (float)(Math.Min(Motion.MaxSpeed, demo.PreviewSpeed(span * i / 425)) / peak))).ToArray());
        if (clock.Enabled && simulated <= span)
        {
            float x = 25 + 425 * (float)(simulated / span);
            float y = 275 - 70 * (float)(Math.Min(Motion.MaxSpeed, demo.PreviewSpeed(simulated)) / peak);
            g.DrawLine(Pens.DarkOrange, x, 201, x, 275);
            g.FillEllipse(Brushes.DarkOrange, x - 5, y - 5, 10, 10);
        }
        DrawPreview(g, font);
    }

    void DrawPreview(Graphics g, Font font)
    {
        using var ink = new SolidBrush(Style.Ink);
        using var fill = new SolidBrush(Style.Surface);
        using var background = new SolidBrush(Style.Background);
        g.DrawString(horizontal ? Style.T("Прокрутка вправо →", "Scroll right →") : Style.T("Прокрутка вниз ↓", "Scroll down ↓"), font, ink, 20, 286);
        var viewport = new Rectangle(25, 312, 425, 114);
        g.SetClip(viewport);
        g.FillRectangle(background, viewport);
        int stride = horizontal ? 120 : 38;
        for (int i = 0; i < 5; i++)
        {
            int index = (i + offset / stride) % Items.Length;
            int position = i * stride - offset % stride;
            var accent = Colors[index % Colors.Length];
            int x = viewport.X + (horizontal ? position : 0);
            int y = viewport.Y + (horizontal ? 0 : position);
            if (horizontal)
            {
                g.FillRectangle(fill, x + 4, y + 6, 112, 102);
                g.FillRectangle(accent, x + 4, y + 6, 112, 48);
                g.DrawString(Style.English ? Months[index] : Items[index], font, ink, x + 13, y + 68);
            }
            else
            {
                g.FillRectangle(fill, x + 4, y + 2, 417, 34);
                g.FillEllipse(accent, x + 16, y + 12, 14, 14);
                g.DrawString(Style.English ? Months[index] : Items[index], font, ink, x + 42, y + 10);
                g.FillRectangle(accent, x + 160, y + 16, 42 + (index * 71 % 192), 6);
            }
        }
        g.ResetClip();
        g.DrawRectangle(Pens.LightSteelBlue, viewport);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        double Dist(PointF p) => Math.Pow(e.X / S - p.X, 2) + Math.Pow(e.Y / S - p.Y, 2);
        drag = Dist(A) < 196 ? 1 : Dist(B) < 196 ? 2 : 0;
        if (drag != 0) { Capture = true; Custom(); }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (drag == 0 || !Capture) return;
        double x = Math.Clamp((e.X / S - 25) / 425, 0, 1), y = Math.Clamp((147 - e.Y / S) / 99, 0, 1);
        if (drag == 1) { Motion.X1 = x; Motion.Y1 = y; } else { Motion.X2 = x; Motion.Y2 = y; }
        Configure(Motion, horizontal, touchpad);
    }
    protected override void OnMouseUp(MouseEventArgs e) { drag = 0; Capture = false; }
    protected override void Dispose(bool disposing) { if (disposing) clock.Dispose(); base.Dispose(disposing); }
}
