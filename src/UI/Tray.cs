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
    void SetCaption()
    {
        if (!quitting)
            tray.Text = capture == null ? "MemeDeck • Передача выключена" : "MemeDeck • Передача включена";
        Text = "MemeDeck" + (capture != null ? " • Передача включена" : "") +
               (active == 1   ? " • Anime Voice Pack v2.1 (Full)"
                : active == 2 ? " • Anime Mix"
                : active == 3 ? " • Русские 18+"
                              : "");
    }
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    bool quitting;
    void RestoreDeck()
    {
        if (options != null)
        {
            options.Activate();
            return;
        }
        if (quitting)
            return;
        if (!Visible)
            Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        BringToFront();
        Activate();
    }
    void SetupTray()
    {
        tray.Icon = Icon;
        tray.Text = "MemeDeck";
        trayMenu.Items.Add("Открыть MemeDeck", null, (s, e) => RestoreDeck());
        var toggle = trayMenu.Items.Add("Включить передачу", null, (s, e) => Toggle());
        trayMenu.Opening += (s, e) => toggle.Text =
            capture == null ? "Включить передачу" : "Отключить передачу";
        trayMenu.Items.Add("Остановить звук", null, (s, e) => Stop());
        trayMenu.Items.Add("Настройки", null,
                           (s, e) =>
                           {
                               RestoreDeck();
                               Settings();
                           });
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Выход", null,
                           (s, e) =>
                           {
                               quitting = true;
                               Close();
                           });
        tray.ContextMenuStrip = trayMenu;
        tray.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
                RestoreDeck();
        };
#if !TEST
        tray.Visible = true;
#endif
    }
    bool started;
    public void BeginInTray()
    {
        var handle = Handle;
        BeginInvoke(new Action(StartDeck));
    }
    void StartDeck()
    {
        if (started || quitting)
            return;
        started = true;
        int dark = 1;
        try
        {
            DwmSetWindowAttribute(Handle, 20, ref dark, 4);
        }
        catch
        {
        }
        RefreshKeys();
        DrawPads();
        AutoVoice();
    }
}
