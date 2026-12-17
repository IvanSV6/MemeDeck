using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyProduct("MemeDeck")]
class Boot
{
    internal static void LoadAudio()
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            if (!e.Name.StartsWith("NAudio,"))
                return null;
            using (var r = new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(
                       "audio"))) return Assembly.Load(r.ReadBytes((int)r.BaseStream.Length));
        };
    }
    [STAThread]
    static void Main(string[] args)
    {
        LoadAudio();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            Run(args);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Run(string[] args)
    {
        bool login = Array.IndexOf(args, "--login") >= 0;
        bool first;
        using (wake = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset,
                                                          @"Local\MemeDeck.Wake.2026"))
        using (var mutex = new System.Threading.Mutex(false, @"Local\MemeDeck.AutoVoice.2026", out first))
        {
            if (!first)
            {
                if (!login)
                    wake.Set();
                return;
            }
            using (var board = new Board(login))
            {
                if (!login || !board.loginTray)
                {
                    Application.Run(board);
                    return;
                }
                using (var loop = new ApplicationContext())
                {
                    board.FormClosed += (s, e) => loop.ExitThread();
                    board.BeginInTray();
                    Application.Run(loop);
                }
            }
        }
    }
    public static System.Threading.EventWaitHandle wake;
}
