using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using NAudio.Wave;

class Smoke
{
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            Boot.LoadAudio();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Run(args.Length == 0 ? null : args[0]);
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Run(string shots)
    {
        Demo.Create();
        Board.SeedLegacyProfile();
        using (var form = new Board(false))
        {
            form.Verify(shots);
        }
    }
}

class Demo
{
    public static void Create()
    {
        Tone("Аркада", 330, 494, 660, 988);
        Tone("Волна", 659, 587, 494, 440, 392);
        Tone("Звон", 1047, 1568);
        Tone("Комета", 220, 330, 440, 660, 880, 1320);
        Tone("Пинг", 880, 1175);
        Tone("Финал", 392, 494, 587, 784, 988, 1175);
    }
    static void Tone(string name, params int[] notes)
    {
        string dir = Path.Combine(Application.StartupPath, "Мемы");
        Directory.CreateDirectory(dir);
        using (var w = new WaveFileWriter(Path.Combine(dir, name + ".wav"), new WaveFormat(48000, 16, 1)))
        {
            for (int i = 0; i < notes.Length * 5760 + 24000; i++)
            {
                double sample = 0;
                for (int j = 0; j < notes.Length; j++)
                {
                    double t = (i - 5760 * j) / 48000.0;
                    if (t < 0)
                        break;
                    double phase = 2 * Math.PI * notes[j] * t;
                    sample += (Math.Sin(phase) + 0.22 * Math.Sin(2 * phase)) * Math.Min(1, t * 160) *
                              Math.Exp(-10 * t);
                }
                w.WriteSample((float)(sample * 0.32));
            }
        }
    }
}

partial class Board
{
    static void Check(bool ok, string test)
    {
        if (!ok)
            throw new InvalidOperationException(test);
        Console.WriteLine("PASS " + test);
    }
    static void Snapshot(Form form, string path)
    {
        using (var bmp = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
            var rect = new Rectangle(form.PointToScreen(Point.Empty).X - form.Left,
                                     form.PointToScreen(Point.Empty).Y - form.Top, form.ClientSize.Width,
                                     form.ClientSize.Height);
            using (var client = bmp.Clone(rect, bmp.PixelFormat))
                client.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    public static void SeedLegacyProfile()
    {
        Directory.CreateDirectory(DataRoot);
        foreach (var list in new[] { "crew-voice-1.txt", "anime-mix.txt", "ru-memes.txt" })
            File.WriteAllText(Path.Combine(DataRoot, list), Path.Combine(DataRoot, list + ".wav"));
    }

    public void Verify(string shots)
    {
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-10000, -10000);
        ShowInTaskbar = false;
        Show();
        Application.DoEvents();
        Check(!autoVoice && !HasStartup() && cable < 0 && capture == null && output == null, "offline startup");
        Check(files.Count == 6 && libraryTitle.Text == "Основной  ·  6" &&
              new System.Collections.Generic.List<string>(AllSounds()).Count == 7, "one library, six demos and stop");
        cleaner.Init();
        cleaner.Push(new byte[960], 960, mix.mic);
        cleaner.Dispose();
        Check(mix.mic.BufferedBytes == 960, "native RNNoise");
        var samples = new float[960];
        foreach (string path in files)
        {
            mix.Play(path);
            int n = 0;
            float peak = 0;
            while (mix.Time() != "" && n++ < 300)
            {
                mix.Read(samples, 0, samples.Length);
                foreach (float v in samples)
                    peak = Math.Max(peak, Math.Abs(v));
            }
            Check(n > 50 && n < 300 && peak > 0.01 && mix.error == null, Path.GetFileName(path));
        }
        if (shots != null)
        {
            Directory.CreateDirectory(shots);
            Snapshot(this, Path.Combine(shots, "deck.png"));
            BeginInvoke(new Action(() =>
                                   {
                                       try
                                       {
                                           Snapshot(options, Path.Combine(shots, "settings.png"));
                                       }
                                       finally
                                       {
                                           options.Close();
                                       }
                                   }));
            Settings();
        }
        string first = files[0];
        StoreBinding(first, MenuFlag | 49);
        bindings.Clear();
        ReadBindings();
        Check(bindings[TagFor(first)] == 0x831 && KeyText(0x831) == "Menu+1",
              "shortcut persistence");
        taken[0x831] = first;
        Check(MenuEvent(93, true, 0) && MenuEvent(49, true, 0) && MenuEvent(49, false, 0) &&
                  MenuEvent(93, false, 0),
              "Menu chord");
        taken.Clear();
        StoreBinding(first, 0);
        search.Text = "Пинг";
        Check(pads.Controls.Count == 1, "search");
        search.Clear();
        Commit(new[] { false, true, true, true, true });
        inputId = outputId = "";
        autoVoice = false;
        ReadConfig();
        RefreshAudio();
        Check(autoVoice && DevicesReady(), "device round trip");
        leftTries = 1;
        AutoVoice();
        Check(capture == null && hint.Text.Contains("VB-CABLE"), "no cable");
        inputId = "absent";
        RefreshAudio();
        AutoVoice();
        Check(source.SelectedIndex == -1 && capture == null && hint.Text.Contains("устройства"),
              "missing input");
        File.WriteAllLines(config, new[] { "voiceAtLaunch=1", "voice=81", "files=42" });
        inputId = outputId = "";
        ReadConfig();
        RefreshAudio();
        Check(!autoVoice && !DevicesReady() && voiceLevel == 81 && fileLevel == 42, "legacy settings fail closed");
        Close();
        Check(!Visible && !IsDisposed && trayMenu.Items.Count > 0, "close to tray");
        quitting = true;
        Close();
    }
}
