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
    void Settings()
    {
        if (options != null)
        {
            options.Activate();
            return;
        }
        bool startup;
        try
        {
            startup = HasStartup();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
            return;
        }
        bool[] values = { startup, autoVoice, loginTray, closeTray, remember };
        string[] names = { "Запускать вместе с Windows", "Включать передачу при запуске",
                           "При входе в Windows скрывать окно", "Сворачивать в трей по крестику",
                           "Запоминать настройки звука" };
        string[] desc = { "Открывать MemeDeck при входе в учётную запись.",
                          "Использовать выбранные устройства и VB-CABLE.",
                          "При автозапуске показывать только значок в трее.",
                          "Если выключить, крестик завершит работу программы.",
                          "Сохранять громкость, RNNoise и прослушивание файлов." };
        using (var f = new Form() { Text = "Настройки MemeDeck", Icon = Icon, ClientSize = new Size(548, 544),
                                    StartPosition = FormStartPosition.CenterParent,
                                    FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false,
                                    MaximizeBox = false, BackColor = bg })
        {
            options = f;
            L(f, 22, 16, 285, "Настройки", 17, Color.White, true);
            B(f, 305, 14, 219, 39, "Горячие клавиши  ›", blue, () => KeyWindow(f));
            var rows = new Tile[5];
            for (int j = 0; j < 5; j++)
            {
                int i = j;
                var b = B(f, 24, 64 + i * 81, 500, 73, names[i], panel,
                          () =>
                          {
                              values[i] = !values[i];
                              rows[i].Invalidate();
                              if (i == 0)
                              {
                                  rows[2].Enabled = values[0];
                                  rows[2].Invalidate();
                              }
                          });
                rows[i] = b;
                b.AccessibleDescription = desc[i];
                b.art = g =>
                {
                    bool on = values[i] && b.Enabled;
                    Tile.Txt(g, names[i], 14, 8, 405, 26, 10.5f, b.Enabled ? Color.White : muted, true, false);
                    Tile.Txt(g, desc[i], 14, 34, 420, 26, 9, b.Enabled ? muted : Color.Gray, false, false);
                    Tile.Box(g, on ? blue : Color.FromArgb(79, 81, 94), 437, 23, 46, 26, 13);
                    g.FillEllipse(b.Enabled ? Brushes.White : Brushes.Gray, on ? 460 : 440, 26, 20, 20);
                };
            }
            rows[2].Enabled = values[0];
            var cancel = B(f, 264, 482, 112, 40, "Отмена", panel, () => f.Close());
            var save = B(f, 388, 482, 136, 40, "Сохранить", blue,
                         () =>
                         {
                             try
                             {
                                 Commit(values);
                                 f.Close();
                             }
                             catch (Exception ex)
                             {
                                 MessageBox.Show(f, "Изменения не сохранены. " + ex.Message);
                             }
                         });
            f.CancelButton = cancel;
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
            };
            try
            {
                f.ShowDialog(this);
            }
            finally
            {
                options = null;
            }
        }
    }
}
