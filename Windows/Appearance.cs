using System.Runtime.InteropServices;
namespace DriftWheel;

internal sealed class Appearance(bool english, bool dark)
{
    internal readonly bool English = english, Dark = dark;
    internal string T(string ru, string en) => English ? en : ru;
    internal Color Background => Dark ? Color.FromArgb(22, 27, 38) : Color.FromArgb(244, 247, 251);
    internal Color Surface => Dark ? Color.FromArgb(36, 44, 60) : Color.White;
    internal Color Ink => Dark ? Color.FromArgb(235, 240, 250) : Color.FromArgb(24, 38, 64);
    internal Color Muted => Dark ? Color.FromArgb(174, 191, 215) : Color.FromArgb(75, 96, 123);
    internal Color Border => Dark ? Color.FromArgb(66, 78, 98) : Color.FromArgb(210, 221, 235);
    internal Color Accent => Dark ? Color.FromArgb(62, 96, 203) : Color.FromArgb(31, 83, 187);
    internal static Appearance From(Config c) => new(c.Language == "en", c.Theme == "dark");

    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(nint window, int attr, ref int value, int size);
    internal void Title(Form form)
    {
        int value = Dark ? 1 : 0;
        if (DwmSetWindowAttribute(form.Handle, 20, ref value, 4) != 0)
            DwmSetWindowAttribute(form.Handle, 19, ref value, 4);
    }

    internal void Style(Control parent)
    {
        parent.BackColor = Background;
        parent.ForeColor = Ink;
        foreach (Control c in parent.Controls)
        {
            switch (c)
            {
                case Button b:
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderColor = Border;
                    b.BackColor = b.Tag is "primary" ? Accent : Surface;
                    b.ForeColor = b.Tag is "primary" ? Color.White : b.Tag is "danger" ?
                        (Dark ? Color.LightSalmon : Color.Firebrick) : Ink;
                    if (Dark) b.Paint += (_, e) =>
                    {
                        if (b.Enabled) return;
                        var rect = b.ClientRectangle;
                        rect.Inflate(-1, -1);
                        using var brush = new SolidBrush(Surface);
                        e.Graphics.FillRectangle(brush, rect);
                        TextRenderer.DrawText(e.Graphics, b.Text, b.Font, rect, Muted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    };
                    break;
                case Label l:
                    l.ForeColor = l.Tag is "hint" ? Muted : Ink;
                    break;
                case ComboBox combo:
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Surface;
                    combo.ForeColor = Ink;
                    if (Dark)
                    {
                        combo.DrawMode = DrawMode.OwnerDrawFixed;
                        combo.ItemHeight = combo.Font.Height + 4;
                        combo.DrawItem += (_, e) =>
                        {
                            if (e.Index < 0) return;
                            bool highlight = (e.State & DrawItemState.Selected) != 0;
                            using var fill = new SolidBrush(highlight ? Accent : Surface);
                            e.Graphics.FillRectangle(fill, e.Bounds);
                            TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), combo.Font, e.Bounds,
                                Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                        };
                    }
                    break;
                case ListBox or TextBox or NumericUpDown or Graph:
                    c.BackColor = Surface;
                    c.ForeColor = Ink;
                    break;
            }
        }
    }

    internal void Menu(ToolStrip menu)
    {
        menu.BackColor = Surface;
        menu.ForeColor = Ink;
        menu.Renderer = new MenuRenderer(this);
    }

    sealed class MenuRenderer(Appearance colors) : ToolStripProfessionalRenderer(new MenuColors(colors))
    {
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? colors.Ink : colors.Muted;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = colors.Ink;
            base.OnRenderArrow(e);
        }
    }

    sealed class MenuColors(Appearance colors) : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => colors.Surface;
        public override Color MenuItemSelected => colors.Border;
        public override Color MenuItemBorder => colors.Border;
        public override Color ImageMarginGradientBegin => colors.Background;
        public override Color ImageMarginGradientMiddle => colors.Background;
        public override Color ImageMarginGradientEnd => colors.Background;
    }
}
