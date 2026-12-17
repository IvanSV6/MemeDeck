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

#if TEST
    static readonly string DataRoot =
        Path.Combine(Application.StartupPath, "profile", Guid.NewGuid().ToString("N"));
    readonly string startupPath = Path.Combine(DataRoot, "MemeDeck.lnk");
#else
    static readonly string DataRoot =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemeDeck");
    readonly string startupPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "MemeDeck.lnk");
#endif
    readonly string config = Path.Combine(DataRoot, "settings.ini");
    string inputId = "", outputId = "";
    public bool loginTray = true;
    bool autoVoice = false, closeTray = true, remember = true;
    int voiceLevel = 100, fileLevel = 35;
    bool cleanOn = true, hearOn = true;
    Timer later = new Timer() { Interval = 600 };
    void ReadConfig()
    {
        try
        {
            if (!File.Exists(config))
                return;
            foreach (string line in File.ReadAllLines(config))
            {
                var pair = line.Split(new[] { '=' }, 2);
                if (pair.Length != 2)
                    continue;
                if (pair[0] == "inputId")
                {
                    inputId = pair[1];
                    continue;
                }
                if (pair[0] == "outputId")
                {
                    outputId = pair[1];
                    continue;
                }
                int v;
                if (!int.TryParse(pair[1], out v))
                    continue;
                switch (pair[0])
                {
                case "voiceAtLaunch":
                    autoVoice = v == 1;
                    break;
                case "loginTray":
                    loginTray = v == 1;
                    break;
                case "closeTray":
                    closeTray = v == 1;
                    break;
                case "remember":
                    remember = v == 1;
                    break;
                case "voice":
                    voiceLevel = Math.Min(150, Math.Max(0, v));
                    break;
                case "files":
                    fileLevel = Math.Min(100, Math.Max(0, v));
                    break;
                case "rnnoise":
                    cleanOn = v == 1;
                    break;
                case "hear":
                    hearOn = v == 1;
                    break;
                }
            }
            // Legacy profiles had no stable device IDs. Require an explicit selection once.
            if (inputId.Length == 0 || outputId.Length == 0)
                autoVoice = false;
            if (!remember)
            {
                voiceLevel = 100;
                fileLevel = 35;
                cleanOn = hearOn = true;
            }
        }
        catch (Exception ex)
        {
            autoVoice = false;
            MessageBox.Show("Не удалось загрузить настройки. Передача выключена. " + ex.Message);
        }
    }
    void WriteConfig(bool voice, bool login, bool close, bool audio)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(config));
        string temp = config + ".tmp";
        File.WriteAllLines(
            temp, new[] { "inputId=" + inputId, "outputId=" + outputId, "voiceAtLaunch=" + (voice ? 1 : 0),
                          "loginTray=" + (login ? 1 : 0), "closeTray=" + (close ? 1 : 0),
                          "remember=" + (audio ? 1 : 0), "voice=" + (int)Math.Round(mix.voice * 100),
                          "files=" + (int)Math.Round(mix.music * 100), "rnnoise=" + (cleaner.enabled ? 1 : 0),
                          "hear=" + (mix.hear ? 1 : 0) });
        if (File.Exists(config))
            File.Replace(temp, config, null);
        else
            File.Move(temp, config);
    }
    void ChangedAudio()
    {
        if (started && remember)
        {
            later.Stop();
            later.Start();
        }
    }
    void FlushAudio()
    {
        if (!later.Enabled)
            return;
        later.Stop();
        try
        {
            WriteConfig(autoVoice, loginTray, closeTray, remember);
        }
        catch (Exception ex)
        {
            hint.Text = "Настройки не сохранены. " + ex.Message;
        }
    }
    bool HasStartup()
    {
        if (!File.Exists(startupPath))
            return false;
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(startupPath);
        if (!string.Equals((string)link.TargetPath, Application.ExecutablePath,
                           StringComparison.OrdinalIgnoreCase))
            throw new IOException("Ярлык автозагрузки ведёт к другой копии MemeDeck.");
        return true;
    }
    void Startup(bool on)
    {
        if (on == HasStartup())
            return;
        if (!on)
        {
            File.Delete(startupPath);
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(startupPath));
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(startupPath);
        link.TargetPath = Application.ExecutablePath;
        link.WorkingDirectory = Application.StartupPath;
        link.Arguments = "--login";
        link.IconLocation = Application.ExecutablePath + ",0";
        link.WindowStyle = 1;
        link.Save();
        if (!HasStartup())
            throw new IOException("Не удалось создать ярлык.");
    }
    void Commit(bool[] v)
    {
        RememberDevices();
        if (v[1] && !DevicesReady())
            throw new IOException("Выберите микрофон и устройство вывода для автопередачи.");
        bool original = HasStartup();
        if (v[0] != original)
            Startup(v[0]);
        try
        {
            WriteConfig(v[1], v[2], v[3], v[4]);
        }
        catch
        {
            if (original != v[0])
                Startup(original);
            throw;
        }
        later.Stop();
        autoVoice = v[1];
        loginTray = v[2];
        closeTray = v[3];
        remember = v[4];
        if (!autoVoice && retries.Enabled)
        {
            retries.Stop();
            status.Text = "●  Только в наушниках";
        }
    }
    Form options;
}
