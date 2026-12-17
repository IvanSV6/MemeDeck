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
    List<string>[] packs =
        new List<string>[] { new List<string>(), new List<string>(), new List<string>(), new List<string>() };
    readonly string[] packNames = { "Основной", "Anime Voice", "Anime Mix", "Русские 18+" };
    Tile[] tabs = new Tile[4];
    int active, cable = -1;
    List<string> files
    {
        get {
            return packs[active];
        }
    }
    string prefs
    {
        get {
            return Path.Combine(DataRoot, active == 0   ? "sounds.txt"
                                          : active == 1 ? "crew-voice-1.txt"
                                          : active == 2 ? "anime-mix.txt"
                                                        : "ru-memes.txt");
        }
    }
    Dictionary<string, string[]> info = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, string> moved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    ToolTip tips = new ToolTip() { InitialDelay = 300, ReshowDelay = 100, AutoPopDelay = 15000 };
    void Catalog()
    {
        string folder = Path.Combine(Application.StartupPath, "Экипаж");
        using (var input =
                   new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog")))
        {
            string line;
            while ((line = input.ReadLine()) != null)
            {
                var r = line.Split('|');
                string path = Path.Combine(folder, r[1]);
                info[path] = r;
                moved[Path.Combine(folder, r[0])] = path;
            }
        }
    }
    string Caption(string p)
    {
        if (p == stopKey)
            return "Стоп";
        string[] r;
        return info.TryGetValue(p, out r) ? r[2] + " · " + r[3] : Path.GetFileNameWithoutExtension(p);
    }
    void ReadList()
    {
        foreach (var item in File.ReadAllLines(prefs))
        {
            string path;
            files.Add(moved.TryGetValue(item, out path) ? path : item);
        }
        if (active == 1)
        {
            var stock = files.FindAll(x => info.ContainsKey(x));
            stock.Sort(StringComparer.OrdinalIgnoreCase);
            int j = 0;
            for (int i = 0; i < files.Count; i++)
                if (info.ContainsKey(files[i]))
                    files[i] = stock[j++];
        }
    }
    void LoadPacks()
    {
        Catalog();
        for (active = 0; active < packs.Length; active++)
        {
            if (File.Exists(prefs))
                ReadList();
            else
            {
                string dir = Path.Combine(Application.StartupPath, active == 0   ? "Мемы"
                                                                   : active == 1 ? "Экипаж"
                                                                   : active == 2 ? "Anime Mix"
                                                                                 : "Русские 18+");
                if (Directory.Exists(dir))
                {
                    var paths = Directory.GetFiles(dir, "*.wav");
                    Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
                    files.AddRange(paths);
                }
            }
        }
        for (int j = 0; j < tabs.Length; j++)
        {
            int idx = j;
            tabs[idx] = B(this, 298 + idx * 170, 91, 163, 40, packNames[idx], panel, () => SwitchPack(idx));
        }
        count = L(this, 547, 24, 82, "", 9, muted, true);
        SwitchPack(0);
    }
    void SwitchPack(int index)
    {
        active = index;
        SetCaption();
        search.Clear();
        pads.AutoScrollPosition = Point.Empty;
        DrawPads();
    }
    void UpdateTabs()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].Text = packNames[i] + "   " + packs[i].Count;
            tabs[i].fill = i == active ? blue : panel;
            tabs[i].ink = i == active ? Color.White : muted;
            tabs[i].Invalidate();
        }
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
            string[] row;
            bool anime = info.TryGetValue(p, out row);
            string description = anime ? row[4] : "";
            if ((name + " " + description + (anime && row[2] == "24" ? " Ямете кудасай" : ""))
                    .IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0)
                continue;
            var b = B(pads, 0, 0, 212, anime ? 139 : 104, "", panel, () => Play(p));
            b.Margin = new Padding(0, 0, 12, 12);
            b.AccessibleName = name;
            tips.SetToolTip(b, name + (anime ? "\n" + description : "") + "\n" + KeyLabel(p) +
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
                if (anime)
                {
                    string[] parts = row[3].Split(new[] { " — " }, StringSplitOptions.None);
                    Tile.Txt(g, row[2] + "   " + (parts.Length > 1 ? parts[0] : ""), 12, 51, 190, 22, 9, accent,
                             true, false);
                    Tile.Txt(g, parts[parts.Length - 1], 12, 73, 190, 26, 10, Color.White, true, false);
                    Tile.Txt(g, description, 12, 101, 190, 25, 9, muted, false, false);
                }
                else if (name.Length > 21 && name.Contains(" — "))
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
        UpdateTabs();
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
