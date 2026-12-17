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
    Color bg = Color.FromArgb(31, 32, 38), side = Color.FromArgb(23, 24, 30),
          panel = Color.FromArgb(43, 45, 54), mint = Color.FromArgb(91, 227, 174),
          muted = Color.FromArgb(171, 175, 192), blue = Color.FromArgb(88, 101, 242);
    Label status, title, clock, hint, count;
    Tile connect, pause;
    CheckBox listen;
    FlowLayoutPanel pads = new FlowLayoutPanel();
    TextBox search = new TextBox();
    Panel left = new Panel(), player = new Panel();
    Label L(Control parent, int x, int y, int w, string t, float size, Color color, bool bold = false)
    {
        var l = new Label() { Text = t,
                              ForeColor = color,
                              Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                              UseMnemonic = false,
                              TextAlign = ContentAlignment.MiddleLeft,
                              AutoEllipsis = true };
        l.SetBounds(x, y, w, 32);
        parent.Controls.Add(l);
        return l;
    }
    Tile B(Control parent, int x, int y, int w, int h, string t, Color c, Action click)
    {
        var b = new Tile() { Text = t, fill = c };
        b.SetBounds(x, y, w, h);
        b.Click += (s, e) => click();
        parent.Controls.Add(b);
        return b;
    }
    void Slider(int y, string name, int value, int max, Action<float> set)
    {
        L(left, 21, y, 145, name, 10, Color.White, true);
        var l = L(left, 169, y, 78, "", 10, muted);
        l.TextAlign = ContentAlignment.MiddleRight;
        var t = new Level() { max = max, val = value };
        t.SetBounds(20, y + 31, 230, 26);
        left.Controls.Add(t);
        t.changed = v =>
        {
            l.Text = v + " %";
            set(v / 100f);
            ChangedAudio();
        };
        t.changed(value);
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    void Device(ComboBox c, int y)
    {
        var menu =
            new ContextMenuStrip() { ShowImageMargin = false, BackColor = Color.White, ForeColor = Color.Black,
                                     RenderMode = ToolStripRenderMode.Professional };
        var b = B(left, 22, y, 226, 36, "", panel,
                  () =>
                  {
                      if (!c.Enabled)
                          return;
                      menu.Items.Clear();
                      for (int i = 0; i < c.Items.Count; i++)
                      {
                          int index = i;
                          menu.Items.Add(c.Items[i].ToString(), null, (s, e) => c.SelectedIndex = index);
                      }
                      if (menu.Items.Count > 0)
                          menu.Show(left, 22, y + 36);
                  });
        b.art = g =>
        {
            string n = c.SelectedIndex < 0 ? c.Items.Count == 0 ? "Нет устройств" : "Выберите устройство"
                                           : c.SelectedItem.ToString();
            Tile.Txt(g, n, 9, 0, 189, 36, 9, Color.White, false, false);
            using (var p = new Pen(muted, 2))
                g.DrawLines(p, new[] { new Point(202, 16), new Point(207, 21), new Point(212, 16) });
        };
        c.SelectedIndexChanged += (s, e) => b.Invalidate();
        c.EnabledChanged += (s, e) => b.Enabled = c.Enabled;
    }
    static void Wave(Graphics g, int cx, int cy, Color c)
    {
        int[] h = { 9, 19, 29, 15, 23 };
        for (int i = 0; i < 5; i++)
            Tile.Box(g, c, cx - 14 + i * 6, cy - h[i] / 2, 4, h[i], 2);
    }
    public Board(bool login)
    {
        ReadConfig();
        later.Tick += (s, e) => FlushAudio();

        Text = "MemeDeck";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = bg;
        ClientSize = new Size(1000, 660);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        DoubleBuffered = true;
        left.BackColor = side;
        left.SetBounds(0, 0, 270, 660);
        Controls.Add(left);
        left.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Tile.Box(g, blue, 22, 20, 40, 40, 12);
            Wave(g, 42, 40, Color.White);
            using (var p = new Pen(panel)) foreach (int y in new[] { 79, 275, 492 })
                g.DrawLine(p, 21, y, 248, y);
        };
        L(left, 71, 23, 185, "MemeDeck", 17, Color.White, true);
        L(left, 21, 94, 220, "Микрофон", 10, Color.White, true);
        Device(source, 130);
        L(left, 21, 179, 220, "Вывод звука", 10, Color.White, true);
        Device(phones, 215);
        Slider(289, "Голос", voiceLevel, 150, v => mix.voice = v);
        Slider(360, "Звуки", fileLevel, 100, v => mix.music = v);
        mix.hear = hearOn;
        listen = new CheckBox() { Checked = hearOn, Text = "  Слышать звуки при передаче", ForeColor = muted,
                                  Font = new Font("Segoe UI", 9) };
        listen.SetBounds(23, 420, 242, 30);
        left.Controls.Add(listen);
        listen.CheckedChanged += (s, e) =>
        {
            mix.hear = listen.Checked;
            ChangedAudio();
        };
        cleaner.enabled = cleanOn;
        var noise = new CheckBox() { Checked = cleanOn, Text = "  Шумоподавление RNNoise",
                                     ForeColor = cleanOn ? mint : muted,
                                     Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        noise.SetBounds(23, 452, 240, 31);
        left.Controls.Add(noise);
        noise.CheckedChanged += (s, e) =>
        {
            cleaner.enabled = noise.Checked;
            noise.ForeColor = noise.Checked ? mint : muted;
            ChangedAudio();
        };
        status = L(left, 20, 504, 244, "●  Только в наушниках", 10, muted, true);
        connect = B(left, 21, 544, 229, 45, "Включить передачу", blue, Toggle);
        B(left, 21, 599, 229, 39, "Как подключить Discord", panel, Help);
        RefreshAudio();
        phones.SelectedIndexChanged += DeviceChanged;
        source.SelectedIndexChanged += DeviceChanged;

        B(this, 634, 20, 140, 43, "⚙  Настройки", panel, Settings);
        B(this, 785, 20, 187, 43, "＋  Добавить звуки", blue, Pick);

        var field = new Panel() { BackColor = panel };
        field.SetBounds(298, 22, 246, 39);
        Controls.Add(field);
        search.BorderStyle = BorderStyle.None;
        search.Font = new Font("Segoe UI", 10);
        search.BackColor = panel;
        search.ForeColor = Color.White;
        search.SetBounds(12, 9, 195, 22);
        field.Controls.Add(search);
        B(field, 207, 0, 38, 39, "×", panel, () => search.Clear()).ink = muted;
        search.HandleCreated += (s, e) => SendMessage(search.Handle, 0x1501, new IntPtr(1), "Поиск в паке");
        search.TextChanged += (s, e) => DrawPads();
        pads.SetBounds(298, 148, 695, 344);
        pads.AutoScroll = true;
        Controls.Add(pads);
        hint = L(this, 296, 501, 680,
                 "Ctrl + Alt + 1–9    Воспроизвести        Ctrl + Alt + 0    Стоп        ПКМ    Убрать звук", 9,
                 muted);
        player.SetBounds(270, 548, 730, 112);
        player.BackColor = Color.FromArgb(37, 38, 46);
        Controls.Add(player);
        player.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Tile.Box(g, Color.FromArgb(59, 62, 99), 28, 28, 56, 56, 14);
            Wave(g, 56, 56, Color.FromArgb(166, 174, 255));
        };
        title = L(player, 98, 24, 365, "Выберите звук", 12, Color.White, true);
        clock = L(player, 99, 55, 260, "", 9, muted);
        pause = B(player, 465, 33, 117, 46, "Пауза", Color.FromArgb(59, 61, 74),
                  () =>
                  {
                      if (mix.Time() != "")
                          mix.paused = !mix.paused;
                  });
        var stopButton = B(player, 592, 33, 109, 46, "■  Стоп", Color.FromArgb(77, 43, 55), Stop);
        stopButton.ink = Color.FromArgb(255, 154, 165);
        stopButton.ContextMenuStrip = new ContextMenuStrip();
        stopButton.ContextMenuStrip.Items.Add("Назначить клавишу…", null,
                                              (s, e) => BeginInvoke(new Action(() => EditKey(stopKey))));
        Paint += (s, e) =>
        { using (var p = new Pen(panel)) e.Graphics.DrawLine(p, 270, 79, 1000, 79); };
        AllowDrop = true;
        DragEnter += (s, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (s, e) => Append((string[])e.Data.GetData(DataFormats.FileDrop));
        SetupTray();
        ReadBindings();
        LoadPacks();
        var timer = new Timer() { Interval = 200 };
        timer.Tick += (s, e) =>
        {
            if (Boot.wake != null && Boot.wake.WaitOne(0))
                RestoreDeck();
            clock.Text = mix.Time();
            if (clock.Text == "")
                clock.Text = "−−:−−  /  −−:−−";
            pause.Text = mix.paused ? "Дальше" : "Пауза";
            if (clock.Text.StartsWith("−"))
                title.Text = "Выберите звук";
            if (mix.error != null)
            {
                var msg = mix.error;
                mix.error = null;
                CloseAudio();
                MessageBox.Show(msg);
            }
        };
        timer.Start();
        retries.Tick += (s, e) =>
        {
            try
            {
                RefreshAudio();
            }
            catch
            {
                cable = -1;
            }
            AutoVoice();
        };
        Shown += (s, e) => StartDeck();
        FormClosing += (s, e) =>
        {
            if (closeTray && !quitting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            FlushAudio();
            later.Dispose();
            quitting = true;
            tray.Visible = false;
            tray.Dispose();
            trayMenu.Dispose();
            retries.Dispose();
            tips.Dispose();
            timer.Stop();
            ReleaseKeys();
            CloseAudio();
        };
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                Stop();
        };
    }
    void Help()
    {
        MessageBox.Show(
            "1. Если VB-CABLE ещё не установлен, установите его и перезагрузите компьютер. В Windows " +
            "оставьте наушники устройством воспроизведения по умолчанию.\n\n2. Автоматическая передача " +
            "включается в настройках. Для остановки нажмите «Отключить передачу».\n\n3. В Discord → " +
            "Настройки → Голос и видео выберите вход CABLE Output и выход наушники. Отключите шумоподавление " +
            "Discord. В MemeDeck оставьте RNNoise включённым. Фильтр обрабатывает только микрофон. При " +
            "режиме рации удерживайте кнопку разговора.\n\n4. Крестик сворачивает программу в трей. Для " +
            "полного закрытия выберите «Выход» в меню значка. Перед выходом верните вход Discord на обычный " +
            "микрофон.\n\nПКМ по звуку → «Назначить клавишу». Сочетания работают во всех паках. Стоп " +
            "оставляет голос включённым.",
            "MemeDeck");
    }
}
