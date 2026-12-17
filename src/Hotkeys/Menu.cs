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
    const int MenuFlag = 0x800;
    static bool UsesMenu(int combo)
    {
        return (combo & MenuFlag) != 0 || (combo & 255) == 93;
    }
    static bool SpecialModifier(int k)
    {
        return (k >= 16 && k <= 18) || (k >= 160 && k <= 165) || k == 91 || k == 92;
    }
    delegate IntPtr MenuCallback(int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetWindowsHookExW(int type, MenuCallback callback, IntPtr module, uint thread);
    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr message, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    MenuCallback menuProc;
    IntPtr menuHandle;
    bool heldMenu, usedMenu;
    int menuMods;
    readonly HashSet<int> blocked = new HashSet<int>();
    bool InstallMenu()
    {
        if (menuHandle != IntPtr.Zero)
            return true;
        menuProc = OnMenuEvent;
        menuHandle = SetWindowsHookExW(13, menuProc, GetModuleHandle(null), 0);
        return menuHandle != IntPtr.Zero;
    }
    void RemoveMenu()
    {
        if (menuHandle != IntPtr.Zero)
            UnhookWindowsHookEx(menuHandle);
        menuHandle = IntPtr.Zero;
        heldMenu = usedMenu = false;
        blocked.Clear();
    }
    IntPtr OnMenuEvent(int code, IntPtr message, IntPtr data)
    {
        if (code == 0 && !editing && !quitting)
        {
            int k = Marshal.ReadInt32(data);
            if (k == 93 || heldMenu || blocked.Contains(k))
            {
                int msg = message.ToInt32();
                bool down = msg == 0x100 || msg == 0x104;
                int mods = (GetAsyncKeyState(18) < 0 ? 1 : 0) | (GetAsyncKeyState(17) < 0 ? 2 : 0) |
                           (GetAsyncKeyState(16) < 0 ? 4 : 0);
                if (MenuEvent(k, down, mods))
                    return new IntPtr(1);
            }
        }
        return CallNextHookEx(menuHandle, code, message, data);
    }
    bool MenuEvent(int k, bool down, int mods)
    {
        if (k == 93)
        {
            if (down)
            {
                if (!heldMenu)
                {
                    heldMenu = true;
                    usedMenu = false;
                    menuMods = mods;
                }
            }
            else
            {
                if (!heldMenu)
                    return false;
                heldMenu = false;
                if (!usedMenu)
                    FireMenu((menuMods << 8) | 93);
            }
            return true;
        }
        if (blocked.Contains(k))
        {
            if (!down)
                blocked.Remove(k);
            return true;
        }
        if (!heldMenu || !down)
            return false;
        usedMenu = true;
        if (SpecialModifier(k))
            return false;
        int combo = MenuFlag | (mods << 8) | k;
        if (!taken.ContainsKey(combo))
            return false;
        blocked.Add(k);
        FireMenu(combo);
        return true;
    }
    void FireMenu(int combo)
    {
        string p;
        if (!taken.TryGetValue(combo, out p) || !IsHandleCreated || quitting)
            return;
        BeginInvoke(new Action(() =>
                               {
                                   if (!editing && !quitting && assigned.ContainsKey(p) && assigned[p] == combo)
                                   {
                                       if (p == stopKey)
                                           Stop();
                                       else
                                           Play(p);
                                   }
                               }));
    }
}
