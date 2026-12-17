using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

class Tile : Button
{
    public Color fill, ink = Color.White;
    public Action<Graphics> art;
    bool hover;
    public Tile()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        UseMnemonic = false;
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hover = true;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = false;
        Invalidate();
    }
    public static void Box(Graphics g, Color c, int x, int y, int w, int h, int r)
    {
        using (var path = new System.Drawing.Drawing2D.GraphicsPath()) using (var brush = new SolidBrush(c))
        {
            int d = r * 2;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }
    }
    public static void Txt(Graphics g, string s, int x, int y, int w, int h, float size, Color c, bool bold,
                           bool center)
    {
        using (var f = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular))
            TextRenderer.DrawText(g, s, f, new Rectangle(x, y, w, h), c,
                                  TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis |
                                      TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                                      (center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Box(g, hover ? ControlPaint.Light(fill, .13f) : fill, 0, 0, Width - 1, Height - 1, 10);
        if (art != null)
            art(g);
        else
            Txt(g, Text, 0, 0, Width, Height, 10, ink, true, true);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, new Rectangle(4, 4, Width - 9, Height - 9));
    }
}
class Level : Control
{
    public int val, max;
    public Action<int> changed;
    public Level()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        TabStop = true;
    }
    void Set(int n)
    {
        val = Math.Max(0, Math.Min(max, n));
        changed(val);
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        OnMouseMove(e);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            Set((e.X - 8) * max / (Width - 16));
    }
    protected override bool IsInputKey(Keys k)
    {
        return k == Keys.Left || k == Keys.Right || base.IsInputKey(k);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            Set(val + (e.KeyCode == Keys.Left ? -5 : 5));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int x = (Width - 16) * val / max;
        Tile.Box(g, Color.FromArgb(63, 65, 76), 5, 10, Width - 10, 6, 3);
        if (x > 0)
            Tile.Box(g, Color.FromArgb(113, 123, 255), 5, 10, x + 6, 6, 3);
        g.FillEllipse(Brushes.White, x, 5, 16, 16);
    }
}
