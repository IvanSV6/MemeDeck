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
    string PacksFor(string path)
    {
        if (path == stopKey)
            return "Управление";
        var found = new List<string>();
        for (int i = 0; i < packs.Length; i++)
            if (packs[i].Exists(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)))
                found.Add(packNames[i]);
        return string.Join(" / ", found);
    }
    void KeyWindow(Form owner)
    {
        using (var f = new Form() { Text = "MemeDeck • Горячие клавиши", Icon = Icon,
                                    ClientSize = new Size(740, 584), BackColor = bg,
                                    StartPosition = FormStartPosition.CenterParent,
                                    FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false,
                                    MinimizeBox = false })
        {
            L(f, 22, 16, 445, "Горячие клавиши", 17, Color.White, true);
            var total = L(f, 478, 17, 238, "", 10, mint, true);
            total.TextAlign = ContentAlignment.MiddleRight;
            var field = new Panel() { BackColor = panel };
            field.SetBounds(24, 66, 404, 39);
            f.Controls.Add(field);
            var query = new TextBox() { BackColor = panel, ForeColor = Color.White,
                                        BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 10) };
            query.SetBounds(12, 9, 350, 25);
            field.Controls.Add(query);
            query.HandleCreated += (s, e) =>
                SendMessage(query.Handle, 0x1501, new IntPtr(1), "Звук, пак или клавиша");
            B(field, 364, 0, 39, 38, "×", panel, () => query.Clear()).ink = muted;
            bool only = false;
            Tile all = null, used = null;
            var list = new ListBox() { BackColor = side,
                                       ForeColor = Color.White,
                                       BorderStyle = BorderStyle.None,
                                       IntegralHeight = false,
                                       DrawMode = DrawMode.OwnerDrawFixed,
                                       ItemHeight = 45,
                                       Font = new Font("Segoe UI", 10) };
            list.SetBounds(24, 150, 692, 315);
            f.Controls.Add(list);
            var empty = L(f, 62, 282, 616, "Ничего не найдено", 11, muted);
            empty.TextAlign = ContentAlignment.MiddleCenter;
            empty.BackColor = side;
            empty.BringToFront();
            L(f, 34, 112, 150, "ПАК", 9, muted, true);
            L(f, 189, 112, 310, "ЗВУК", 9, muted, true);
            L(f, 502, 112, 200, "СОЧЕТАНИЕ", 9, muted, true);
            var paths = new List<string>();
            list.DrawItem += (s, e) =>
            {
                if (e.Index < 0 || e.Index >= paths.Count)
                    return;
                var p = paths[e.Index];
                bool sel = (e.State & DrawItemState.Selected) != 0;
                var g = e.Graphics;
                int y = e.Bounds.Y;
                using (var brush = new SolidBrush(sel                ? Color.FromArgb(57, 62, 108)
                                                  : e.Index % 2 == 0 ? side
                                                                     : Color.FromArgb(28, 29, 36)))
                    g.FillRectangle(brush, e.Bounds);
                string key = KeyLabel(p);
                Tile.Txt(g, PacksFor(p), 10, y, 151, 45, 9, sel ? Color.White : muted, false, false);
                Tile.Txt(g, Caption(p), 165, y, 303, 45, 10, Color.White, true, false);
                Tile.Txt(g, key == "" ? "Назначить" : key, 478, y, 192, 45, 9,
                         key == ""                 ? muted
                         : assigned.ContainsKey(p) ? mint
                                                   : Color.LightSalmon,
                         true, false);
            };
            var infoLine = L(f, 22, 472, 696, "", 9, muted);
            var change = B(f, 24, 520, 169, 42, "Изменить", blue,
                           () =>
                           {});
            var clear = B(f, 204, 520, 187, 42, "Снять назначение", panel,
                          () =>
                          {});
            var done = B(f, 592, 520, 124, 42, "Готово", panel, () => f.Close());
            f.CancelButton = done;
            Func<string> selected = () =>
                list.SelectedIndex >= 0 && list.SelectedIndex < paths.Count ? paths[list.SelectedIndex] : null;
            Action update = () =>
            {
                string p = selected();
                bool has = p != null && bindings.ContainsKey(TagFor(p));
                change.Enabled = p != null;
                change.Text = has ? "Изменить" : "Назначить";
                change.fill = p == null ? panel : blue;
                clear.Enabled = has;
                clear.ink = has ? Color.LightSalmon : Color.Gray;
                clear.Invalidate();
                infoLine.Text = p == null ? "Покажи все звуки, чтобы назначить клавишу."
                                          : PacksFor(p) + "   /   " + Caption(p) + "     •     " +
                                                (has ? KeyLabel(p) : "Без клавиши");
            };
            Action<string> refresh = keep =>
            {
                var first = new List<string>();
                var rest = new List<string>();
                int n = 0;
                foreach (var path in AllSounds())
                {
                    bool bound = bindings.ContainsKey(TagFor(path));
                    if (bound)
                        n++;
                    if (!bound && only)
                        continue;
                    if ((PacksFor(path) + " " + Caption(path) + " " + KeyLabel(path))
                            .IndexOf(query.Text.Trim().Replace(" + ", "+"),
                                     StringComparison.CurrentCultureIgnoreCase) < 0)
                        continue;
                    (bound ? first : rest).Add(path);
                }
                list.BeginUpdate();
                list.Items.Clear();
                paths.Clear();
                paths.AddRange(first);
                paths.AddRange(rest);
                foreach (var p in paths)
                    list.Items.Add(Caption(p));
                if (paths.Count > 0)
                    list.SelectedIndex = Math.Max(0, paths.IndexOf(keep));
                list.EndUpdate();
                empty.Visible = paths.Count == 0;
                empty.Text = only && n == 0 ? "Пока нет назначенных клавиш" : "Ничего не найдено";
                total.Text = "Назначено   " + n + "     •     В списке   " + paths.Count;
                all.fill = only ? panel : blue;
                used.fill = only ? blue : panel;
                all.Invalidate();
                used.Invalidate();
                update();
            };
            all = B(f, 440, 66, 91, 40, "Все", blue,
                    () =>
                    {
                        only = false;
                        refresh(null);
                    });
            used = B(f, 540, 66, 176, 40, "Назначенные", panel,
                     () =>
                     {
                         only = true;
                         refresh(null);
                     });
            Action edit = () =>
            {
                var p = selected();
                if (p == null)
                    return;
                EditKey(p, f);
                refresh(p);
            };
            change.Click += (s, e) => edit();
            list.DoubleClick += (s, e) => edit();
            list.SelectedIndexChanged += (s, e) => update();
            list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    edit();
                }
            };
            clear.Click += (s, e) =>
            {
                var p = selected();
                if (p == null)
                    return;
                try
                {
                    StoreBinding(p, 0);
                    RefreshKeys();
                    DrawPads();
                    refresh(p);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(f, ex.Message);
                }
            };
            query.TextChanged += (s, e) => refresh(null);
            f.Shown += (s, e) =>
            {
                int dark = 1;
                try
                {
                    DwmSetWindowAttribute(f.Handle, 20, ref dark, 4);
                }
                catch
                {
                }
                query.Focus();
            };
            refresh(null);
            f.ShowDialog(owner);
        }
    }
    class CaptureDialog : Form, IMessageFilter
    {
        public Action<Keys> picked;
        public Action waiting;
        public bool chord;
        bool held, used;
        Keys initial;
        protected override void OnShown(EventArgs e)
        {
            Application.AddMessageFilter(this);
            base.OnShown(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.RemoveMessageFilter(this);
            base.OnFormClosed(e);
        }
        protected override void OnDeactivate(EventArgs e)
        {
            held = false;
            base.OnDeactivate(e);
        }
        public bool PreFilterMessage(ref Message msg)
        {
            if (!ContainsFocus)
                return false;
            if (msg.Msg != 0x100 && msg.Msg != 0x101 && msg.Msg != 0x104 && msg.Msg != 0x105)
                return false;
            return Listen((Keys)msg.WParam.ToInt32(), msg.Msg == 0x100 || msg.Msg == 0x104,
                          Control.ModifierKeys);
        }
        public bool Listen(Keys code, bool down, Keys mods)
        {
            if (code == Keys.Apps)
            {
                if (down && !held)
                {
                    held = true;
                    used = false;
                    initial = mods;
                    waiting();
                }
                if (!down && held)
                {
                    held = false;
                    if (!used)
                        picked(Keys.Apps | initial);
                }
                return true;
            }
            if (!held || !down || SpecialModifier((int)code))
                return false;
            if (code == Keys.Escape)
            {
                Close();
                return true;
            }
            used = true;
            chord = true;
            try
            {
                picked(code | mods);
            }
            finally
            {
                chord = false;
            }
            return true;
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys data)
        {
            Keys code = data & Keys.KeyCode;
            if (code == Keys.Escape)
            {
                Close();
                return true;
            }
            if (code == Keys.Tab || code == Keys.Enter)
                return base.ProcessCmdKey(ref msg, data);
            if (SpecialModifier((int)code))
                return true;
            if (data == (Keys.Alt | Keys.F4))
                return base.ProcessCmdKey(ref msg, data);
            picked(data);
            return true;
        }
    }
    void EditKey(string path, Form parentForm = null)
    {
        if (editing)
            return;

        int choice;
        if (!bindings.TryGetValue(TagFor(path), out choice))
            choice = -1;
        var existing = new Dictionary<int, string>(taken);
        editing = true;
        ReleaseKeys();
        try
        {
            using (var f = new CaptureDialog() { Text = "Горячая клавиша", Icon = Icon, BackColor = bg,
                                                 ClientSize = new Size(530, 382),
                                                 StartPosition = FormStartPosition.CenterParent,
                                                 FormBorderStyle = FormBorderStyle.FixedDialog,
                                                 MinimizeBox = false, MaximizeBox = false })
            {
                L(f, 22, 14, 480, "Горячая клавиша", 16, Color.White, true);
                L(f, 23, 50, 482,
                  path == stopKey ? "Остановить воспроизведение" : PacksFor(path) + "   /   " + Caption(path),
                  10, muted);
                var display = L(f, 24, 94, 482,
                                choice < 0 ? (KeyLabel(path) == "" ? "Нажми сочетание клавиш" : KeyLabel(path))
                                           : KeyText(choice),
                                14, mint, true);
                display.Height = 58;
                display.BackColor = panel;
                display.TextAlign = ContentAlignment.MiddleCenter;
                var note = L(f, 22, 156, 486, "Зажми Menu и нажми 1, 2 или другую клавишу.", 10, muted);
                L(f, 22, 188, 486, "Клавиша работает во всех паках, включая режим в трее.", 9, muted);
                Action<int> choose = v =>
                {
                    choice = v;
                    display.Text = KeyText(v);
                    note.ForeColor = muted;
                    note.Text = v == 0 ? "Нажми «Сохранить», чтобы убрать сочетание."
                                       : "Нажми «Сохранить» или выбери другое сочетание.";
                };
                Action<string> warn = t =>
                {
                    note.ForeColor = Color.LightSalmon;
                    note.Text = t;
                };
                var fnInfo = L(f, 177, 222, 335, "Нажми для проверки сигнала Fn.", 9, muted);
                fnInfo.Height = 60;
                bool checking = false;
                var fnTimer = new Timer() { Interval = 4500 };
                fnTimer.Tick += (s, e) =>
                {
                    fnTimer.Stop();
                    checking = false;
                    fnInfo.Text = "Сигнал не получен. Если Fn не видна Windows, попробуй Fn с другой клавишей.";
                };
                f.FormClosed += (s, e) => fnTimer.Dispose();
                B(f, 24, 232, 144, 40, "Проверить Fn", panel,
                  () =>
                  {
                      checking = true;
                      fnTimer.Stop();
                      fnTimer.Start();
                      fnInfo.Text = "Сейчас нажми Fn. Если ничего не происходит, нажми Fn с другой клавишей.";
                  });
                f.waiting = () =>
                {
                    display.Text = "Menu + …";
                    note.Text = "Нажми вторую клавишу или отпусти Menu для одиночного нажатия.";
                };
                f.picked = data =>
                {
                    int vk = (int)(data & Keys.KeyCode);
                    int m = ((data & Keys.Control) != 0 ? 2 : 0) | ((data & Keys.Alt) != 0 ? 1 : 0) |
                            ((data & Keys.Shift) != 0 ? 4 : 0);
                    if (f.chord)
                        m |= 8;
                    bool probe = checking;
                    checking = false;
                    fnTimer.Stop();
                    string actual = KeyText((m << 8) | vk);
                    if (probe)
                        fnInfo.Text = "Windows передала " + actual +
                                      ". Привязка сработает и без Fn, если сигнал совпадёт.";
                    bool direct = vk == 93 || (vk >= 112 && vk <= 135) || (vk >= 96 && vk <= 105) ||
                                  (vk >= 166 && vk <= 183) || (vk >= 233 && vk <= 245);
                    if ((vk == 123 && !f.chord) || vk > 254 || vk == 0 || (m == 0 && !direct))
                    {
                        warn("Получено " + actual + ". Попробуй Menu, F1–F11 или сочетание с Ctrl.");
                        return;
                    }
                    choose((m << 8) | vk);
                    if (vk == 93)
                        note.Text = "Звук сработает при отпускании Menu без других клавиш.";
                };
                B(f, 24, 316, 190, 44, "Снять назначение", panel, () => choose(0));

                B(f, 271, 316, 103, 44, "Отмена", panel, () => f.Close());
                var save = B(f, 384, 316, 122, 44, "Сохранить", blue,
                             () =>
                             {
                                 if (choice > 0)
                                 {
                                     string owner;
                                     if (existing.TryGetValue(choice, out owner) &&
                                         !string.Equals(owner, path, StringComparison.OrdinalIgnoreCase))
                                     {
                                         warn(owner == stopKey ? "Это сочетание останавливает воспроизведение."
                                                               : "Уже назначено для «" + Caption(owner) + "».");
                                         return;
                                     }
                                     foreach (string other in AllSounds())
                                     {
                                         int v;
                                         if (!string.Equals(other, path, StringComparison.OrdinalIgnoreCase) &&
                                             bindings.TryGetValue(TagFor(other), out v) && choice == v)
                                         {
                                             warn("Уже назначено для «" + Caption(other) + "».");
                                             return;
                                         }
                                     }
                                     if (UsesMenu(choice))
                                     {
                                         if (!InstallMenu())
                                         {
                                             warn("Windows не разрешила сочетания с Menu.");
                                             return;
                                         }
                                         RemoveMenu();
                                     }
                                     else
                                     {
                                         if (!RegisterHotKey(Handle, 90, (uint)(0x4000 | (choice >> 8)),
                                                             (uint)(choice & 255)))
                                         {
                                             warn("Это сочетание занято в Windows. Выбери другое.");
                                             return;
                                         }
                                         UnregisterHotKey(Handle, 90);
                                     }
                                 }
                                 try
                                 {
                                     StoreBinding(path, choice);
                                     f.Close();
                                 }
                                 catch (Exception ex)
                                 {
                                     warn(ex.Message);
                                 }
                             });
                f.AcceptButton = save;
                f.Shown += (s, e) =>
                {
                    int dark = 1;
                    try
                    {
                        DwmSetWindowAttribute(f.Handle, 20, ref dark, 4);
                    }
                    catch
                    {
                    }
                    save.Focus();
                };
                f.ShowDialog(parentForm ?? this);
            }
        }
        finally
        {
            editing = false;
            RefreshKeys();
            DrawPads();
        }
    }
}
