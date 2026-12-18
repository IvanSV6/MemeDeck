using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

partial class Board : Form
{
    readonly List<string> files = new List<string>();
    readonly ToolTip tips = new ToolTip { InitialDelay = 300, ReshowDelay = 100, AutoPopDelay = 15000 };
    readonly string prefs = Path.Combine(DataRoot, "sounds.txt");
    int cable = -1;
    Label libraryTitle;

    string Caption(string path)
    {
        return path == stopKey ? "Стоп" : Path.GetFileNameWithoutExtension(path);
    }

    void LoadLibrary()
    {
        string dir = Path.Combine(Application.StartupPath, "Мемы");
        if (File.Exists(prefs))
            files.AddRange(File.ReadAllLines(prefs));
        else if (Directory.Exists(dir))
        {
            var paths = Directory.GetFiles(dir, "*.wav");
            Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
            files.AddRange(paths);
        }
        libraryTitle = L(this, 298, 96, 450, "", 13, Color.White, true);
        count = L(this, 547, 24, 82, "", 9, muted, true);
        SetCaption();
        DrawPads();
    }

    void Pick()
    {
        using (var d = new OpenFileDialog() {
            Multiselect = true, Filter = "Аудио|*.mp3;*.wav;*.m4a;*.aac;*.wma;*.flac|Все файлы|*.*"
        }) if (d.ShowDialog() == DialogResult.OK) Append(d.FileNames);
    }
    void Append(string[] paths)
    {
        search.Clear();
        foreach (string p in paths)
            if (File.Exists(p) && !files.Contains(p))
                files.Add(p);
        Save();
    }
    void Save()
    {
        RefreshKeys();
        DrawPads();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(prefs));
            File.WriteAllLines(prefs, files);
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message);
        }
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string text);
    void Empty(Graphics g)
    {
        int x = 335, y = 129;
        using (var pen = new Pen(Color.FromArgb(154, 162, 255), 9))
        {
            g.DrawArc(pen, x - 44, y - 51, 88, 95, 180, 180);
            for (int i = -1; i <= 1; i += 2)
            {
                Tile.Box(g, blue, x + i * 43 - 10, y - 10, 20, 39, 9);
                for (int j = 0; j < 8; j++)
                {
                    int h = new[] { 13, 31, 46, 21, 9, 25, 15, 6 }[j];
                    Tile.Box(g, Color.FromArgb(130 - 10 * j, 140 - 10 * j, 242 - 13 * j),
                             x + i * (69 + j * 10) - 2, y + 4 - h / 2, 5, h, 2);
                }
            }
        }
        Tile.Box(g, Color.FromArgb(112, 124, 255), x - 30, y - 21, 60, 57, 20);
        g.FillEllipse(Brushes.White, x - 16, y, 8, 12);
        g.FillEllipse(Brushes.White, x + 8, y, 8, 12);
        Tile.Txt(g, "Добавьте первый звук", 0, 187, 672, 38, 16, Color.White, true, true);
        Tile.Txt(g, "Перетащите сюда файлы или нажмите, чтобы выбрать", 0, 230, 672, 27, 10, muted, false,
                 true);
        Tile.Txt(g, "MP3     •     WAV     •     M4A", 0, 266, 672, 25, 9, Color.FromArgb(155, 165, 255), true,
                 true);
    }
    void DrawPads()
    {
        tips.RemoveAll();
        pads.SuspendLayout();
        while (pads.Controls.Count > 0)
            pads.Controls[0].Dispose();
        string query = search.Text.Trim();
        int i = 0;
        Color[] colors = { Color.FromArgb(160, 167, 255), mint,
                           Color.FromArgb(255, 160, 176), Color.FromArgb(255, 201, 114),
                           Color.FromArgb(122, 205, 255), Color.FromArgb(208, 152, 255) };
        foreach (string path in files)
        {
            string p = path;
            int k = ++i;
            string name = Caption(p);
            if (name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0)
                continue;
            var b = B(pads, 0, 0, 212, 104, "", panel, () => Play(p));
            b.Margin = new Padding(0, 0, 12, 12);
            b.AccessibleName = name;
            tips.SetToolTip(b, name + "\n" + KeyLabel(p) +
                                   "   •   ПКМ — назначить клавишу");
            b.art = g =>
            {
                Color accent = colors[(k - 1) % 6];
                using (var br = new SolidBrush(accent)) g.FillEllipse(br, 15, 14, 34, 34);
                using (var br = new SolidBrush(side))
                    g.FillPolygon(br, new[] { new Point(29, 24), new Point(29, 38), new Point(40, 31) });
                string shortcut = KeyLabel(p);
                if (shortcut != "")
                    Tile.Txt(g, shortcut, 51, 16, 155, 30, shortcut.Length > 18 ? 8 : 9,
                             shortcut.StartsWith("Занято") ? Color.LightSalmon : muted, false, true);
                if (name.Length > 21 && name.Contains(" — "))
                {
                    int split = name.LastIndexOf(" — ", StringComparison.Ordinal);
                    Tile.Txt(g, name.Substring(0, split), 12, 51, 190, 23, 10, Color.White, true, false);
                    Tile.Txt(g, "— " + name.Substring(split + 3), 12, 73, 190, 23, 10, accent, true, false);
                }
                else
                    Tile.Txt(g, name, 13, 58, 190, 34, 11, Color.White, true, false);
            };
            b.ContextMenuStrip = new ContextMenuStrip();
            b.ContextMenuStrip.Items.Add("Назначить клавишу…", null,
                                         (s, e) => BeginInvoke(new Action(() => EditKey(p))));
            b.ContextMenuStrip.Items.Add("Убрать с панели", null,
                                         (s, e) =>
                                         {
                                             files.Remove(p);
                                             Save();
                                         });
        }
        libraryTitle.Text = "Основной  ·  " + files.Count;
        count.Text = query == "" ? "" : pads.Controls.Count + " из " + files.Count;
        if (pads.Controls.Count == 0)
        {
            var b = B(pads, 0, 0, 672, 334, "", panel,
                      () =>
                      {
                          if (files.Count == 0)
                              Pick();
                          else
                              search.Clear();
                      });
            b.Margin = Padding.Empty;
            b.art = g =>
            {
                if (files.Count == 0)
                    Empty(g);
                else
                    Tile.Txt(g, "Ничего не найдено. Нажмите, чтобы сбросить поиск", 0, 140, 672, 50, 11, muted,
                             true, true);
            };
        }
        pads.ResumeLayout();
    }
}
