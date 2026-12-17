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
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    readonly Dictionary<string, int> bindings = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<int, string> targets = new Dictionary<int, string>();
    readonly Dictionary<string, int> assigned = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<int, string> taken = new Dictionary<int, string>();
    string keyfile
    {
        get {
            return Path.Combine(Path.GetDirectoryName(config), "hotkeys.txt");
        }
    }
    string TagFor(string path)
    {
        return path == stopKey ? path : Path.GetFullPath(path);
    }
    int serial = 100;
    const string stopKey = "@stop";
    bool editing;
    static string KeyText(int combo)
    {
        if (combo == 0)
            return "Без клавиши";
        int vk = combo & 255, m = combo >> 8;
        string key = vk == 93                ? "Menu"
                     : vk >= 48 && vk <= 57  ? ((char)vk).ToString()
                     : vk >= 96 && vk <= 105 ? "Num " + (vk - 96)
                                             : ((Keys)vk).ToString();
        return ((m & 8) != 0 ? "Menu+" : "") + ((m & 2) != 0 ? "Ctrl+" : "") + ((m & 1) != 0 ? "Alt+" : "") +
               ((m & 4) != 0 ? "Shift+" : "") + key;
    }
    void ReadBindings()
    {
        if (!File.Exists(keyfile))
            return;
        try
        {
            foreach (string line in File.ReadAllLines(keyfile))
            {
                int cut = line.IndexOf('|'), v;
                if (cut < 1 || !int.TryParse(line.Substring(0, cut), out v) || v < 0 || v > 4095)
                    continue;
                bindings[line.Substring(cut + 1)] = v;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }
    void StoreBinding(string path, int value)
    {
        var copy = new Dictionary<string, int>(bindings, StringComparer.OrdinalIgnoreCase);
        if (value <= 0)
            copy.Remove(TagFor(path));
        else
            copy[TagFor(path)] = value;
        Directory.CreateDirectory(Path.GetDirectoryName(config));
        var lines = new List<string>();
        foreach (var item in copy)
            lines.Add(item.Value + "|" + item.Key);
        File.WriteAllLines(keyfile + ".tmp", lines);
        if (File.Exists(keyfile))
            File.Replace(keyfile + ".tmp", keyfile, null);
        else
            File.Move(keyfile + ".tmp", keyfile);
        bindings.Clear();
        foreach (var item in copy)
            bindings.Add(item.Key, item.Value);
    }
    void ReleaseKeys()
    {
        RemoveMenu();
        foreach (int id in targets.Keys)
            UnregisterHotKey(Handle, id);
        targets.Clear();
        assigned.Clear();
        taken.Clear();
    }
    bool BindKey(string path, int combo)
    {
        if (combo == 0 || taken.ContainsKey(combo) || assigned.ContainsKey(path))
            return false;
        if (UsesMenu(combo))
        {
            if (!InstallMenu())
                return false;
            assigned[path] = combo;
            taken[combo] = path;
            return true;
        }
        if (++serial >= 0xBFFF)
            serial = 101;
        if (!RegisterHotKey(Handle, serial, (uint)(0x4000 | (combo >> 8)), (uint)(combo & 255)))
            return false;
        targets[serial] = path;
        assigned[path] = combo;
        taken[combo] = path;
        return true;
    }
    IEnumerable<string> AllSounds()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        yield return stopKey;
        foreach (var pack in packs)
            foreach (var p in pack)
                if (seen.Add(p))
                    yield return p;
    }
    void RefreshKeys()
    {
        if (!started || editing || quitting)
            return;
        ReleaseKeys();
        int unavailable = 0;
        foreach (string path in AllSounds())
        {
            int c;
            if (bindings.TryGetValue(TagFor(path), out c) && c > 0 && !BindKey(path, c))
                unavailable++;
        }
        hint.Text = "ПКМ по звуку или «Стоп» — назначить клавишу     •     Стоп — " +
                    (assigned.ContainsKey(stopKey) ? KeyText(assigned[stopKey]) : "Esc в окне") +
                    (unavailable > 0 ? "     •     Занято " + unavailable : "");
        pads.Invalidate(true);
    }
    string KeyLabel(string p)
    {
        int c;
        if (assigned.TryGetValue(p, out c))
            return KeyText(c);
        if (bindings.TryGetValue(TagFor(p), out c) && c != 0)
            return "Занято · " + KeyText(c);
        return "";
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312)
        {
            string path;
            if (!editing && targets.TryGetValue(m.WParam.ToInt32(), out path))
            {
                if (path == stopKey)
                    Stop();
                else
                    Play(path);
            }
            return;
        }
        base.WndProc(ref m);
    }
}
