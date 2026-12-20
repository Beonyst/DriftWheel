using System.Drawing.Drawing2D;
namespace DriftWheel;

internal sealed class Graph : Control
{
    internal Motion Motion = new();
    internal Action Custom = () => { };
    readonly ScrollEngine engine = new();
    readonly System.Windows.Forms.Timer clock = new() { Interval = 16 };
    int drag, offset;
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
            for (int i = 0; i < 4; i++) offset += engine.Tick(4);
            if (!engine.Busy) clock.Stop();
            Invalidate();
        };
    }

    internal void Play()
    {
        engine.Reset();
        engine.Push(120, Motion with { });
        clock.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.ScaleTransform(S, S);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
        using var blue = new Pen(Color.RoyalBlue, 3);
        using var green = new Pen(Color.Teal, 3);
        g.DrawString("Разгон   ·   тяните точки для настройки Безье", font, Brushes.MidnightBlue, 20, 12);
        for (int i = 0; i <= 4; i++) g.DrawLine(Pens.Gainsboro, Pt(0, i / 4d), Pt(1, i / 4d));
        g.DrawLine(Pens.SlateGray, Pt(0, 0), A);
        g.DrawLine(Pens.SlateGray, Pt(1, 1), B);
        g.DrawLines(blue, Enumerable.Range(0, 201).Select(i => Pt(i / 200d, ScrollEngine.Ease(Motion, i / 200d))).ToArray());
        foreach (var p in new[] { A, B }) g.FillEllipse(Brushes.DarkOrange, p.X - 6, p.Y - 6, 12, 12);
        var demo = new ScrollEngine();
        demo.Push(120, Motion);
        double span = Motion.AccelTime + 5 * Motion.DecelTau;
        double peak = Math.Min(Motion.MaxSpeed, demo.PreviewSpeed(Motion.AccelTime));
        g.DrawString($"v(t)   ·   {peak:F0} ед/с   ·   0–{span:F0} мс", font, Brushes.MidnightBlue, 20, 168);
        g.DrawLine(Pens.Gainsboro, 25, 275, 450, 275);
        g.DrawLines(green, Enumerable.Range(0, 426).Select(i =>
            new PointF(25 + i, 275 - 70 * (float)(Math.Min(Motion.MaxSpeed, demo.PreviewSpeed(span * i / 425)) / peak))).ToArray());
        g.SetClip(new Rectangle(25, 295, 425, 35));
        g.FillRectangle(Brushes.AliceBlue, 25, 295, 425, 35);
        for (int i = -1; i < 10; i++)
        {
            int x = 25 + i * 60 + offset % 60;
            g.FillRectangle(Brushes.Teal, x, 301, 4, 22);
            g.DrawString((i - offset / 60).ToString(), font, Brushes.SlateGray, x + 10, 302);
        }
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
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e) { drag = 0; Capture = false; }
    protected override void Dispose(bool disposing) { if (disposing) clock.Dispose(); base.Dispose(disposing); }
}
