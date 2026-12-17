using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using NAudio.Wave;

partial class Board
{
    readonly List<string> inputIds = new List<string>(), outputIds = new List<string>();
    Timer retries = new Timer() { Interval = 2000 };
    int leftTries = 15;
    bool scanning;
    // Query the endpoint ID, since WinMM indices change when hardware is unplugged.
    [DllImport("winmm.dll")]
    static extern int waveInMessage(IntPtr device, uint message, IntPtr data, IntPtr size);
    [DllImport("winmm.dll")]
    static extern int waveOutMessage(IntPtr device, uint message, IntPtr data, IntPtr size);
    static string DeviceId(bool input, int index)
    {
        const uint QueryFunctionInstanceId = 0x0800 + 17;
        var buffer = Marshal.AllocHGlobal(4096);
        try
        {
            var id = new IntPtr(index);
            var size = new IntPtr(4096);
            int result = input ? waveInMessage(id, QueryFunctionInstanceId, buffer, size)
                               : waveOutMessage(id, QueryFunctionInstanceId, buffer, size);
            return result == 0 ? Marshal.PtrToStringUni(buffer) : "";
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
    static int Resolve(List<string> ids, string saved)
    {
        if (saved.Length == 0)
            return ids.Count == 0 ? -1 : 0;
        int index = ids.IndexOf(saved);
        return index == ids.LastIndexOf(saved) ? index : -1;
    }
    void RefreshAudio()
    {
        scanning = true;
        try
        {
            phones.Items.Clear();
            source.Items.Clear();
            ins.Clear();
            outs.Clear();
            inputIds.Clear();
            outputIds.Clear();
            cable = -1;
#if TEST
            outs.Add(0);
            phones.Items.Add("Наушники");
            outputIds.Add("test-output");
            ins.Add(0);
            source.Items.Add("Микрофон USB");
            inputIds.Add("test-input");
#else
            for (int i = 0; i < WaveOut.DeviceCount; i++)
            {
                string n = WaveOut.GetCapabilities(i).ProductName;
                if (n.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase))
                {
                    cable = i;
                    continue;
                }
                if (n.StartsWith("CABLE", StringComparison.OrdinalIgnoreCase))
                    continue;
                outs.Add(i);
                phones.Items.Add(n);
                outputIds.Add(DeviceId(false, i));
            }
            for (int i = 0; i < WaveIn.DeviceCount; i++)
            {
                string n = WaveIn.GetCapabilities(i).ProductName;
                if (n.StartsWith("CABLE", StringComparison.OrdinalIgnoreCase))
                    continue;
                ins.Add(i);
                source.Items.Add(n);
                inputIds.Add(DeviceId(true, i));
            }
#endif
            phones.SelectedIndex = Resolve(outputIds, outputId);
            source.SelectedIndex = Resolve(inputIds, inputId);
        }
        finally
        {
            scanning = false;
        }
    }
    void RememberDevices()
    {
        if (source.SelectedIndex >= 0)
            inputId = inputIds[source.SelectedIndex];
        if (phones.SelectedIndex >= 0)
            outputId = outputIds[phones.SelectedIndex];
    }
    bool DevicesReady()
    {
        return inputId != "" && outputId != "" && source.SelectedIndex >= 0 && phones.SelectedIndex >= 0 &&
               Resolve(inputIds, inputId) == source.SelectedIndex &&
               Resolve(outputIds, outputId) == phones.SelectedIndex;
    }
    void DeviceChanged(object sender, EventArgs e)
    {
        if (scanning)
            return;
        retries.Stop();
        CloseAudio();
        RememberDevices();
        later.Stop();
        later.Start();
    }
    void AutoVoice()
    {
        retries.Stop();
        if (output != null || capture != null)
            return;
        bool missing = source.SelectedIndex < 0 || phones.SelectedIndex < 0;
        if (!autoVoice && !missing)
            return;
        string reason =
            missing || !DevicesReady() ? "Проверьте устройства и сохраните настройки." : "Проверьте VB-CABLE.";
        try
        {
            if (autoVoice && cable >= 0 && DevicesReady())
            {
                Start(true);
                return;
            }
        }
        catch (Exception ex)
        {
            CloseAudio();
            reason = ex.Message;
        }
        if (autoVoice && --leftTries > 0)
        {
            status.Text = "●  Ожидание устройств";
            retries.Start();
        }
        else
        {
            status.Text = "●  Передача выключена";
            hint.Text = reason;
            if (!Visible)
                tray.ShowBalloonTip(5000, "MemeDeck • Передача выключена", reason, ToolTipIcon.Warning);
        }
    }
}
